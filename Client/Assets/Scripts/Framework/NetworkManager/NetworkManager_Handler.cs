using Engine.Framework;
using Google.Protobuf;
using Protocol.Actions;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using System.Text;
using System.Threading.Tasks;
using UnityEngine;

public partial class NetworkManager
{
	Handler _handler = new Handler();

	public partial class Handler
	{
		delegate Engine.Framework.Callback CliBinder(Engine.Framework.INotifier notifier, System.IO.Stream stream);
		static Dictionary<int, CliBinder> Binders = new Dictionary<int, CliBinder>();

		public static Callback Bind(INotifier notifier, int code, global::System.IO.Stream stream)
		{
			CliBinder binder = null;
			if (Binders.TryGetValue(code, out binder) == false) return () => { Debug.Log(string.Format("Code '{0}' is not have binder.", code)); };
			return binder(notifier, stream);
		}

		public void Init()
		{
			register(1, Protocol.Sync.Error.Parser);

			register(100, Protocol.Actions.Encript.Parser);
			register(101, Protocol.Actions.Login.Parser);
			register(102, Protocol.Actions.EnterRoom.Parser);
			register(103, Protocol.Actions.ExitRoom.Parser);
			register(104, Protocol.Actions.HandAction.Parser);
			register(105, Protocol.Actions.BuyChips.Parser);
			register(106, Protocol.Actions.Speech.Parser);
			register(107, Protocol.Actions.GetShopStatus.Parser);
			register(108, Protocol.Actions.BuyProduct.Parser);
			register(109, Protocol.Actions.DeveloperCmd.Parser);
			register(110, Protocol.Actions.ChangeProfile.Parser);
			register(111, Protocol.Actions.GetUserInfo.Parser);
			register(112, Protocol.Actions.GetTimeRewards.Parser);
			register(113, Protocol.Actions.FriendOperation.Parser);
			register(114, Protocol.Actions.GetFriendsStatus.Parser);
			register(115, Protocol.Actions.ExchangeFriendsGifts.Parser);
			register(116, Protocol.Actions.GetMailStatus.Parser);
			register(117, Protocol.Actions.ConsumeMail.Parser);
			register(118, Protocol.Actions.RoomBuyIn.Parser);
			register(119, Protocol.Actions.RoomSit.Parser);
			register(120, Protocol.Actions.CheckVersion.Parser);

			register(200, Protocol.Sync.RoomPredeal.Parser);
			register(201, Protocol.Sync.RoomPreflop.Parser);
			register(202, Protocol.Sync.RoomUserEnter.Parser);
			register(203, Protocol.Sync.RoomUserExit.Parser);
			register(204, Protocol.Sync.RoomHandAction.Parser);
			register(205, Protocol.Sync.PlayerInfo.Parser);
			register(206, Protocol.Sync.LeagueInfo.Parser);
			register(207, Protocol.Sync.LeaguePartialInfo.Parser);
			register(208, Protocol.Sync.LeagueSettleBegin.Parser);
			register(209, Protocol.Sync.LeagueSettleEnd.Parser);
			register(210, Protocol.Sync.Speech.Parser);
			register(211, Protocol.Sync.WealthInfo.Parser);
			register(212, Protocol.Sync.RoomUpdateState.Parser);
		}

		void register<T>(int id, MessageParser<T> parser) where T : IMessage<T>
		{
			Id<T>.Value = id;

			Binders.Add(id, (/*handler, */notifier, stream) =>
			{
				T msg = parser.ParseFrom(stream);
				string type = msg.GetType().Name;
				Debug.Log("MsgType:" + type);

				

				return () =>
				{
					//OnMessage(notifier, msg);

					Type handlerType = this.GetType();
					MethodInfo method = handlerType.GetMethod("OnMessage", BindingFlags.Instance | BindingFlags.Public, null, new Type[] { notifier.GetType(), msg.GetType() }, null);
					method.Invoke(this, new object[] { notifier, msg });

				};
			});
		}

		//void func<T>(Engine.Framework.INotifier notifier, System.IO.Stream stream)
		//{
		//	T msg = parser.ParseFrom(stream);
		//	string type = msg.GetType().Name;
		//	OnMessage(notifier, msg);
		//}

		public void OnMessage<T>(Engine.Framework.INotifier notifier, T msg)
		{
			Debug.Log("Default OnMessage<T>() call. T is " + msg.GetType().Name);
		}
	}
}
