using Basis.Data.Models;
using Engine.Framework;
using Newtonsoft.Json;
using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Net.Sockets;
using System.Text;
using System.Threading.Tasks;

namespace Application.Front
{
	public class FrontTcpAgent : Engine.Network.Protocol.Tcp, Engine.Framework.INotifier
	{
		public void Response<T>(T msg)
		{
			var serializer = new Serializer<T>();
			serializer.Message = msg;
			serializer.Seq = 0;
			Write(serializer);
		}
		public void Notify<T>(T msg)
		{
			var serializer = new Serializer<T>();
			serializer.Message = msg;
			serializer.Seq = 0;
			Write(serializer);

			//user?.AddLastlyPacket()
		}

		public void Notify(MemoryStream protoStream)
		{
			Write(protoStream);
		}

		static public MemoryStream SerializeProtobuf<T>(int seq, T msg)
		{
			//MemoryStream stream = new MemoryStream();
			MemoryStream stream = Engine.Framework.Api.RmsMgr.GetStream();
			SerializeProtobufTo(stream, seq, msg);
			return stream;
		}

		static public void SerializeProtobufTo<T>(Stream output, int seq, T msg)
		{
			var proto = msg as Google.Protobuf.IMessage;
			int code = Engine.Framework.Id<T>.Value;
			output.Write(BitConverter.GetBytes(proto.CalculateSize() + sizeof(int) + sizeof(int) + sizeof(int)), 0, 4);
			output.Write(BitConverter.GetBytes(code), 0, 4);
			output.Write(BitConverter.GetBytes(seq), 0, 4);

			using (var co = new Google.Protobuf.CodedOutputStream(output, true))
			{
				proto.WriteTo(co);
			}

		}

		public class Serializer<T> : Engine.Framework.ISerializer
		{
			public void Serialize(Stream output)
			{
				SerializeProtobufTo<T>(output, Seq, Message);
			}
			internal int Seq = 0;
			public T Message;
		}


		//public class Notifier : Engine.Framework.INotifier
		//{
		//	public void Response<T>(T msg)
		//	{
		//		var serializer = new Serializer<T>();
		//		serializer.Message = msg;

		//		//var redis = Engine.Database.Management.Driver.GetSession("Redis");

		//		serializer.Seq = 0;
		//		tcp.Write(serializer);
		//	}
		//	public void Notify<T>(T msg)
		//	{
		//		var serializer = new Serializer<T>();
		//		serializer.Message = msg;

		//		serializer.Seq = 0;
		//		tcp.Write(serializer);
		//	}


		//	public void ResendResponse<T>(T msg)
		//	{
		//		var serializer = new Serializer<T>();
		//		serializer.Message = msg;

		//		//var redis = Engine.Database.Management.Driver.GetSession("Redis");


		//		serializer.Seq = 0;
		//		tcp.Write(serializer);
		//	}
		//	public void ResendNotify<T>(T msg)
		//	{
		//		var serializer = new Serializer<T>();
		//		serializer.Message = msg;

		//		serializer.Seq = 0;
		//		tcp.Write(serializer);
		//	}


		//	internal FrontTcpAgent tcp;
		//}


		// Atuhentication Login

		// Get User

		// If havent User create user

		// Get game from synchronize;


		public FrontTcpAgent()
		{
			OnRead = onRead;
			OnAccept = onAccept;
			OnDisconnect = onDisconnect;
		}

		private void onDisconnect()
		{
			lock (_tcps)
			{
				_tcps.Remove(this);
			}

			Debug.WriteLine("OnDisconnect() tcp count:" + _tcps.Count);

			//if (_userTask != null)
			//{
			//	if (_userTask.Idx != 0)
			//	{
			//		_userTask.CleanPlayerContext();

			//		// 로그인이 끝났음 바로 삭제
			//		Entities.UserTask.UnregLoginUsers(_userTask.Idx, this);
			//		//--Rpc.Stub.Synchronize.RemoveFromGuildChat(user.Guild.Id, this);
			//		//--Rpc.Stub.Synchronize.RemoveFromChannelChat(0, this);
			//		_userTask = null;
			//	}
			//	else
			//	{
			//		// 로그인 중인것으로 판단
			//		_userTask.PostMessage(() => {
			//			Entities.UserTask.UnregLoginUsers(_userTask.Idx, this);
			//			//--Rpc.Stub.Synchronize.RemoveFromGuildChat(user.Guild.Id, this);
			//			//--Rpc.Stub.Synchronize.RemoveFromChannelChat(0, this);
			//			_userTask = null;
			//		});
			//	}

			//}
		}

		private static HashSet<FrontTcpAgent> _tcps = new HashSet<FrontTcpAgent>();

		static int _cleanupCounter = 0;

		DateTime _acceptTime;

