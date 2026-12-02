using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using Basis.CDB;
using Basis.Data.Models;
using Engine.Framework;
using Engine.Framework.Utils;
using Newtonsoft.Json;
using Protocol;
using Protocol.Entities;
using RoomServer;
//using Protocol.Messages.Synchronize;

namespace Application.Game.Entities
{
	public partial class UserTask : Engine.Framework.Task, Engine.Framework.Recycler.IRecyclable, IErrorHandler
	{
		public UserTask() : base(Engine.Framework.Singleton<UserLayer>.Instance)
		{
		}

		protected override void OnException(Exception e)
		{
			Console.WriteLine(e);
			//--Logger.Ins.WriteError(e.Message);
			Api.ReturnError(Client, ErrorCode.Fail);
		}

		public void OnError(int errorCode, string errorDesc, string stackInfo)
		{
			ErrorCode code = (ErrorCode)errorCode;
			Console.WriteLine($"Error[{code.ToString()}] {errorDesc} \r\n{stackInfo}");
			Api.ReturnError(Client, code, errorDesc, stackInfo);
		}

		public void OnError(ErrorCode errorCode, string errorDesc, string stackInfo)
		{
			OnError((int)errorCode, errorDesc, stackInfo);
		}

		internal string AccountKey { get; private set; }

		internal Player Player { get; private set; } = new Basis.Data.Models.Player();

		internal int GlobalMailNoti = 0;

		internal bool HasFriendRequest = false;

		internal PlayerHandCntStats _handCntStats = null;
		internal PlayerHandCntStats HandCntStats
		{
			get
			{
				if (_handCntStats == null)
					_handCntStats = JsonConvert.DeserializeObject<PlayerHandCntStats>(this.Player.HandCntStatsJ);
				return _handCntStats;
			}
		}
		internal PlayerHandMaxStats _handMaxStats = null;
		internal PlayerHandMaxStats HandMaxStats
		{
			get
			{
				if (_handMaxStats == null)
					_handMaxStats = JsonConvert.DeserializeObject<PlayerHandMaxStats>(this.Player.HandMaxStatsJ);
				return _handMaxStats;
			}
		}

		internal int RoomUid { get; private set; }
		internal int RoomUserToken { get; private set; }

		internal bool WillResponse = false;
		internal void BeginResponse()
		{
			WillResponse = true;
		}
		internal void EndResponse()
		{
			WillResponse = false;
			foreach(var entry in NotiQueue)
				(Client as TcpAgent).Write(entry);
			NotiQueue.Clear();
		}

		internal List<MemoryStream> NotiQueue = new List<MemoryStream>();
		internal void AddRoomNoti(MemoryStream ms, int debug = 0)
		{
			if (WillResponse)
			{
				if (debug == 1)
				{
					Debug.WriteLine("AddRoomNoti - Q " + Player.Id);
				}

				NotiQueue.Add(ms);
			}
			else
			{
				if (debug == 1)
				{
					Debug.WriteLine("AddRoomNoti" + Player.Id);
				}
				(Client as TcpAgent).Write(ms);
			}
		}

		public enum LgDataResolveState
		{
			Unknwon,
			Normal,
			NeedResolve,
		}
		internal LgDataResolveState _resolveState;
		internal bool NeedSendZoneStatus;

		public PlayerStatus BuildPlayerStatus()
		{
			PlayerStatus status = new PlayerStatus();
			status.Uid = this.Player.Id;
			status.Nickname = this.Player.Nickname;
			status.ProfileJson = this.Player.ProfileJ;
			status.Lv = this.Player.Lv;
			status.Exp = this.Player.Exp;
			status.Money = this.Player.Money;
			status.Ruby = this.Player.Ruby;
			status.FreeGiftTime = this.Player.FreeGiftTime.Ticks;
			return status;
		}

