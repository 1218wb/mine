using UnityEngine;
using System.IO;
using System.Net.Sockets;
using System.Net;
using System;

using System.Collections.Generic;
using System.Security.Cryptography;
using Engine.Framework;
#if MONO_BACKEND
using Unity.IO.Compression;
#else
using System.IO.Compression;
#endif

public partial class NetworkManager
{
	public partial class Tcp : Engine.Framework.INotifier
	{

		public enum States
		{
			Idle,
			Connecting,

			Connected,

			Ready, // 연결후 Encrypt패킷을 받음. Auth상태로 이동 예정.
			Auth, // 로그인 보냄.
			Establish, // 로그인이 성공하여 게임 패킷을 주고 받을 준비가 됨.
			Close,
		}
		static readonly int headerSize = sizeof(int) + sizeof(int) + sizeof(int);
		public States State { get { return _state; } }
		public bool DontSendRecvForTest { get; set; }
		States _state = States.Idle;
		internal float nowWating = 0.0f;
		Socket _socket = new Socket(AddressFamily.InterNetwork, SocketType.Stream, ProtocolType.Tcp);
		int offset = 0;
		private byte[] recvstream = new byte[65535];
		public byte[] Key = null;
		public byte[] IV = null;

		public Aes aesAlg = null;
		readonly bool UseCompression = false;
		readonly static public int KeepAliveSecsDefault = 3600;
		static public int KeepAliveSecs = KeepAliveSecsDefault;

		public static bool IsPending()
		{
			if (_recvMessages.Count > 0) return true;
			return false;
		}

		public void ConnectWithDomain(string domain, int port)
		{
			IPAddress[] ipList = Dns.GetHostAddresses(domain);
			if (ipList != null && ipList.Length > 0)
			{
				Connect(ipList[0], port);
			}
		}

		public void ConnectWithIP(string ip, int port)
		{
			Connect(IPAddress.Parse(ip), port);
		}

		void Connect(IPAddress address, int port)
		{
			if (FrontInfo.loggingAllowed)
				FrDebug.Log(LogTags.Net, " << Connect (" + address.ToString() + ", " + port + ")", LogColorTag.Magenta);

			//if (_socket != null)
			//	Disconnect();

			if (this.State != States.Idle) { return; }


			_ChangeState(States.Connecting);

			IPEndPoint ipeh = new IPEndPoint(address, port);
			if (address.AddressFamily == AddressFamily.InterNetworkV6)
			{
				_socket = new Socket(AddressFamily.InterNetworkV6, SocketType.Stream, ProtocolType.Tcp);
			}
			else
			{
				_socket = new Socket(AddressFamily.InterNetwork, SocketType.Stream, ProtocolType.Tcp);
			}

			try
			{
				_ChangeState(States.Connecting);
				_socket.BeginConnect(ipeh, new AsyncCallback(connectComplete), _socket);
				return;
			}
			catch (Exception)
			{
				Address = null;
				_ChangeState(States.Close);
			}
		}

		public void SetKeepAlive(int secs)
		{
			if (_socket == null)
				return;
			int size = sizeof(uint);
			uint on = 1;
			uint keepAliveInterval = (uint)secs * 1000;
			uint retryInterval = 1000;
			byte[] inArray = new byte[size * 3];
			Array.Copy(BitConverter.GetBytes(on), 0, inArray, 0, size);
			Array.Copy(BitConverter.GetBytes(keepAliveInterval), 0, inArray, size, size);
			Array.Copy(BitConverter.GetBytes(retryInterval), 0, inArray, size * 2, size);

			// 의도적으로 비활성 상태 유지(현재 이 함수는 실제 소켓에 아무것도 적용하지 않음).
			// - IOControlCode.KeepAliveValues(SIO_KEEPALIVE_VALS)는 Windows 전용 ioctl이라 Android/iOS(IL2CPP)에서는
			//   PlatformNotSupportedException 등으로 실패할 수 있어 되살리지 않는다.
			// - 연결 유지·끊김 감지는 앱 레벨 heartbeat(NetworkManager.SetHeartbeatSeconds, remoteConfig.HeartbitSecs)와
			//   요청 타임아웃(NetworkManager_Update.cs)이 담당한다.
			// - 필요해지면 SetSocketOption(SocketOptionLevel.Socket, SocketOptionName.KeepAlive, true)처럼 크로스플랫폼 옵션을
			//   try/catch로 감싸 쓰는 방향으로 검토(OS 기본 keepalive 주기는 보통 2시간이라 효과는 제한적).
			//_socket.IOControl(IOControlCode.KeepAliveValues, inArray, null);
		}
		private void connectComplete(IAsyncResult ar)
		{
			try
			{
				if (State == States.Close)
				{
					return;
				}

				_socket.EndConnect(ar);
				_ChangeState(States.Connected);

				SetKeepAlive(NetworkManager.Instance.KeepAliveEnabled ? Tcp.KeepAliveSecs : Tcp.KeepAliveSecsDefault);

				_socket.BeginReceive(recvstream, 0, 65535, SocketFlags.None, new AsyncCallback(RecvComplete), null);


			}
			catch (Exception)
			{
				Address = null;
				_ChangeState(States.Close);
				Maintenance++;
			}
		}

