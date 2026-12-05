using Basis.CDB;
using Framework.Utils;
using Game.Entity;
using Game.Util;
using System.Linq;
using UnityEngine;

namespace Game.View.GUI
{
	public class LobbyMainUi : UiCtrl
	{
		public UITexture _bigPortrait;
		public UILabel _playerName;
		public UILabel _playerLv;
		public UIProgressBar _playerExp;
		public UILabel _playerMoney;
		public UITexture _playerPortrait;
		public UIListView _stageListView;
		public UISmartButton _collectBt;
		public UISmartButton _collectInfoBt;
		public GameObject _adViewBtRoot;
		public UILabel _collectDescLb1;
		public UILabel _collectDescLb2;
		public UILabel _friendsNotiCnt;
		public UILabel _mailsNotiCnt;
		public GameObject[] _leagueTrophies;
		public GameObject _mainMenuGo;
		RankingBoardUi _rankingBoardUi;
		public EventIndicator _shopEventIndicator;
		public EventIndicator _collectEventIndicator;
		public EventIndicator _adRewardsIndicator;

		[Header("[편집시 꺼져있어도 플레이시 항상 켜는 목록]")]
		public GameObject[] _activateOnPlay;

		int _lockedStageId = 2;
		int _recommandedStageId = 1;

		protected override void OnInit()
		{
			_rankingBoardUi = GetComponent<RankingBoardUi>();
			_rankingBoardUi._allPrizesLeaderPortrait = _bigPortrait;
			_rankingBoardUi.InitObject(false);

			foreach (var go in _activateOnPlay)
				go.SetActiveEx(true);

			SetNeedRefresh(1);

			_mainMenuGo.SetActiveEx(false);

			SoundManager.Instance.PlayBgm(@"BGM_Lobby");

			_adViewBtRoot.SetActiveEx(AdMobManager.Instance.IsAdLoaded());
			// 리뉴얼 금색 보상 배지: 받을 칩이라는 의미로 "+" 표기(시안 확정분)
			_adRewardsIndicator._label.text = "+" + PlayerManager.Instance.AdRewards.ToMoneyStringKMBT();

			OnEventsModified();

			GameEvents.OnPlayerModified += OnPlayerModified;
			GameEvents.OnFriendsModified += OnFriendsModified;
			GameEvents.OnMailsModified += OnMailsModified;
			GameEvents.OnEventsModified += OnEventsModified;
			PortraitTextureCache.Instance.OnPortraitLoad += OnPortraitLoad;
			AdMobManager.Instance.OnAdLoadedCallback += OnAdLoaded;
			AdMobManager.Instance.OnAdRewardedCallback += OnAdRewarded;

		}
		protected override void OnClose()
		{
			GameEvents.OnPlayerModified -= OnPlayerModified;
			GameEvents.OnFriendsModified -= OnFriendsModified;
			GameEvents.OnMailsModified -= OnMailsModified;
			GameEvents.OnEventsModified -= OnEventsModified;
			PortraitTextureCache.Instance.OnPortraitLoad -= OnPortraitLoad;
			AdMobManager.Instance.OnAdLoadedCallback -= OnAdLoaded;
			AdMobManager.Instance.OnAdRewardedCallback -= OnAdRewarded;
			_rankingBoardUi.CloseObject();
		}

		protected override void OnEnableUI()
		{
		}
		protected override void OnDisableUI()
		{
			GameEvents.OnLeagueResult -= OnLeagueResult;
		}


		void OnAdLoaded()
		{
			_adViewBtRoot.SetActiveEx(true);
		}

		void OnAdRewarded()
		{
			NetClaimAdRewards net = new NetClaimAdRewards();
			net.Send(() =>
			{
				GuiManager.Instance.ShowPopup(UiId.FriendsCollectPopupUi, new FriendsCollectPopupUiParam() { BasicReward = net.msg.Rewards });
			});
		}

		void OnLeagueResult()
		{
			tryShowLeagueResult();
		}

		void tryShowLeagueResult()
		{
			if (GameEvents.LeagueResults.Count > 0)
			{
				var result = GameEvents.LeagueResults[0];
				GameEvents.LeagueResults.RemoveAt(0);

				SoundManager.Instance.PlayBgm(@"BGM_League");

				GuiManager.Instance.ShowPopup(UiId.LeagueResultPopupUi, new LeagueResultPopupUiParam() { LeagueResult = result }).SetResultCb<UiResult>(uiResult =>
				{
					SoundManager.Instance.PlayBgm(@"BGM_Lobby");
				});
			}
		}

		protected override void OnEnterForeground()
		{
			GameEvents.OnLeagueResult -= OnLeagueResult;
			GameEvents.OnLeagueResult += OnLeagueResult;
			Debug.Log("<color=white>LobbyMainUi OnEnterForeground</color>");
			tryShowLeagueResult();
		}