		public WealthStatus BuildWealthStatus()
		{
			WealthStatus status = new WealthStatus();
			status.Lv = this.Player.Lv;
			status.Exp = this.Player.Exp;
			status.Money = this.Player.Money;
			status.Ruby = this.Player.Ruby;
			return status;
		}

		public int CalcGlobalMailCount()
		{
			PlayerGlobalMailStatus gmailStatus = JsonConvert.DeserializeObject<PlayerGlobalMailStatus>(Player.GMailStatusJ);
			var gmails = Singleton<Schedulers.GlobalMailCacheScheduler>.Instance.GlobalMails;
			int counter = 0;
			DateTime minTime = ServerClock.Time - TimeSpan.FromDays(MiscCDB.Instance.MailExpirationDays);
			// 유효한 메일을 추린다.
			foreach (var gmail in gmails)
			{
				// Base ID 이하이면 이미 받은 메일.
				// IDs는 받은 메일들.
				if (gmailStatus.Base < gmail.Id && (gmailStatus.IDs == null || !gmailStatus.IDs.Contains(gmail.Id)))
					if (minTime <= gmail.SendTime)
						counter++;
			}
			return counter;
		}

		/// <summary>
		/// Json화를 위해 GlobalMailStatus를 최소로 축소시킨다.
		/// 만약, IDs가 [3,4,5,6,9,10]이면 마지막 연속 숫자인 6이 새로운 BaseId가 되고 IDs는 [9,10]만 남긴다.
		/// 여기서 7이 GlobalMail에 없는 ID이면 연속으로 인정해 준다.
		/// </summary>
		public void OptimizeGlobalMailStatus(PlayerGlobalMailStatus status)
		{
			if (status.IDs.IsNullOrEmpty())
				return;
			var gmails = Singleton<Schedulers.GlobalMailCacheScheduler>.Instance.GlobalMails;

			int baseId = status.Base;
			int i;
			for(i=0; i< status.IDs.Length; i++)
			{
				int id = status.IDs[i];

				if (baseId + 1 != id  // 더이상 연속적이지 않으므로 중단.
					&& gmails.Find(g => g.Id == id) != null) // 단, ID가 존재하는 경우만. 존재하지 않을 땐 연속으로 인정한다.
					break;
				baseId = id; // 연속되고 있으므로 baseId를 계속 올려줌.
			}
			if(status.Base != baseId)
			{
				status.Base = baseId;
				status.IDs = status.IDs.SubArray(i, status.IDs.Length - i);
			}
		}

		//internal HandleLastlyPacket LastlyPacket { get; set; } = new HandleLastlyPacket();


		public Engine.Framework.INotifier Client = null;

		public void DefaultErrorResponse(int code, string desc)
		{
			Protocol.Sync.Error msg = new Protocol.Sync.Error() { ErrorCode = (ErrorCode)code, ErrorDesc = desc };
			//if (desc != null)
			//	msg.ErrorDesc = desc;
			
			Client.Response(msg);
			return;
		}

		private bool CopyFrom(UserTask trash)
		{
			throw new NotImplementedException();
			//if (Account.Idx != trash.Idx)
			//{
			//	return false;
			//}

			//Account = trash.Account;
			//CharacterContainer = trash.CharacterContainer;
			//Currency = trash.Currency;
			//SoulContainer = trash.SoulContainer;
			//MaterialContainer = trash.MaterialContainer;
			//GearContainer = trash.GearContainer;
			//JewelContainer = trash.JewelContainer;
			//StageContainer = trash.StageContainer;
			//LostTower = trash.LostTower;
			//BuildingContainer = trash.BuildingContainer;
			//Party = trash.Party;
			//StockContainer = trash.StockContainer;
			//Costumes = trash.Costumes;
			//QuestContainer = trash.QuestContainer;
			//Guild = trash.Guild;
			//ShopContainer = trash.ShopContainer;
			//LimitTimeContainer = trash.LimitTimeContainer;
			//Attention = trash.Attention;
			//EntranceTicketContainer = trash.EntranceTicketContainer;
			//Tutorial = trash.Tutorial;
			//return true;
		}