		private void RecvComplete(IAsyncResult ar)
		{
			lock (this)
			{

				nowWating = 0;
				SocketError error;
				if (_socket == null) return;
				try
				{
					int len = (int)_socket.EndReceive(ar, out error);

					// 수신 스레드에서 호출되므로 FrDebug(FileLogger, 스레드 비안전) 대신 Debug.Log를 쓰고, 라이브 빌드에서는 끈다.
					if (!FrApplication.IsLiveMode)
						Debug.Log($"<color=white>[NET]Socket.Recv:{len}</color>");

					if (len == 0)
					{
						Disconnect(true);
						return;
					}

					len = offset + len;

					MemoryStream transferred = new MemoryStream(recvstream, 0, len, true, true);

					Defragment(transferred);

					offset = (int)len - (int)transferred.Position;
					if (offset < 0)
					{
						Disconnect();
						return;
					}

					Array.Copy(recvstream, transferred.Position, recvstream, 0, offset);
					_socket.BeginReceive(recvstream, offset, 65535 - offset, SocketFlags.None, new AsyncCallback(RecvComplete), null);
					return;

				}
				catch (Exception e)
				{
					//--var str = e.ToString();
					Debug.Log($"<color=white>[NET]RecvComplete Exception - {e.Message}</color>");
				}
			}
			
			Disconnect();

		}

		public static Callback PopMessage()
		{
			lock (_recvMessages)
			{
				if (_recvMessages.Count > 0)
				{
					return _recvMessages.Dequeue();
				}
				else
				{
					return null;
				}
			}
		}


		public void Notify<T>(T msg)
		{
		}
		public void Response<T>(T msg)
		{
		}

		public void Auth<T>(T msg) where T : Google.Protobuf.IMessage
		{
			
			NetUtil.ShowConnectingUI(true);

			_ChangeState(States.Auth);

			if (FrontInfo.loggingAllowed)
				_SendLog(0, msg, 0);

			int seqNo = 0;// NetworkManager.Instance.GetNextSeqNo();
			var stream = NetworkManager.ProtobufToMemoryStream(seqNo, false, msg);
			Auth(stream);
		}

		/// <summary>'재시도'메커니즘의 정확성을 위해 한번에 하나의 프로토콜만 보내는 것을 원칙으로 한다.</summary>
		public bool Flush(List<SendData> sendList, bool sendAll = false)
		{
			lock (this)
			{
				try
				{
					MemoryStream output = new MemoryStream();
					output.Write(BitConverter.GetBytes((int)0), 0, 4);
					output.Seek(4, SeekOrigin.Begin);
					CryptoStream csEncrypt = null;
					Stream stream = output;

					if (aesAlg != null)
					{
						ICryptoTransform encryptor = aesAlg.CreateEncryptor(aesAlg.Key, aesAlg.IV);
						csEncrypt = new CryptoStream(stream, encryptor, CryptoStreamMode.Write);
						stream = csEncrypt;
					}
					GZipStream compressionStream = null;
					if (UseCompression)
					{
						compressionStream = new GZipStream(stream, CompressionMode.Compress, true);
						//ICSharpCode.SharpZipLib.GZip.GZipOutputStream compressionStream = new ICSharpCode.SharpZipLib.GZip.GZipOutputStream(stream);

						stream = compressionStream;
					}

					if (sendAll)
					{
						foreach (var sendEntry in sendList)
						{
							var mem = sendEntry.ToMemoryStream(sendEntry.SentCnt > 0);
							mem.CopyTo(stream);
							sendEntry.SentCnt++;
							sendEntry.SentTime = DeviceClock.Time;
							sendEntry.State = SendData.States.SentAndWait;
						}
					}
					else
					{
						var sendEntry = sendList[0];
						var mem = sendEntry.ToMemoryStream(sendEntry.SentCnt > 0);
						mem.CopyTo(stream);
						sendEntry.SentCnt++;
						sendEntry.SentTime = DeviceClock.Time;
						sendEntry.State = SendData.States.SentAndWait;
					}

					if (UseCompression)
					{
						compressionStream.Flush();
						compressionStream.Dispose();
					}
					//compressionStream.Finish();

					if (csEncrypt != null)
						csEncrypt.FlushFinalBlock();

					output.Seek(0, SeekOrigin.Begin);
					// 메시지 사이즈
					output.Write(BitConverter.GetBytes((int)output.Length), 0, 4);
					output.Seek(0, SeekOrigin.Begin);
					var buffer = output.ToArray();

					if (csEncrypt != null)
						csEncrypt.Dispose();

					//compressionStream.Close();
					//compressionStream.Dispose();

					if(!DontSendRecvForTest)
						_socket.BeginSend(buffer, 0, (int)buffer.Length, SocketFlags.None, SendComplete, null);

				}
				catch
				{
					Disconnect();
				}
			}
			//waitMessage
			return true;
		}

