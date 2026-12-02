using System;
using System.Collections.Generic;
using System.IO;
using System.IO.Compression;
using System.Linq;
using System.Net;
using System.Net.Sockets;
using System.Security.Cryptography;
using System.Text;
using System.Threading;
using System.Threading.Tasks;

namespace Engine.Network.Protocol
{
	public class Tcp
	{
		protected Aes aesAlg = null;
		protected bool UseCompress { get; set; } = false;
		public delegate int AsyncReadCallback(MemoryStream stream);
		public delegate void AsyncConnectCallback(bool ret);
		public delegate void AsyncAcceptCallback(bool ret);
		public delegate void AsyncDisconnectCallback();

		private AsyncReadCallback onRead = DefaultOnRead;
		private AsyncConnectCallback onConnect = DefaultOnConnect;
		private AsyncAcceptCallback onAccept = DefaultOnAccept;
		private AsyncDisconnectCallback onDistonnect = DefaultOnDisconncect;
		protected string ip { get; set; }
		protected int port { get; set; }
		public AsyncReadCallback OnRead
		{
			set { onRead = value; }
			get { return onRead; }
		}
		public AsyncConnectCallback OnConnect
		{
			set { onConnect = value; }
			get { return onConnect; }
		}
		public AsyncAcceptCallback OnAccept
		{
			set { onAccept = value; }
			get { return onAccept; }
		}

		public static int SendBufferSize = 65535;
		public static int RecvBufferSize = 65535;

		MemoryStream sendBuffer = null;
		public AsyncDisconnectCallback OnDisconnect
		{
			set { onDistonnect = value; }
			get { return onDistonnect; }
		}

		public enum State
		{
			IDLE = 0,
			WAIT,
			RUN,
			CLOSING,
			CLOSE,
		}


		public bool Accept(ushort port)
		{
			if (socket != null)
			{
				Console.WriteLine("!!!!!!!!!!!!!!! Accept Listen Fail socket == null !!!!!!!!!!!!!!");
				return false;
			}
			if (Engine.Network.Api.IsOpen == false) return false;

			this.port = port;

			Socket listen = Engine.Network.Api.Acceptor(port);
			if (listen == null)
			{
				Console.WriteLine("!!!!!!!!!!!!!!! Accept Listen Fail listen == null !!!!!!!!!!!!!!");
				return false;
			}

			try
			{
				listen.BeginAccept(new AsyncCallback(ListenComplete), listen);
				return true;
			}
			catch (Exception e)
			{
				Console.WriteLine("!!!!!!!!!!!!!!! Accept Listen Fail !!!!!!!!!!!!!!\n" + e);
			}
			return false;
		}
		public bool Connect(string ip, int port, bool useCompress=false)
		{
			this.ip = ip;
			this.port = port;
			this.UseCompress = useCompress;
			if (socket != null) return false;
			if (Engine.Network.Api.IsOpen == false) return false;


			try
			{
				socket = new Socket(AddressFamily.InterNetwork, SocketType.Stream, ProtocolType.Tcp);
				socket.BeginConnect(ip, port, ConnectComplete, null);
				return true;
			}
			catch (Exception)
			{
				Disconnect();
			}
			return false;
		}

		public async Task<Framework.Result> ConnectAsync(string ip, int port, bool useCompress = false)
		{
			this.ip = ip;
			this.port = port;
			this.UseCompress = useCompress;
			if (socket != null)
				return Framework.Result.Fail("socket exists already.");

			if (Engine.Network.Api.IsOpen == false)
				return Framework.Result.Fail("Engine.Network API is not open.");

			try
			{
				socket = new Socket(AddressFamily.InterNetwork, SocketType.Stream, ProtocolType.Tcp);
				
				var task = Task.Factory.FromAsync(socket.BeginConnect, socket.EndConnect, ip, (int)port, null);
				if (task == await Task.WhenAny(task, Task.Delay(8000)).ConfigureAwait(false))
				{
					await task.ConfigureAwait(false);
				}
				else
				{
					//throw new TimeoutException();
					return Framework.Result.Fail(-4, string.Empty);
				}
			}
			catch (Exception)
			{
				OnConnect(false);
				Disconnect();
				return Framework.Result.Fail(39, string.Empty);
			}

			socket.BeginReceive(recvBuffer, 0, RecvBufferSize, SocketFlags.None, new AsyncCallback(RecvComplete), null);
			OnConnect(true);

			return Framework.Result.Ok();
		}

