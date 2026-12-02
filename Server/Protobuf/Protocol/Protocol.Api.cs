using Engine.Framework;
using Google.Protobuf;
using Google.Protobuf.Reflection;
using Protocol.Enums;
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Text;
using System.Threading.Tasks;

namespace Protocol
{
	/// <summary>
	/// Protocol dll API
	/// </summary>
	public class Api
	{
		/// <summary>
		/// RuntimeBindException callback type
		/// </summary>
		/// <param name="e"></param>
		/// <param name="handler"></param>
		/// <param name="mag"></param>
		public delegate void RuntimeBindException(Microsoft.CSharp.RuntimeBinder.RuntimeBinderException e, dynamic handler, Type mag);

		/// <summary>
		/// RuntimeBinderInternalCompilerException callback type
		/// </summary>
		/// <param name="e"></param>
		/// <param name="handler"></param>
		/// <param name="mag"></param>
		public delegate void RuntimeBinderInternalCompilerException(Microsoft.CSharp.RuntimeBinder.RuntimeBinderInternalCompilerException e, dynamic handler, Type mag);

		/// <summary>
		/// RuntimeBindExceptionCallback
		/// </summary>
		public static RuntimeBindException RuntimeBindExceptionCallback = (e, handler, msg) => {
			Console.WriteLine(string.Format("'{0}' has not handler for '{1}'", handler.GetType(), msg));
		};

		/// <summary>
		/// RuntimeBinderInternalCompilerExceptionCallback
		/// </summary>
		public static RuntimeBinderInternalCompilerException RuntimeBinderInternalCompilerExceptionCallback = (e, handler, msg) => {
			Console.WriteLine(string.Format("RuntimeBinderInternalCompilerException from '{0}'", msg));
			Console.WriteLine(e);
		};

		delegate global::Google.Protobuf.IMessage Deserializer(global::System.IO.MemoryStream stream);

		//delegate global::Engine.Framework.Task.Callback Binder(dynamic handler, Engine.Framework.INotifier notifier, global::System.IO.Stream stream);

#if UNITY_LIB
		delegate Engine.Framework.Callback Binder(object handler, INotifier notifier, global::System.IO.Stream stream);
#else
		delegate Engine.Framework.Callback Binder(dynamic handler, INotifier notifier, global::System.IO.Stream stream);
#endif
		static global::System.Collections.Generic.Dictionary<int, Deserializer> deserializer = new System.Collections.Generic.Dictionary<int, Deserializer>();
		static global::System.Collections.Generic.Dictionary<int, Binder> Binders = new global::System.Collections.Generic.Dictionary<int, Binder>();

		/// <summary>
		/// 프로토콜이 변경되어 호환성이 없어지면 숫자를 증가시켜 기존 version으로의 로그인을 막는다 (대충 년월일시간 포멧).
		/// </summary>
		public const int ProtocolVersion = 19013002;

		/// <summary>
		/// Protocol dll startup
		/// </summary>
		public static void StartUp(bool isFrontServer = false)
		{
			if(isFrontServer)
			{
				return;
			}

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
			register(121, Protocol.Actions.BeginPurchase.Parser);
			register(122, Protocol.Actions.EndPurchase.Parser);
			register(123, Protocol.Actions.CancelPurchase.Parser);
			register(124, Protocol.Actions.ShowHoleCards.Parser);
			register(125, Protocol.Actions.Heartbeat.Parser);
			register(126, Protocol.Actions.BeginPractice.Parser);
			register(127, Protocol.Actions.EndPractice.Parser);
			register(128, Protocol.Actions.ClaimAdRewards.Parser);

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
			register(213, Protocol.Sync.ShowHoleCards.Parser);
			register(214, Protocol.Sync.TickerInfo.Parser);
			register(215, Protocol.Sync.EventsInfo.Parser);
			register(216, Protocol.Sync.KickOut.Parser);

#if UNITY_LIB
			registerEnumReflections();
#endif
		}

		static void registerEnumReflections()
		{
			// 효과없음.
			//FileDescriptor.ForceReflectionInitialization<ErrorCode>();
			//FileDescriptor.ForceReflectionInitialization<MiscActionTypes>();
		}

		static void register<T>(int id, MessageParser<T> parser) where T : IMessage<T>
		{
			Id<T>.Value = id;

			Api.Binders.Add(id, (handler, notifier, stream) =>
			{
				var msg = parser.ParseFrom(stream);
				stream.Dispose();
				return () => {

					
#if UNITY_LIB
					Type handlerType = handler.GetType();
					MethodInfo method = handlerType.GetMethod("OnMessage", BindingFlags.Instance | BindingFlags.Public, null, new Type[] { notifier.GetType(), msg.GetType() }, null);
					method.Invoke(handler, new object[] { notifier, msg });
					
#else
					try
					{
						Type handlerType = handler.GetType();

						if (handlerType.GetMethod("OnPreMessage") != null)
							handler.OnPreMessage(notifier, msg);

						handler.OnMessage(notifier, msg);
					}
					catch (Microsoft.CSharp.RuntimeBinder.RuntimeBinderException e)
					{
						RuntimeBindExceptionCallback(e, handler, msg.GetType());
					}
					catch (Microsoft.CSharp.RuntimeBinder.RuntimeBinderInternalCompilerException e)
					{
						RuntimeBinderInternalCompilerExceptionCallback(e, handler, msg.GetType());
					}
					catch(GameException e)
					{
						var error = new Protocol.Sync.Error() { ErrorCode = (ErrorCode)e.ErrorCode };
						if (!string.IsNullOrEmpty(e.Message))
							error.ErrorDesc = e.Message;
						error.StackInfo = e.StackTrace;
						notifier.Notify(error);
					}
					catch (Exception e)
					{
						var error = new Protocol.Sync.Error() { ErrorCode = ErrorCode.Fail};
						error.ErrorDesc = e.Message;
						error.StackInfo = e.StackTrace;
						notifier.Notify(error);
					}
					//catch { throw; }
#endif
				};

			});

			Api.deserializer.Add(id, (stream) => {
				var msg = parser.ParseFrom(stream);
				stream.Dispose();
				return msg;
			});
		}

		/// <summary>Build Message Handling Callback Binds</summary>
#if UNITY_LIB
		public static Callback Bind(object handler, INotifier notifier, int code, global::System.IO.Stream stream)
#else
		public static Callback Bind(dynamic handler, INotifier notifier, int code, global::System.IO.Stream stream)
#endif
		{
			Binder binder = null;
			if (Api.Binders.TryGetValue(code, out binder) == false) return () => { Console.WriteLine(string.Format("Code '{0}' is not have binder.", code)); };

			return binder(handler, notifier, stream);

		}

		/// <summary>Deserialize to the proto class</summary>
		public static global::Google.Protobuf.IMessage Deserialize(int code, global::System.IO.MemoryStream stream)
		{

			if (Api.deserializer.TryGetValue(code, out Deserializer callback) == true)
			{
				return callback(stream);
			}
			return null;
		}

		/// <summary>Serialize Proto class</summary>
		static public void Serialize<T>(Stream output, int seq, T msg)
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

	}

}
