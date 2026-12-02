using UnityEngine;
using System;
using Game.Entity;
using Game.View.GUI;

public partial class NetworkManager
{

	public partial class Handler
	{
		static int alreadyLoginedCount = 0;

		/// <summary> 로그인 콜백 </summary>
		public void OnMessage(Engine.Framework.INotifier notifier, Protocol.Actions.Login msg)
		{
			if (FrontInfo.loggingAllowed) NetworkManager._RecvLog(msg);

			Debug.Log("<color=white>[NET]OnMessage_Login</color>");

			if (msg.ErrorCode == Protocol.ErrorCode.None)
			{
				alreadyLoginedCount = 0;
				NetworkManager.Instance.Establish();
			}
			else
			{
				if (msg.ErrorCode == Protocol.ErrorCode.AlreadyLoggedIn)
				{
					alreadyLoginedCount++;
					if (alreadyLoginedCount == 1)
					{
						NetworkManager.Instance.ReAuth();
						return;
					}
				}
				if (NetworkManager.Instance._loginCallback == null)
				{
					if (msg.ErrorCode == Protocol.ErrorCode.InspectingServer)
					{
						NetUtil.ShowConnectingUI(false); //??

						var maint = msg.MaintenanceStatus;
						GuiManager.Instance.ShowPopup(UiId.MaintenanceMsgBoxUi,
							new MaintenanceMsgBoxUiParam(maint.BeginTime, maint.EndTime, maint.Msg)).SetResultCb(delegate (UiResult uiResult)
							{
								MainFrame.Instance.QuitApplication();
							});
					}
					else
					{
						NetworkManager.ShowErrorMsgBox(msg.ErrorCode, msg.ErrorDesc);
					}
				}
				NetworkManager.Instance.Disconnect();
			}

			
			if (msg.ErrorCode == Protocol.ErrorCode.None)
			{
				// 서버로부터 받은 시각을 ClockManager로 갱신
				ClockManager.Instance.InitServerUtcOffset(new TimeSpan(9, 0, 0));
				ClockManager.Instance.SetUtc(new DateTime(msg.UtcTime), true);
			}

			if (msg.EnterRoom == null && RoomMainUi.Instance != null)
				RoomMainUi.Instance.Close();

			if (msg.EnterRoom != null && RoomMainUi.Instance != null)
			{
				RoomMainUi.Instance.OnRelogin(msg.EnterRoom);
			}
			if (msg.ErrorCode == Protocol.ErrorCode.None)
			{
				Tracking.SetUserId(msg.PlayerStatus.Uid);
				if (msg.AccountModified == 1)
					Tracking.OnSignup((AccountTypes)msg.Type);

				PlayerManager.Instance.OnLogin(msg);
				LeagueManager.Instance.OnLogin(msg);
				FriendsManager.Instance.OnLogin(msg);
				MailManager.Instance.OnLogin(msg);
				PurchaseManager.Instance.OnLogin(msg);
				TickerManager.Instance.OnLogin(msg);
				EventplanManager.Instance.OnLogin(msg);

				var remoteConfig = msg.RemoteConfig;
				NetworkManager.Instance.SetHeartbeatSeconds(remoteConfig.HeartbitSecs);
				NetworkManager.Instance.SetKeepAliveSeconds(remoteConfig.KeepAliveSecs);
			}

			var cb = NetworkManager.Instance._loginCallback;
			if (cb != null)
			{
				NetworkManager.Instance._loginCallback = null;
				cb(msg);
			}

			if (NetworkManager.Instance.ReloginCallback != null && msg.ErrorCode == Protocol.ErrorCode.None)
			{
				NetworkManager.Instance.ReloginCallback();
			}
		}

		/// <summary> 암호화 콜백 </summary>
		public void OnMessage(Engine.Framework.INotifier notifier, Protocol.Actions.Encript msg)
		{
			if (FrontInfo.loggingAllowed) NetworkManager._RecvLog(msg);

			NetworkManager.Instance.SetEncript(msg.Key, msg.IV);
			NetworkManager.Instance.Ready();
		}

		/// <summary> Player Info </summary>
		public void OnMessage(Engine.Framework.INotifier notifier, Protocol.Sync.PlayerInfo msg)
		{
			if (FrontInfo.loggingAllowed) NetworkManager._RecvLog(msg);

			PlayerManager.Instance.OnSync_PlayerInfo(msg);
		}

		/// <summary> Weath Info </summary>
		public void OnMessage(Engine.Framework.INotifier notifier, Protocol.Sync.WealthInfo msg)
		{
			if (FrontInfo.loggingAllowed) NetworkManager._RecvLog(msg);

			PlayerManager.Instance.OnSync_WealthInfo(msg);
		}

		/// <summary> 룸 유저 입장 </summary>
		public void OnMessage(Engine.Framework.INotifier notifier, Protocol.Sync.RoomUserEnter msg)
		{
			if (FrontInfo.loggingAllowed) NetworkManager._RecvLog(msg);

			if (RoomMainUi.Instance != null)
				RoomMainUi.Instance.OnSync_RoomUserEnter(msg);
		}

		/// <summary> 룸 유저 퇴장 </summary>
		public void OnMessage(Engine.Framework.INotifier notifier, Protocol.Sync.RoomUserExit msg)
		{
			if (FrontInfo.loggingAllowed) NetworkManager._RecvLog(msg);

			if (RoomMainUi.Instance != null)
				RoomMainUi.Instance.OnSync_RoomUserExit(msg);
		}

