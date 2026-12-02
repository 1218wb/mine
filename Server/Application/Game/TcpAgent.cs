using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Security.Cryptography;
using System.Text;
using System.Threading.Tasks;
namespace Application.Game
{

	public class TcpAgent : Engine.Network.Protocol.Tcp, Engine.Framework.INotifier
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
		//public Engine.Framework.INotifierInfo GetInfo()
		//{

		//}

		public void Notify(MemoryStream protoStream)
		{
			Write(protoStream);
		}

		public void NotifyKickOut<T>(T msg)
		{
			MemoryStream stream = Engine.Framework.Api.RmsMgr.GetStream();
			SerializeProtobufTo(stream, 0, msg);
			writeKickoutMsg(stream);
		}

		static public void NotifyAll(MemoryStream stream, int[] playerUids)
		{
			foreach (int playerUid in playerUids)
			{
				TcpAgent agent = Entities.UserTask.FindLoginUser(playerUid);
				if (agent != null)
				{
					agent.Write(stream);
				}
			}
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


		public class Notifier : Engine.Framework.INotifier
		{
			public void Response<T>(T msg)
			{
				var serializer = new Serializer<T>();
				serializer.Message = msg;

				//var redis = Engine.Database.Management.Driver.GetSession("Redis");

				tcp._userTask?.AddLastlyPacket(Seq, msg);

				serializer.Seq = Seq;
				tcp.Write(serializer);
			}
			public void Notify<T>(T msg)
			{
				var serializer = new Serializer<T>();
				serializer.Message = msg;

				tcp._userTask?.AddLastlySyncPacket(Seq, msg);

				serializer.Seq = 0;
				tcp.Write(serializer);
			}


			public void ResendResponse<T>(T msg)
			{
				var serializer = new Serializer<T>();
				serializer.Message = msg;

				//var redis = Engine.Database.Management.Driver.GetSession("Redis");


				serializer.Seq = Seq;
				tcp.Write(serializer);
			}
			public void ResendNotify<T>(T msg)
			{
				var serializer = new Serializer<T>();
				serializer.Message = msg;

				serializer.Seq = 0;
				tcp.Write(serializer);
			}


			internal int Seq;
			internal TcpAgent tcp;
			internal int Reconnect = 0;
		}

		public DateTime LastHeartBeatTime { get; private set; }
		
		public bool DebugClient { get; set; }

		public TcpAgent()
		{
			OnRead = onRead;
			OnAccept = onAccept;
			OnDisconnect = onDisconnect;
		}

		private void onDisconnect()
		{
			lock (tcps)
			{
				tcps.Remove(this);
			}



			if (_userTask != null)
			{
				if (_userTask.Idx != 0)
				{
					_userTask.SemiExitRoom();
//#if !DEBUG
					//_userTask.ExitRoom();
//#endif
					// 로그인이 끝났음 바로 삭제
					Entities.UserTask.UnregLoginUsers(_userTask.Idx, this);
					//--Rpc.Stub.Synchronize.RemoveFromGuildChat(user.Guild.Id, this);
					//--Rpc.Stub.Synchronize.RemoveFromChannelChat(0, this);
					_userTask = null;
				}
				else
				{
					// 로그인 중인것으로 판단
					_userTask.PostMessage(() => {
						Entities.UserTask.UnregLoginUsers(_userTask.Idx, this);
						//--Rpc.Stub.Synchronize.RemoveFromGuildChat(user.Guild.Id, this);
						//--Rpc.Stub.Synchronize.RemoveFromChannelChat(0, this);
						_userTask = null;
					});
				}

			}
		}

		private static HashSet<TcpAgent> tcps = new HashSet<TcpAgent>();
		
		private void onAccept(bool ret)
		{
			if (ret == false)
			{
				return;
			}

			LastHeartBeatTime = DateTime.Now;

			lock (tcps)
			{
				tcps.Add(this);
			}

			// protobuf는 압축 효율이 떨어져 끔
			//UseCompress = true;
			
			var msg = new Protocol.Actions.Encript();
			Aes aes = null;
			//aes = System.Security.Cryptography.Aes.Create();
			//msg.Key = Convert.ToBase64String(aes.Key);
			//msg.IV = Convert.ToBase64String(aes.IV);

			//MemoryStream stream = new MemoryStream();
			MemoryStream stream = Engine.Framework.Api.RmsMgr.GetStream();
			SerializeProtobufTo(stream, 0, msg);
			Write(stream);

			aesAlg = aes;
		}


		private int onRead(MemoryStream transferred)
		{
			LastHeartBeatTime = DateTime.Now;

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


				if (_userTask == null)
				{
					_userTask = new Entities.UserTask();
					_userTask.Client = this;
				}

				//using (MemoryStream msg = new MemoryStream(buffer, offset + 12 + 8, size - 12 - 8, true, true))
				MemoryStream msg = Engine.Framework.Api.RmsMgr.GetStream("TcpAgent.onRead.Bind", buffer, offset + 12 + 8, size - 12 - 8);
				
					var callback = Protocol.Api.Bind(_userTask,
														new Notifier() { Seq = seq, tcp = this, Reconnect = retryFlag },
														code,
														msg);

					_userTask.PostMessage(callback);
				
				//var cis = new Google.Protobuf.CodedInputStream(msg);

				offset += size;
			}

			transferred.Seek(offset, SeekOrigin.Begin);
			return 0;

		}


		public Entities.UserTask _userTask { get; private set; }

		static public void DisconnectZombiTcps()
		{
			List<TcpAgent> zombies = new List<TcpAgent>();

			// 마지막 패킷받은 시각이 zombiTime이전이면 접속을 끊는다.
			DateTime zombiTime = DateTime.Now - TimeSpan.FromSeconds(Const.RemoteConfig.HeartbitSecs + 30);
			lock (tcps)
			{
				foreach (var tcp in tcps)
				{
					if (tcp.LastHeartBeatTime < zombiTime && !tcp.DebugClient)
						zombies.Add(tcp);
				}
			}

			foreach (TcpAgent tcp in zombies)
			{
				tcp.Disconnect();
			}
		}

	}

}