		public bool IsClosed()
		{
			lock (this)
			{
				if (socket == null) { return true; }
				return false;
			}
		}

		public void Disconnect(int timeout = 0)
		{
			lock (this)
			{
				if (socket == null) { return; }


				try
				{
					socket.Close(0);
					foreach (var obj in pendings)
					{
						MemoryStream ms = obj as MemoryStream;
						if (ms != null)
							ms.Dispose();
					}
					pendings.Clear();
				}
				catch
				{

				}
				finally
				{

					socket = null;
				}
			}

			try
			{
				OnDisconnect?.Invoke();
			}
			catch
			{

			}
		}

		public void SetAES(Aes aes)
		{
			aesAlg = aes;
		}

		private Queue<object> pendings = new Queue<object>();
		public bool Write(Engine.Framework.ISerializer msg)
		{
			if (socket == null) return false;
			try
			{
				lock (this)
				{
					pendings.Enqueue(msg);
					if (sendBuffer != null) { return true; }
					flush();
						
					return true;
				}
			}
			catch
			{
				Disconnect();
				return false;
			}
		}

		//static long PlainSendBytes = 1;
		//static long ZippedSendBytes = 1;
		protected virtual void flush()
		{
			lock (pendings)
			{
				if (pendings.Count == 0) { return; }
				
				MemoryStream output = Framework.Api.RmsMgr.GetStream();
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
				if (UseCompress)
				{
					compressionStream = new GZipStream(stream, CompressionMode.Compress, true);
					stream = compressionStream;
				}

				while (pendings.Count > 0)
				{
					var msg = pendings.Dequeue();
					switch (msg)
					{
						
						case Engine.Framework.ISerializer serializer:
							//MemoryStream temp = new MemoryStream();
							//serializer.Serialize(temp);
							//PlainSendBytes += temp.Length;

							serializer.Serialize(stream);
							break;
						case MemoryStream ms:
							try
							{
								//PlainSendBytes += ms.Length;
								ms.CopyTo(stream);
								
							}
							catch (Exception e)
							{
								Console.WriteLine(e);
							}

							break;
						default:
							break;
					}
				}
				

				if (compressionStream != null)
				{
					compressionStream.Flush();
					compressionStream.Dispose();
				}

				if (csEncrypt != null)
				{
					csEncrypt.FlushFinalBlock();
				}

				//ZippedSendBytes += output.Length;

				if (output.Length == 2)
				{
					return;
				}

				output.Seek(0, SeekOrigin.Begin);
				output.Write(BitConverter.GetBytes((int)output.Length), 0, 4);
				output.Seek(0, SeekOrigin.Begin);

				sendBuffer = output;

				if (csEncrypt != null)
				{
					csEncrypt.Dispose();
				}

				//output.Dispose();

				//if (sendBuffer == null || sendBuffer.Length == 0)
				//{
				//	sendBuffer = null;
				//	return;
				//}
				if (MaxSendSize < (int)sendBuffer.Length)
					MaxSendSize = (int)sendBuffer.Length;

				socket.BeginSend(sendBuffer.GetBuffer(), 0, (int)sendBuffer.Length, SocketFlags.None, SendComplete, null);
			}
		}

		public static int MaxSendSize = 0;