		public static Dictionary<int, TcpAgent> _loginUsers = new Dictionary<int, TcpAgent>();

		internal int Idx => Player.Id;

		public int Id = 0;
		int Engine.Framework.Recycler.IRecyclable.Id => Player.Id;
		public void Restore() { }
		public void Empty() { }

		internal static UserTask FindUserTaskByNickname(string nickname)
		{
			lock (_loginUsers)
			{
				foreach (var val in _loginUsers.Values)
					if (val._userTask != null)
						if (val._userTask.Player.Nickname == nickname)
							return val._userTask;
			}
			return null;
		}

		internal static TcpAgent FindLoginUser(int playerUid)
		{
			TcpAgent user = null;
			lock (_loginUsers)
			{
				if (_loginUsers.TryGetValue(playerUid, out user) == false)
				{
					return null;
				}
			}
			return user;
		}

		public static bool RegLoginUsers(int playerUid, UserTask user)
		{
			lock (_loginUsers)
			{
				TcpAgent prevAgent;
				if(_loginUsers.TryGetValue(playerUid, out prevAgent))
				{
					return false;
				}
				_loginUsers.Remove(playerUid);
				_loginUsers.Add(playerUid, user.Client as TcpAgent);
			}
			/*--
			user.PostMessage(() => {
				var query = new Engine.Database.Management.Driver.Query();
				query.OverrideQuery = () => {

					//Redis에 접속한 서버가 어딘지 기록해둔다.
					var redis = Engine.Database.Management.Driver.GetSession("Redis");
					var db = (redis as Engine.Database.Management.NoSql.Redis).GetDatabase(1);
					var remain = Basis.Data.Api.Time.Now.Date.AddDays(1) - Basis.Data.Api.Time.Now;
					db.HashSet($"Session:{idx}", idx, Api.ServerId);
					db.KeyExpire($"Session:{idx}", remain, StackExchange.Redis.CommandFlags.None);
				};

				query.ExecuteAsync(() => {
					if (query.Exception != null)
					{
						//Console.WriteLine(query.Exception.ToString());
						return;
					};
				});
			});
			--*/
			return true;
		}

		public static void UnregLoginUsers(int idx, TcpAgent user)
		{
			lock (_loginUsers)
			{
				_loginUsers.TryGetValue(idx, out TcpAgent before);
				if (before == user)
				{
					_loginUsers.Remove(idx);
				}
			}
		}

		public void ExitRoom()
		{
			if (RoomUid != 0)
			{
				RoomRequest_Exit rr = new RoomRequest_Exit();
				rr.i_PlayerUid = this.Player.Id;
				rr.i_UserToken = this.RoomUserToken;
				rr.i_Nickname = this.Player.Nickname;
				rr.i_RoomUid = this.RoomUid;

				rr.DoRequest(this, null);

				RoomUid = 0;
			}
		}

		public void SemiExitRoom()
		{
			if (RoomUid != 0)
			{
				RoomRequest_SemiExit rr = new RoomRequest_SemiExit();
				rr.i_PlayerUid = this.Player.Id;
				rr.i_UserToken = this.RoomUserToken;
				rr.i_Nickname = this.Player.Nickname;
				rr.i_RoomUid = this.RoomUid;

				rr.DoRequest(this, null);

				RoomUid = 0;
			}
		}

		void ReEnterRoom(Protocol.Actions.EnterRoom enterRoom, Action<RoomRequest_Enter> cb)
		{
			PlayerProfile profile = JsonConvert.DeserializeObject<PlayerProfile>(this.Player.ProfileJ);
			RoomRequest_Enter rr = new RoomRequest_Enter();
			rr.i_PlayerUid = this.Player.Id;
			rr.i_PlayerMoney = this.Player.Money;
			rr.i_BuyIn = enterRoom.BuyIn;
			rr.i_AutoReBuy = enterRoom.AutoReBuy;
			rr.i_AutoTopOff = enterRoom.AutoTopOff;
			rr.i_Nickname = this.Player.Nickname;
			rr.i_PortraitEx = profile.PortraitNo == 0 ? profile.FbUserId : profile.PortraitNo;
			rr.i_StageId = enterRoom.StageId;
			rr.i_WantRoomUid = enterRoom.RoomUid;
			rr.i_prevRoomIdxForRoomChanging = 0;
			rr.DoRequest(this, () =>
			{
				cb(rr);
			});
		}