		protected override void OnExitForeground()
		{
			GameEvents.OnLeagueResult -= OnLeagueResult;
			Debug.Log("<color=white>LobbyMainUi OnExitForeground</color>");
		}
		void OnPlayerModified(PlayerModFlags modFlags)
		{
			SetNeedRefresh();
		}

		void OnFriendsModified()
		{
			refreshFriendsNotiCnt();
		}
		void OnMailsModified()
		{
			refreshMailsNotiCnt();
		}

		void onUpdateStageListEntry(GameObject target, int index)
		{
			var ui = target.GetComponent<StageEntryUi>();

			int stageId = MiscCDB.Instance.MaxStage - index;
			StageDef stageDef = StageCDB.Instance.GetDef(stageId);
			bool isLocked = _lockedStageId != -1 && stageDef.Id >= _lockedStageId;
			if (DeveloperConfig.Instance.CotentUnlock)
				isLocked = false;
			ui.Setup(stageDef, stageDef.Id == _recommandedStageId, isLocked);
		}

		void onClickStageListEntry(GameObject target, int index)
		{
			int stageId = MiscCDB.Instance.MaxStage - index;
			StageDef stageDef = StageCDB.Instance.GetDef(stageId);
			if(PlayerManager.Instance.PlayerStatus.Money < stageDef.MinBuyIn)
			{
				InstantMsgUi.Show(I18N.Translate(LC.NOT_ENOUGH_MONEY));
				return;
			}
			GuiManager.Instance.ShowPopup(UiId.BuyInPopupUi, new BuyInPopupUiParam() { SB=stageDef.SmallBlind, MinBuyIn=stageDef.MinBuyIn, MaxBuyIn=stageDef.MaxBuyIn }).SetResultCb<BuyInPopupUiResult>(uiResult =>
			{
				if (uiResult.btId == ButtonId.OK)
				{
					NetEnterRoom net = new NetEnterRoom(stageId, uiResult.BuyInAmount, false);
					net.Send(() =>
					{
						SoundManager.Instance.StopBgm();
						SoundManager.Instance.PlaySoundId("Stage_Entrance");

						GuiManager.Instance.LoadMainUi(UiId.RoomMainUi, new RoomMainUiParam(stageId, uiResult.BuyInAmount, net.msg.RoomConfig, net.msg.RoomStatus, net.msg.DevOptions), UiPush.Push).SetResultCb<UiResult>(uiResult2 =>
						{
							SoundManager.Instance.PlayBgm(@"BGM_Lobby");

							// 앱 평가 제안
							AskAppRating();
							
						});
					});
				}
			});

			
		}

		public void OnClickMyPortrait()
		{
			ViewHelper.ShowUserPopupUiDefered(PlayerManager.Instance.PlayerStatus.Uid, true);
		}

		
		protected override bool OnEscapeKey()
		{
			MainFrame.showQuitAppMsgBoxByEscapeKey = true;
			return true;
		}

		public void OnClickExit()
		{
			MainFrame.Instance.HandleEscapeKey(true);
		}

		public void OnClickOpenShop()
		{
			NetGetShopStatus net = new NetGetShopStatus();
			net.Send(() =>
			{
				GuiManager.Instance.ShowPopup(UiId.ShopPopupUi, new ShopPopupUiParam(net.msg.LgTierNo));
			});
		}
		public void OnClickCollect()
		{
			if (PlayerManager.Instance.PlayerStatus.FreeGiftTime > ServerClock.Time.Ticks)
			{
				OnClickOpenShop();
				return;
			}

			NetGetTimeRewards net = new NetGetTimeRewards();
			net.Send(() =>
			{
				GuiManager.Instance.ShowPopup(UiId.CollectPopupUi, new CollectPopupUiParam() { BasicReward = net.msg.BasicRewards, BonusReward = net.msg.BonusRewards });
			});
		}
		public void OnClickMyTest()
		{
			GuiManager.Instance.ShowPopup(UiId.HandPresetSelectPopupUi, null).SetResultCb<HandPresetSelectPopupUiResult>(uiResult =>
			{
				if (uiResult.HandPreset != null)
					GuiManager.Instance.LoadMainUi(UiId.DevRoomMainUi, new DevRoomMainUiParam(uiResult.HandPreset), UiPush.Push);
			});
		}