		void sendWithoutQueue(MemoryStream memStream, AsyncCallback onSendComplete)
		{
			MemoryStream output = Framework.Api.RmsMgr.GetStream();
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
			if (UseCompress)
			{
				compressionStream = new GZipStream(stream, CompressionMode.Compress, true);
				stream = compressionStream;
			}
			memStream.CopyTo(stream);
			if (UseCompress)
			{
				compressionStream.Flush();
				compressionStream.Dispose();
			}
			if (csEncrypt != null)
			{
				csEncrypt.FlushFinalBlock();
			}
			if (output.Length == 2)
			{
				return;
			}
			output.Seek(0, SeekOrigin.Begin);
			output.Write(BitConverter.GetBytes((int)output.Length), 0, 4);
			output.Seek(0, SeekOrigin.Begin);

			sendBuffer = output;

			if (csEncrypt != null)
			{
				csEncrypt.Dispose();
			}
			//output.Dispose();

			//if (sendBuffer == null || sendBuffer.Length == 0)
			//{
			//	sendBuffer = null;
			//	return;
			//}
			socket.BeginSend(sendBuffer.GetBuffer(), 0, (int)sendBuffer.Length, SocketFlags.None, onSendComplete, null);
		}

		/// <summary>
		/// Queue를 사용하는 Write(stream)과 섞어쓰지 말것(전송순서가 달라질 수 있다) 
		/// </summary>
		public bool WriteWithoutQueue(MemoryStream stream, AsyncCallback onSendComplete)
		{
			stream.Seek(0, SeekOrigin.Begin);
			sendWithoutQueue(stream, onSendComplete);
			return true;
		}

		int _disconnectCountdown = 0;

		/// <summary>
		/// Kickout메시지를 보낸 후 연결을 끊는다.
		/// </summary>
		/// <param name="stream"></param>
		/// <returns></returns>
		protected bool writeKickoutMsg(MemoryStream stream)
		{
			lock (this)
			{
				if (socket == null) return false;

				foreach (var obj in pendings)
				{
					MemoryStream ms = obj as MemoryStream;
					if (ms != null)
						ms.Dispose();
				}
				pendings.Clear();

				if (Write(stream))
				{
					_disconnectCountdown = (pendings.Count > 0) ? 2 : 1;
					return true;
				}
			}
			return false;
		}

		public bool Write(MemoryStream stream)
		{

			if (stream.Length == 0) return true;

			try
			{
				lock (this)
				{
					if (socket == null) return false;

					stream.Seek(0, SeekOrigin.Begin);

					pendings.Enqueue(stream);
					if (sendBuffer == null) { flush(); }
					
					return true;
				}
			}
			catch
			{
				Disconnect();
				return false;
			}
		}

		static private void DefaultOnDisconncect()
		{
		}
		static private void DefaultOnConnect(bool ret)
		{
		}
		static private void DefaultOnAccept(bool ret)
		{
		}

		static private int DefaultOnRead(MemoryStream stream)
		{
			stream.Seek(0, SeekOrigin.End);

			return 0;
		}

		private void ListenComplete(IAsyncResult ar)
		{
			Socket listen = (Socket)ar.AsyncState;

			if (!Engine.Network.Api.IsListening)
			{
				Disconnect();
				return;
			}

			try
			{
				socket = listen.EndAccept(ar);
				socket.BeginReceive(recvBuffer, 0, RecvBufferSize, SocketFlags.None, new AsyncCallback(RecvComplete), null);
				OnAccept(true);

				return;
			}
			catch (Exception)
			{
				try
				{
					OnAccept(false);
				}
				catch
				{

				}
				finally
				{
					Disconnect();
				}
			}
			finally
			{
				Engine.Network.Api.Listen((ushort)port);
			}




		}

		private void ConnectComplete(IAsyncResult ar)
		{

			try
			{
				socket.EndConnect(ar);
				socket.BeginReceive(recvBuffer, 0, RecvBufferSize, SocketFlags.None, new AsyncCallback(RecvComplete), null);
				OnConnect(true);
				if (sendBuffer == null) { flush(); }
				return;
			}
			catch (Exception)
			{

			}

			OnConnect(false);
			Disconnect();

		}