		private void onAccept(bool ret)
		{
			if (ret == false)
			{
				return;
			}

			_acceptTime = DateTime.Now;

			lock (_tcps)
			{
				_tcps.Add(this);
			}

			Debug.WriteLine("OnAccept() tcp count:" + _tcps.Count);
			//socket.SetSocketOption(SocketOptionLevel.IP, SocketOptionName.ReuseAddress, true);

			//LingerOption opts = new LingerOption(true, 1);
			//socket.SetSocketOption(SocketOptionLevel.Socket, SocketOptionName.Linger, opts);

			// protobuf는 압축 효율이 떨어져 끔
			//UseCompress = true;

			//var aes = System.Security.Cryptography.Aes.Create();
			var msg = new Protocol.Actions.Encript();
			msg.Key = string.Empty;// Convert.ToBase64String(aes.Key);
			msg.IV = string.Empty;// Convert.ToBase64String(aes.IV);

			//MemoryStream stream = new MemoryStream();
			using (MemoryStream stream = Engine.Framework.Api.RmsMgr.GetStream())
			{
				SerializeProtobufTo(stream, 0, msg);
				Write(stream);
			}
			//aesAlg = aes;

			_cleanupCounter++;
			if (_cleanupCounter == 100)
			{
				_cleanupCounter = 0;
				cleanupLongSessionSockets();
			}
		}

		void cleanupLongSessionSockets()
		{
			DateTime deadLine = DateTime.Now - TimeSpan.FromSeconds(10);
			int count = 0;
			lock (_tcps)
			{
				foreach(var tcp in _tcps)
				{
					if (tcp._acceptTime < deadLine)
					{
						tcp.Disconnect();
						count++;
					}
				}
			}

			if (count > 0)
				Console.WriteLine($"Force close {count} sockets.");
		}

		private int onRead(MemoryStream transferred)
		{
			int offset = 0;
			byte[] buffer = transferred.GetBuffer();
			while ((transferred.Length - offset) > sizeof(int))
			{

				int size = BitConverter.ToInt32(buffer, offset);

				if (size < 1 || size > 65535)
				{
					transferred.Seek(transferred.Length, SeekOrigin.Begin);
					Disconnect();
					return 0;
				}

				if (size > transferred.Length - offset)
				{
					break;
				}

				int code = BitConverter.ToInt32(buffer, offset + 4);
				int seq = BitConverter.ToInt32(buffer, offset + 8);
				int retryFlag = BitConverter.ToChar(buffer, offset + 12);
				int secureCode = BitConverter.ToInt32(buffer, offset + 16);


				//if (_userTask == null)
				//{
				//	_userTask = new Entities.UserTask();
				//	_userTask.Client = this;
				//}

				using (MemoryStream msg = Engine.Framework.Api.RmsMgr.GetStream("ForProtocolParse", buffer, offset + 12 + 8, size - 12 - 8))
				{
					var checkVersion = Protocol.Actions.CheckVersion.Parser.ParseFrom(msg);

					OnMessage(seq, checkVersion);
				}
				offset += size;
			}

			transferred.Seek(offset, SeekOrigin.Begin);
			return 0;

		}

		void OnMessage(int seq, Protocol.Actions.CheckVersion msg)
		{
			fillMsg(msg);

			//MemoryStream stream = new MemoryStream();
			using (MemoryStream stream = Engine.Framework.Api.RmsMgr.GetStream())
			{
				SerializeProtobufTo(stream, seq, msg);
				WriteWithoutQueue(stream, (IAsyncResult ar) =>
				{
					if (socket != null)
					{
						int len = socket.EndSend(ar);
					//socket.Shutdown(System.Net.Sockets.SocketShutdown.Both);
					//Disconnect(10);
				}
				});
			}
		}

		//public Entities.UserTask _userTask = null;

		void fillMsg(Protocol.Actions.CheckVersion msg)
		{
			FrontSettingContainer settingContainer = FrontSettingContainer.Instance;

			var whiteUsers = settingContainer.WhiteUsers;
			bool isWhiteUser = false;

			if (whiteUsers.TryGetValue(msg.DeviceId, out WhiteUser whiteUser) && whiteUser.Enabled)
				isWhiteUser = true;

			msg.ServiceStage = 5;
			msg.IsWhite = isWhiteUser;

			var maint = settingContainer.MaintStatus;
			//if (maint == null)
			//{
			//	msg.ClientVer = -1;
			//	return;
			//}
			if (maint != null && maint.State == 1)
			{
				if (!isWhiteUser)
				{
					msg.MaintenanceStatus = new Protocol.Entities.MaintenanceStatus()
					{
						State = 1,
						BeginTime = maint.BeginTime.Ticks,
						EndTime = maint.EndTime.Ticks,
						Msg = maint.Msg,
					};
					msg.ErrorCode = Protocol.ErrorCode.InspectingServer;
					return;
				}
			}

			// 최상의 VersionDef 결정
			var versions = settingContainer.VersionDefs;
			if(versions.Count == 0)
			{
				msg.ErrorCode = Protocol.ErrorCode.InvalidFrontSettings;
				return;
			}
			// Client에서 보낸 버전보다 같거나 작은 버전Entry를 찾는다.
			var found = versions.Find(v => v.MarketType == msg.MarketType && v.ClientVer <= msg.ClientVer);
			
			if (found == null)
			{
				msg.ErrorCode = Protocol.ErrorCode.InvalidVersion;
				msg.ClientUrl = msg.MarketType == 1 ? settingContainer.ClientUrlForGoogleStore : settingContainer.ClientUrlForAppleStore;
				return;
			}

			// 해당 ServerDef
			var serverDef = settingContainer.ServerDefs.Find(s => s.Id == found.ServerId);
			if(serverDef == null)
			{
				msg.ErrorCode = Protocol.ErrorCode.InvalidFrontSettings;
				return;
			}

			msg.ClientVer = found.ClientVer;
			msg.ServerAddress = serverDef.Address;
		}
	}
}