		public void OnClickTestRoom()
		{
			//int roomUid = 1;
			//if(UISmartButton.current._btId == "AiRoom1")
			//	roomUid = 1;
			//if (UISmartButton.current._btId == "AiRoom2")
			//	roomUid = 2;
			//GuiManager.Instance.ShowPopup(UiId.BuyInPopupUi, new BuyInPopupUiParam() { SB = 100, MinBuyIn = 200, MaxBuyIn = 10000 }).SetResultCb<BuyInPopupUiResult>(uiResult =>
			//{
			//	if (uiResult.btId == ButtonId.OK)
			//	{
			//		NetEnterRoom net = new NetEnterRoom(roomUid, uiResult.BuyInAmount);
			//		net.Send(() =>
			//		{
			//			GuiManager.Instance.LoadMainUi(UiId.RoomMainUi, new RoomMainUiParam(1, uiResult.BuyInAmount, net.msg.RoomConfig, net.msg.RoomStatus, net.msg.DevOptions), UiPush.Push);
			//		});
			//	}
			//});
		}

		public void OnClickFriends()
		{
			NetGetFriendsStatus net = new NetGetFriendsStatus();
			net.Send(() =>
			{
				GuiManager.Instance.ShowPopup(UiId.FriendsPopupUi, null);
			});
		}

		public void OnClickMails()
		{
			NetGetMailStatus net = new NetGetMailStatus();
			net.Send(() =>
			{
				GuiManager.Instance.ShowPopup(UiId.MailBoxPopupUi, null);
			});
		}

		public void OnClickMainMenu()
		{
			_mainMenuGo.SetActiveEx(true);
		}
		public void OnClickCloseMainMenu()
		{
			_mainMenuGo.SetActiveEx(false);
		}

		public void OnClickInvite()
		{
			_mainMenuGo.SetActiveEx(false);
			string title = I18N.Translate(LC.SHARE_LINK_TITLE);
			string userCode = PlayerUtil.IdToCode(PlayerManager.Instance.PlayerStatus.Uid);
			string shareLink = string.Format(MiscCDB.Instance.ShareLinkUrl_Google, userCode);

			GeneralShare.ShareText(title, shareLink);
		}

		public void OnClickRateUs()
		{
			_mainMenuGo.SetActiveEx(false);
			Application.OpenURL(MiscCDB.Instance.AppReviewUrl_Google);
		}

		public void OnClickSupport()
		{
			_mainMenuGo.SetActiveEx(false);
			FrUtil.OpenInqueryEmail(PlayerManager.Instance.PlayerStatus.Uid);
		}

		public void OnClickSettings()
		{
			_mainMenuGo.SetActiveEx(false);
			GuiManager.Instance.ShowPopup(UiId.SettingsPopupUi, null);
		}

		public void OnClickAds()
		{
			if (Application.isEditor)
			{
				OnAdRewarded();
			}
			else
			{
				AdMobManager.Instance.OnBtnViewAdClicked();
			}
		}

		protected override void OnLazyUpdate(LazyUpdateType lazyType)
		{
			if(lazyType == LazyUpdateType.Every1s)
			{
				refreshCollectButton();
			}
		}

		void refreshCollectButton()
		{
			bool canCollect = PlayerManager.Instance.PlayerStatus.FreeGiftTime <= ServerClock.Time.Ticks;
			_collectBt.SetActiveEx(canCollect);
			_collectInfoBt.SetActiveEx(!canCollect);

			//_collectBt._label.text = canCollect ? I18N.Translate(LC.COLLECT) : string.Empty;

			_collectDescLb1.SetActiveEx(!canCollect);
			_collectDescLb2.SetActiveEx(!canCollect);
			if (!canCollect)
			{
				long ticks = PlayerManager.Instance.PlayerStatus.FreeGiftTime - ServerClock.Time.Ticks;
				_collectDescLb1.text = I18N.Translate(LC.FREE_GIFT_IN);
				_collectDescLb2.text = DateUtil.FormatTimeLeft_HHMMSS(ticks);
			}
		}

