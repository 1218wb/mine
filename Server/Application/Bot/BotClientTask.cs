using Google.Protobuf;
using Protocol.Entities;
using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Linq;
using System.Text;
using System.Threading;
using System.Threading.Tasks;

namespace Bot
{
	public partial class BotClientTask : Engine.Network.Rpc.Client
	{
		public class Layer : Engine.Framework.Layer { }

		public enum States
		{
			Disconnected,
			TryConnect,
			Connected,
			TryLogin,
			LoginFailed,
			Ready,
		}
		public States State { get; private set; } = States.Disconnected;

		public Protocol.ErrorCode LastErrorCode { get; private set; } = Protocol.ErrorCode.None;
		public string LastProtocol { get; private set; }
		public Type LastReceivedProtocol { get; private set; }
		public IMessage LastReceivedMessage { get; private set; }

		public Type LastReceivedProtocol2 { get; private set; }
		public IMessage LastReceivedMessage2 { get; private set; }
		public Type LastReceivedProtocol3 { get; private set; }
		public IMessage LastReceivedMessage3 { get; private set; }

		public float LastResponseTime
		{
			get
			{
				if (LastSendTime.Ticks == 0)
					return 0;
				if (_LastResponseTime == 0)
					return (float)(DateTime.Now - LastSendTime).TotalSeconds;
				return (float)_LastResponseTime;
			}
		}

		private float _LastResponseTime;
		private DateTime LastSendTime;

		public PlayerStatus PlayerStatus;

		public string MakeStateString()
		{
			return string.Intern($"{State} / {LastProtocol??"-"} / {LastErrorCode} / {this.RoomStatus?.RoomUid}" );
		}

		// Front서버 접속용 Client인가
		public bool IsFrontClient { get; set; }
		public OnLoginResultEvent OnContactFront;

		public string LoginId { get; set; }

		public RoomStatus RoomStatus { get { return _RoomStatus; } private set {
				_RoomStatus = value;
			} }
		RoomStatus _RoomStatus;
		//int SeatIdx = -1;

		public TaskCompletionSource<bool> tcs;
		public CancellationToken CancelToken;

		BotStates botState;

		enum BotStates
		{
			None,
			WaitMyTurnOrMatchEnd,
		}

		const bool USE_COMPRESSION = false;
		public BotClientTask() : base(Engine.Framework.Singleton<BotClientTask.Layer>.Instance, USE_COMPRESSION)
		{
		}

		protected override void onTryConnect()
		{
			this.State = States.TryConnect;
			base.onTryConnect();
		}

		protected override void onDisconnect()
		{
			this.State = States.Disconnected;
			base.onDisconnect();
			//if (tcs != null)
			//	tcs.TrySetCanceled();
		}

		protected override void onConnect(bool ret)
		{
			this.State = ret ? States.Connected : States.Disconnected;
			if (!ret && LastErrorCode == Protocol.ErrorCode.None)
				LastErrorCode = Protocol.ErrorCode.HostUnreachable;

			base.onConnect(ret);
		}


		public void Send<T>(T msg, AsyncCallback<T> callback)	where T : Google.Protobuf.IMessage<T>
		{
			LastProtocol = msg.GetType().Name;
			LastSendTime = DateTime.Now;
			_LastResponseTime = 0;
			LastErrorCode = Protocol.ErrorCode.None;

			base.Request(msg, ret =>
			{
				_LastResponseTime = (float)(DateTime.Now - LastSendTime).TotalSeconds;

				LastReceivedProtocol3 = LastReceivedProtocol2;
				LastReceivedMessage3 = LastReceivedMessage2;

				LastReceivedProtocol2 = LastReceivedProtocol;
				LastReceivedMessage2 = LastReceivedMessage;

				LastReceivedProtocol = ret.GetType();
				LastReceivedMessage = ret;

				callback(ret);
			});
		}

        public void EnterRoom()
        {
            var msg = new Protocol.Actions.EnterRoom();
            Send(msg, (resp) =>
            {
				if (msg.ErrorCode == Protocol.ErrorCode.None)
					this.RoomStatus = resp.RoomStatus;
				Debug.WriteLine("Bot EnterRoom. RoomId:" + resp.RoomStatus?.RoomUid);
            });
        }

        public void ExitRoom()
        {
            var msg = new Protocol.Actions.ExitRoom();
            Send(msg, (resp) =>
            {
				this.RoomStatus = null;
			});
        }


		void doCheckVersion()
		{
			Protocol.Actions.CheckVersion checkVersion = new Protocol.Actions.CheckVersion();
			checkVersion.MarketType = 1;
			checkVersion.ClientVer = 1;

			Send(checkVersion, (ret) =>
			{
				if (ret.ClientVer == 0)
					LastErrorCode = Protocol.ErrorCode.Fail;
				Disconnect();

				if (OnContactFront != null)
				{
					var cb = OnContactFront;
					OnContactFront = null;
					cb(ret.ClientVer != 0);
				}
			});
		}

		void doLogin()
		{
			Protocol.Actions.Login login = new Protocol.Actions.Login();
			login.Id = LoginId;
			login.DebugClient = true;
			login.IsFromTitle = true;
			login.ClientVer = -1;
			login.MarketType = 1;
			login.ProtoVer = Protocol.Api.ProtocolVersion;
			this.State = States.TryLogin;

			Send(login, (ret) =>
			{
				this.State = (ret.ErrorCode == Protocol.ErrorCode.None) ? States.Ready : States.LoginFailed;
				
				if (ret.ErrorCode == Protocol.ErrorCode.AlreadyLoggedIn)
				{
					doLogin();
					return;
				}
				bool success = ret.ErrorCode == Protocol.ErrorCode.None;
				if (!success)
				{
					LastErrorCode = ret.ErrorCode;
					Disconnect();
				}

				PlayerStatus = ret.PlayerStatus;
				int playerUid = ret.PlayerStatus == null ? 0 : ret.PlayerStatus.Uid;
				Debug.WriteLine($"Login Result: {ret.ErrorCode} playerUid: {playerUid}");

				
				if (OnLoginResult != null)
				{
					var cb = OnLoginResult;
					OnLoginResult = null;
					cb(success);
				}
			});
		}

	}

	
}