		private int Defragment(byte[] buffer, int len)
		{
			//int advancedBytes = 0;
			//var buffer = transferred.GetBuffer();

			int blockSize = 0;
			int readBytes = 0;

			//while (transferred.Length - readBytes > sizeof(int))
			while (len - readBytes > sizeof(int))
			{
				blockSize = BitConverter.ToInt32(buffer, readBytes);
				if (blockSize < 1 || blockSize > 65535)
				{
					Console.WriteLine($"{this.GetType()} -> BlockSize Wrong {blockSize} Disconnect");
					//transferred.Seek(transferred.Length, SeekOrigin.Begin);
					Disconnect();
					return len;
				}

				//if (blockSize + readBytes > transferred.Length) { break; }
				if (blockSize + readBytes > len) { break; }

				//Stream stream = new MemoryStream(buffer, readBytes + 4, blockSize - 4, true, true);
				Stream stream = Framework.Api.RmsMgr.GetStream("Tcp.Defragment", buffer, readBytes + 4, blockSize - 4);
				readBytes += blockSize;

				if (aesAlg != null || UseCompress)
				{
					CryptoStream csEncrypt = null;
					if (aesAlg != null)
					{
						ICryptoTransform decryptor = aesAlg.CreateDecryptor(aesAlg.Key, aesAlg.IV);
						csEncrypt = new CryptoStream(stream, decryptor, CryptoStreamMode.Read);
						stream = csEncrypt;
					}
					GZipStream compressionStream = null;
					if (UseCompress)
					{
						compressionStream = new GZipStream(stream, CompressionMode.Decompress, true);
						stream = compressionStream;
					}

					//MemoryStream result = new MemoryStream();
					MemoryStream result = Framework.Api.RmsMgr.GetStream("Tcp.Defragment.onRead");
					stream.CopyTo(result);
					result.Seek(0, SeekOrigin.Begin);
					stream.Dispose();

					OnRead?.Invoke(result);
				}
				else
				{
					OnRead?.Invoke(stream as MemoryStream);
				}
			}
			return readBytes;
			//transferred.Seek(readBytes, SeekOrigin.Begin);

		}

		//[System.Diagnostics.DebuggerHidden]
		private void RecvComplete(IAsyncResult ar)
		{
			SocketError error;
			try
			{
				// Disconnect()에 의해 이미 null인 경우
				if (socket == null)
					return;

				int len = (int)socket.EndReceive(ar, out error);
				if (len == 0)
				{
					Disconnect();
					return;
				}

				len = offset + len;

				//using (MemoryStream transferred = Framework.Api.RmsMgr.GetStream("recv", recvBuffer, 0, len))
				{
					//MemoryStream transferred = new MemoryStream(recvBuffer, 0, len, true, true);
					int advanced = Defragment(recvBuffer, len);
					//offset = (int)len - (int)transferred.Position;
					offset = (int)len - advanced;
					if (socket == null || offset < 0)
					{
						Disconnect();
						return;
					}

					Array.Copy(recvBuffer, advanced, recvBuffer, 0, offset);
				}
				socket.BeginReceive(recvBuffer, offset, RecvBufferSize - offset, SocketFlags.None, new AsyncCallback(RecvComplete), null);
				return;

			}
			catch (Exception)
			{
			}

			Disconnect();



		}

		private void SendComplete(IAsyncResult ar)
		{
			try
			{
				int len = 0;
				lock (this)
				{
					if (socket == null) { return; }
					len = socket.EndSend(ar);
					if (len > 0)
					{
						sendBuffer.Dispose();
						sendBuffer = null;
						flush();
					}
				}
				if (len == 0)
				{
					Disconnect();
					return;
				}

				if(_disconnectCountdown > 0)
				{
					if (--_disconnectCountdown == 0)
					{
						Disconnect();
					}
				}

			}
			catch (Exception)
			{
				Disconnect();
			}
		}

		protected Socket socket = null;
		int offset = 0;
		private byte[] recvBuffer = new byte[RecvBufferSize];

		public bool HasSendBuffer() { return sendBuffer != null;  }

		public EndPoint RemoteEndPoint
		{
			get
			{
				try
				{
					return socket.RemoteEndPoint;
				}
				catch
				{
					return null;
				}
			}
		}

	}
}