		/// <summary> 내가 강퇴 당함 </summary>
		public void OnMessage(Engine.Framework.INotifier notifier, Protocol.Actions.ExitRoom msg)
		{
			if (FrontInfo.loggingAllowed) NetworkManager._RecvLog(msg);

			if (RoomMainUi.Instance != null)
				RoomMainUi.Instance.OnSync_MeExitRoom(msg);
		}
		

		/// <summary> Room Hand 액선</summary>
		public void OnMessage(Engine.Framework.INotifier notifier, Protocol.Sync.RoomHandAction msg)
		{
			if (FrontInfo.loggingAllowed) NetworkManager._RecvLog(msg);

			if (RoomMainUi.Instance != null)
				RoomMainUi.Instance.OnSync_HandAction(msg);
		}

		/// <summary> Room Predeal (경기 시작) </summary>
		public void OnMessage(Engine.Framework.INotifier notifier, Protocol.Sync.RoomPredeal msg)
		{
			if (FrontInfo.loggingAllowed) NetworkManager._RecvLog(msg);

			if (RoomMainUi.Instance != null)
				RoomMainUi.Instance.OnSync_RoomPredeal(msg);
		}

		/// <summary> Room Preflop (경기 시작) </summary>
		public void OnMessage(Engine.Framework.INotifier notifier, Protocol.Sync.RoomPreflop msg)
		{
			if (FrontInfo.loggingAllowed) NetworkManager._RecvLog(msg);

			if (RoomMainUi.Instance != null)
				RoomMainUi.Instance.OnSync_RoomPreflop(msg);
		}

		/// <summary> 경기 후 'SvRoomStates.WaitBuyIn' 또는 'SvRoomStates.None' 상태로 진입시 </summary>
		public void OnMessage(Engine.Framework.INotifier notifier, Protocol.Sync.RoomUpdateState msg)
		{
			if (FrontInfo.loggingAllowed) NetworkManager._RecvLog(msg);

			if (RoomMainUi.Instance != null)
				RoomMainUi.Instance.OnSync_RoomUpdateState(msg);
		}

		/// <summary> Room Speech (대화) </summary>
		public void OnMessage(Engine.Framework.INotifier notifier, Protocol.Sync.Speech msg)
		{
			if (FrontInfo.loggingAllowed) NetworkManager._RecvLog(msg);

			if (RoomMainUi.Instance != null)
				RoomMainUi.Instance.OnSync_Speech(msg);
		}

		/// <summary> 리그 정보 </summary>
		public void OnMessage(Engine.Framework.INotifier notifier, Protocol.Sync.LeagueInfo msg)
		{
			if (FrontInfo.loggingAllowed) NetworkManager._RecvLog(msg);

			LeagueManager.Instance.OnSync_LeagueInfo(msg);
		}

		/// <summary> 리그 정보 </summary>
		public void OnMessage(Engine.Framework.INotifier notifier, Protocol.Sync.LeaguePartialInfo msg)
		{
			if (FrontInfo.loggingAllowed) NetworkManager._RecvLog(msg);

			LeagueManager.Instance.OnSync_LeaguePartialInfo(msg);
		}

		/// <summary> 리그 정보 </summary>
		public void OnMessage(Engine.Framework.INotifier notifier, Protocol.Sync.LeagueSettleBegin msg)
		{
			if (FrontInfo.loggingAllowed) NetworkManager._RecvLog(msg);

			LeagueManager.Instance.OnSync_LeagueSettleBegin(msg);
		}

		/// <summary> 리그 정보 </summary>
		public void OnMessage(Engine.Framework.INotifier notifier, Protocol.Sync.LeagueSettleEnd msg)
		{
			if (FrontInfo.loggingAllowed) NetworkManager._RecvLog(msg);

			LeagueManager.Instance.OnSync_LeagueSettleEnd(msg);
		}

		/// <summary> 친구 정보 </summary>
		public void OnMessage(Engine.Framework.INotifier notifier, Protocol.Actions.GetFriendsStatus msg)
		{
			if (FrontInfo.loggingAllowed) NetworkManager._RecvLog(msg);

			FriendsManager.Instance.OnRespFriendStatus(msg);
		}

		/// <summary> 유저의 카드 공개 </summary>
		public void OnMessage(Engine.Framework.INotifier notifier, Protocol.Sync.ShowHoleCards msg)
		{
			if (FrontInfo.loggingAllowed) NetworkManager._RecvLog(msg);

			if (RoomMainUi.Instance != null)
				RoomMainUi.Instance.OnSync_ShowHoleCards(msg);
		}

		/// <summary> 티커 메시지 변동 </summary>
		public void OnMessage(Engine.Framework.INotifier notifier, Protocol.Sync.TickerInfo msg)
		{
			if (FrontInfo.loggingAllowed) NetworkManager._RecvLog(msg);

			TickerManager.Instance.OnSyncTickerInfo(msg);
		}

		/// <summary> 이벤트 변동 </summary>
		public void OnMessage(Engine.Framework.INotifier notifier, Protocol.Sync.EventsInfo msg)
		{
			if (FrontInfo.loggingAllowed) NetworkManager._RecvLog(msg);

			EventplanManager.Instance.OnSyncEventsInfo(msg);
		}

		/// <summary> Kickout </summary>
		public void OnMessage(Engine.Framework.INotifier notifier, Protocol.Sync.KickOut msg)
		{
			if (FrontInfo.loggingAllowed) NetworkManager._RecvLog(msg);

			NetworkManager.Instance.RecoverMode = NetRecoverMode.None;
			NetworkManager.Instance.Disconnect();

			MsgBoxUi.Show(I18N.Translate("LOGGED_ON_ANOTHER")).SetResultCb<UiResult>(uiResult =>
			{
				MainFrame.Instance.MoveToTitleScene();
			});
		}
	}
}