		protected override void OnUpdate()
		{


		}

		internal void PostMessage<T>(T msg, Engine.Framework.INotifier notifier) where T : Google.Protobuf.IMessage<T>
		{
			dynamic user = this;
			this.PostMessage(() => {
				user.OnMessage(notifier, msg);
			});
		}


		public void AddLastlyPacket<T>(int seq, T msg) //where T : Google.Protobuf.IMessage<T>
		{
			//--LastlyPacket.AddLastResPacket(msg, Account.Idx, seq);
		}


		public void AddLastlySyncPacket<T>(int seq, T msg) //where T : Google.Protobuf.IMessage<T>
		{
			//--LastlyPacket.AddSyncResPacket(msg, Account.Idx, seq);
		}


		public bool IsMissingPacket(Engine.Framework.INotifier notifier)
		{
			return false;

			//var seq = ((Application.Game.Protocol.TcpAgent.Notifier)notifier).Seq;
			//var reconnected = ((Application.Game.Protocol.TcpAgent.Notifier)notifier).Reconnect;
			//if (reconnected <= 0)
			//	return false;


			//if (LastlyPacket.IsExistsSeq(seq))
			//{
			//	Logger.Ins.WriteInfo("IsMissingPacket is true 1");
			//	return true;
			//}


			//else
			//{
			//	var retVal = Scheduler.RememberProtocol.GetJsonVal(Account.Idx, seq);
			//	if (retVal == null)
			//		return false;


			//	if (retVal.Seq == seq)
			//	{
			//		LastlyPacket.SetLastlyPacket(retVal);

			//		Logger.Ins.WriteInfo("IsMissingPacket is true 2");
			//		return true;
			//	}
			//}

			//return false;
		}


		// 응답 재전송
		public void ResendResponse<T>(INotifier notifier, T obj)
		{
			//obj = Newtonsoft.Json.JsonConvert.DeserializeObject<T>(LastlyPacket.LastlyCommitPacket.JsonString);
			//((Application.Game.Protocol.TcpAgent.Notifier)notifier).ResendResponse(obj);


			//foreach (var info in LastlyPacket.LastlyCommitPacket.SyncList)
			//{
			//	ResendSyncPacket(notifier, info);
			//}
		}

		//private void ResendSyncPacket(INotifier notifier, HandleLastlyPacket.SyncInfo info)
		//{
		//	var syncJsonString = info.SyncJsonString;

		//	switch (info.SyncName)
		//	{
		//		case "Schema.Protobuf.Message.Synchronize.SyncParty":
		//			{
		//				var obj = Newtonsoft.Json.JsonConvert.DeserializeObject<SyncParty>(info.SyncJsonString);
		//				if (obj != null)
		//					((Protocol.TcpAgent.Notifier)notifier).ResendNotify(obj);

		//			}
		//			break;

		//		case "Schema.Protobuf.Message.Synchronize.SyncGuardians":
		//			{
		//				var obj = Newtonsoft.Json.JsonConvert.DeserializeObject<SyncGuardians>(syncJsonString);
		//				if (obj != null)
		//					((Protocol.TcpAgent.Notifier)notifier).ResendNotify(obj);
		//			}
		//			break;

		//	}
		//}


		//public void NotifySystemMsg(Schema.Protobuf.Message.Synchronize.SyncNotify msg)
		//{
		//	Client.Notify(msg);
		//}
	}
}