		private bool Auth(MemoryStream auth)
		{

			if (auth.Length == 0) return true;
			auth.Seek(0, SeekOrigin.Begin);
			lock (this)
			{

				if (_socket == null) { return false; }
				try
				{
					MemoryStream output = new MemoryStream();
					output.Write(BitConverter.GetBytes((int)0), 0, 4);
					output.Seek(4, SeekOrigin.Begin);
					CryptoStream csEncrypt = null;
					Stream stream = output;
					if (aesAlg != null)
					{
						ICryptoTransform encryptor = aesAlg.CreateEncryptor(aesAlg.Key, aesAlg.IV);
						csEncrypt = new CryptoStream(stream, encryptor, CryptoStreamMode.Write);
						stream = csEncrypt;
					}
					GZipStream compressionStream = null;
					if (UseCompression)
					{
						compressionStream = new GZipStream(stream, CompressionMode.Compress, true);
						//ICSharpCode.SharpZipLib.GZip.GZipInputStream compressionStream = new ICSharpCode.SharpZipLib.GZip.GZipInputStream(stream);
						stream = compressionStream;
					}

					auth.CopyTo(stream);
					//byte[] buf = new byte[2048];
					//int amt = -1;
					//while (true)
					//{
					//	amt = compressionStream.Read(buf, 0, buf.Length);
					//	if (amt == 0)
					//	{
					//		break;
					//	}
					//	stream.Write(buf, 0, amt);
					//}

					if (UseCompression)
					{
						compressionStream.Flush();
						compressionStream.Dispose();
					}

					if(csEncrypt != null)
						csEncrypt.FlushFinalBlock();

					output.Seek(0, SeekOrigin.Begin);
					output.Write(BitConverter.GetBytes((int)output.Length), 0, 4);
					output.Seek(0, SeekOrigin.Begin);
					var buffer = output.ToArray();

					if (csEncrypt != null)
						csEncrypt.Dispose();
					

					_socket.BeginSend(buffer, 0, (int)buffer.Length, SocketFlags.None, SendComplete, null);
				}
				catch(Exception e)
				{
					Debug.Log(e.Message);
					Disconnect();
				}
			}
			return true;
		}
		private void SendComplete(IAsyncResult ar)
		{
			lock (this)
			{
				nowWating = 0;

				try
				{
					int len = _socket.EndSend(ar);
					if (len == 0)
					{
						Disconnect();
						return;
					}

					if (this.State != States.Establish)
					{
						if (this.State != States.Auth)
						{
							Disconnect();
							return;
						}
						return;
					}
					return;

				}
				catch (Exception)
				{
					Disconnect();
				}
			}
		}

		public bool IsConnected()
		{
			return _socket != null && _socket.Connected;
		}

		public bool IsEstablished()
		{
			return IsConnected() && _state == States.Establish;
		}

		public void Disconnect(bool byServer = false)
		{
			Debug.Log("<color=white>[NET]TCP Disconnected.</color>");

			if(!byServer)
				ClearRecvMsgQueue();

			lock (this)
			{
				_ChangeState(States.Close);
				try
				{
					_socket.Shutdown(SocketShutdown.Both);
					//_socket.Disconnect(false);
					_socket.Close();
				}
				catch
				{
				}
				_socket = null;
			}

			//NetworkManager.Instance.SafeCallback_OnConnected(false);
		}

		internal void AuthComplete(bool withoutAuth = false)
		{
			if (this.State == States.Auth || withoutAuth)
			{
				NetworkManager.Instance.IsDoingEstablishProcess = false;
				NetUtil.ShowConnectingUI(false);

				_ChangeState(States.Establish);
				nowWating = 0;
			}

		}
		internal void Ready()
		{
			if (this.State != States.Connected) { return; }
			_ChangeState(States.Ready);
		}

		static public int Maintenance = 0;


		public static void ClearResponseMessage()
		{
			NetUtil.ShowWaitingUI(false);
		}

		void _ChangeState(States newState)
		{
			if (this.State == newState)
				return;

			Debug.Log("<color=white>[NET]TCP State:" + newState + "</color>");

			this._state = newState;

			switch (this.State)
			{
				default:
					break;
			}
		}
	}
}
