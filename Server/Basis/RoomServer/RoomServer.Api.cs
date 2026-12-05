using Basis.CDB;
using Engine.Framework;
using Google.Protobuf;
using Protocol.Entities;
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using System.Threading;
using System.Threading.Tasks;
using static RoomServer.Api;

namespace RoomServer
{
    public class Api
    {
		static public float Benchmark_RoomExecuteTime = 0;

		//TODO: NotiSerializer 중복
		public class Serializer<T> : Engine.Framework.ISerializer
		{
			public void Serialize(Stream output)
			{
				Protocol.Api.Serialize<T>(output, Seq, Message);
				//SerializeProtobufTo(output, Seq, Message);
			}
			//static public void SerializeProtobufTo(Stream output, int seq, T msg)
			//{
			//	var proto = msg as Google.Protobuf.IMessage;
			//	int code = Engine.Framework.Id<T>.Value;
			//	output.Write(BitConverter.GetBytes(proto.CalculateSize() + sizeof(int) + sizeof(int) + sizeof(int)), 0, 4);
			//	output.Write(BitConverter.GetBytes(code), 0, 4);
			//	output.Write(BitConverter.GetBytes(seq), 0, 4);

			//	using (var co = new Google.Protobuf.CodedOutputStream(output, true))
			//	{
			//		proto.WriteTo(co);
			//	}
			//}
			internal int Seq = 0;
			public T Message;
		}

		public delegate void RoomNotifyCb(int playerUid, ISerializer msg, bool doNotDefer);
		public delegate void RoomNotifyAllCb(int[] playerUids, ISerializer msg, int debug);
		public delegate void RoomKickOutCb(int playerUid, int playerToken, bool disconnect);
		public delegate void RoomSpendMoneyCb(RoomSpentMoneySaveContext ctx);
		public delegate void RoomLoseCb(RoomResultSaveContext ctx);
		public delegate void RoomWinCb(RoomResultSaveContext ctx);
		public delegate void RoomRefundCb(RoomResultSaveContext ctx);

		public static RoomNotifyCb RoomNotify;
		public static RoomNotifyAllCb RoomNotifyAll;
		public static RoomKickOutCb RoomKickOut;
		public static RoomSpendMoneyCb RoomSpendMoney;
		public static RoomLoseCb OnRoomLose;
		public static RoomWinCb OnRoomWin;
		/// <summary>
		/// 언콜드 벳 반환(ctx.RefundChips)을 계정 머니에 더하는 콜백(R1). 승리 통계·리그 획득 머니에 넣지 않아야 한다.
		/// 임시 가정: Application이 아직 연결하지 않았으면(null) Room이 OnRoomWin으로 대신 지급한다(머니는 맞고 승리 통계가 오염될 수 있음).
		/// </summary>
		public static RoomRefundCb OnRoomRefund;

		static int _nextUserToken = 1;
		public static int GetNextUserToken()
		{
			return Interlocked.Increment(ref _nextUserToken);
		}

		static public void StartUp()
		{
			Singleton<RoomLayer>.Instance.Start();
			//Engine.Framework.Api.AddLayer(Singleton<RoomLayer>.Instance);

//#if !DEBUG
//			Engine.Framework.Task task = new Engine.Framework.Task(Singleton<RoomLayer>.Instance);
//			task.PostMessage(() =>
//			{
//				Room room = RoomContainer.Instance.AddNewDevRoom(new RoomConfig() { MinBuyIn = 1000, SBlind = 100 });
//				room.SetRandomSeed(0);
//				room.CreateAIs(3, HoldemLogic.AIModes.AlwaysCall);

//				room = RoomContainer.Instance.AddNewDevRoom(new RoomConfig() { MinBuyIn = 1000, SBlind = 100 });
//				room.SetRandomSeed(0);
//				room.CreateAIs(3, HoldemLogic.AIModes.Smart);
//			});
//#endif
		}

		static public void CleanUp()
		{
			Singleton<RoomLayer>.Instance.Stop();
		}

	}
}