		protected override void OnRefresh(int flags)
		{
			var playerStatus = PlayerManager.Instance.PlayerStatus;
			_playerName.text = playerStatus.Nickname;
			_playerLv.text = "Lv. " + playerStatus.Lv.ToString();
			_playerExp.value = (float)playerStatus.Exp / LevelCDB.Instance.GetDef(playerStatus.Lv).Exp;// playerStatus.Exp.ToString();
			_playerMoney.text = "$" + I18N.Number(playerStatus.Money);

			var profile = PlayerManager.Instance.PlayerProfile;
			var tex = PortraitTextureCache.Instance.LoadPortraitAsync(profile.PortraitNo == 0 ? profile.FbUserId : profile.PortraitNo, false);
			_playerPortrait.mainTexture = tex;

			for (int i = 0; i < _leagueTrophies.Length; i++)
				_leagueTrophies[i].SetActiveEx(i + 1 == LeagueManager.Instance.ZoneStatus.TierNo);

			refreshFriendsNotiCnt();
			refreshMailsNotiCnt();

			StageDef[] stageDefs = StageCDB.Instance.GetAllDefs();

			StageDef lockStage = stageDefs.Find(def => def.MinLv > PlayerManager.Instance.PlayerStatus.Lv && def.Id <= MiscCDB.Instance.MaxStage);

			_lockedStageId = (lockStage == null) ? -1 : lockStage.Id;
			_recommandedStageId = (lockStage == null) ? MiscCDB.Instance.MaxStage : Mathf.Max(1, lockStage.Id - 1);

			// 레벨이 높아도 돈이 없으면 낮은 스테이지로 유도.
			for (; _recommandedStageId > 1; --_recommandedStageId)
			{
				if (stageDefs[_recommandedStageId - 1].MinBuyIn <= playerStatus.Money)
					break;
			}

			bool initialInit = (flags == 1);

			if(initialInit)
				_stageListView.Init(MiscCDB.Instance.MaxStage, MiscCDB.Instance.MaxStage - _recommandedStageId, onUpdateStageListEntry, null, onClickStageListEntry);
			else
				_stageListView.Init(MiscCDB.Instance.MaxStage, onUpdateStageListEntry, null, onClickStageListEntry, true);


			refreshCollectButton();
		}

		void refreshFriendsNotiCnt()
		{
			var notiCnt = FriendsManager.Instance.NotiCnt;
			_friendsNotiCnt.SetActiveEx(notiCnt > 0);
			_friendsNotiCnt.text = System.Math.Min(99, notiCnt).ToString();
		}

		void refreshMailsNotiCnt()
		{
			var notiCnt = MailManager.Instance.NotiCnt;
			_mailsNotiCnt.SetActiveEx(notiCnt > 0);
			_mailsNotiCnt.text = System.Math.Min(99, notiCnt).ToString();
		}

		void OnPortraitLoad(long fbUserId, Texture2D tex, bool bigSize)
		{

		}

		void OnEventsModified()
		{
			var collectEvent = EventplanManager.Instance.FindCollectEvent();
			_collectEventIndicator.SetActiveEx(collectEvent != null);
			if (collectEvent != null)
				_collectEventIndicator.Label.text = string.Format(I18N.Translate("EVENT_{0}X"), collectEvent.Multiple);
			var shopEvent = EventplanManager.Instance.FindShopEvent();
			_shopEventIndicator.SetActiveEx(shopEvent != null);
			if (shopEvent != null)
				_shopEventIndicator.Label.text = string.Format(I18N.Translate("EVENT_{0}X"), shopEvent.Multiple);
		}

		// 앱 평가 제안
		void AskAppRating()
		{
			var playerMgr = PlayerManager.Instance;
			if (playerMgr.PlayerProfile.Review) //이미 함.
				return;

			if (playerMgr.PlayerStatus.Lv < MiscCDB.Instance.LvForAppRating)
				return;

			//좋은글: https://medium.com/circa/the-right-way-to-ask-users-to-review-your-app-9a32fd604fca

			//골든 포커를 재밌게 즐기고 계십니까? 네, 맘에 들어요 / 별로 입니다.
			string[] captions = new string[] { I18N.Translate(LC.REVIEW_ASKING_BTCAP_POSITIVE), I18N.Translate(LC.REVIEW_ASKING_BTCAP_NEGATIVE) };
			MsgBoxUi.Show(null, I18N.Translate(LC.APP_REVIEW_ASK_WHETHER_ENJOYING), MsgBoxType.YesNo, captions).SetResultCb<UiResult>((uiResult) =>
			{
				// 앱스토어에 평가를 부탁드려도 될까요? 네,좋아요/싫어요
				// 어떤점이 아쉬운지 의견을 부탁드려요. 네,좋아요 /싫어요
				string msg = (uiResult.btId == ButtonId.OK) ? I18N.Translate(LC.APP_REVIEW_ASK_RATING) : I18N.Translate(LC.APP_REVIEW_ASK_FEEDBACK);
				captions = new string[] { I18N.Translate(LC.REVIEW_ASKING_BTCAP_YES), I18N.Translate(LC.REVIEW_ASKING_BTCAP_NO) };
				MsgBoxUi.Show(null, msg, MsgBoxType.YesNo, captions).SetResultCb<UiResult>((uiResult2) =>
				{
					if (uiResult2.btId == ButtonId.OK)
					{
						NetChangeProfile net = new NetChangeProfile(-1, -1, null, true);
						net.Send(() =>
						{
							Application.OpenURL(MiscCDB.Instance.AppReviewUrl_Google);
						});
					}
					else
					{
						NetChangeProfile net = new NetChangeProfile(-1, -1, null, true);
						net.Send(() => { });
					}
				});
			});
		}
	}

}