using HoldemLogic;
using System.Collections;
using System.Collections.Generic;
using System.Text;
using UnityEngine;
using Holoville.HOTween;
using Protocol.Entities;
using Game.Entity;
using Basis.CDB;
using System.Linq;
using Framework.Utils;
using HoldemHand;
using UnityEngine.Analytics;

namespace Game.View.GUI
{
	public class RoomMainUi : UiCtrlT<RoomMainUiParam>
	{
		public CommunityCardsController _commCardsController;
		public Transform[] _positionTagLocations;
		//public UISprite[] _tableSprites;
		public GameObject[] _tablePrefabs;
		public UISmartButton[] _foldBts;
		public UISmartButton[] _checkBts;
		public UISmartButton[] _raiseBts;
		public UISmartButton[] _raise2xBts;
		public UISmartButton[] _raise4xBts;
		public UISmartButton[] _allInBts;
		public GameObject _resIndFold;
		public GameObject _resIndCheck;
		public GameObject _resIndRaise;

		public UISmartButton[] _AIModeBts;
		public UISmartButton _getChipsMenuBt;
		public RoomPlayerUi[] _playerUis;
		public RoomPlayerUi _myPlayerUi;

		public UILabel _totalPot;
		public UILabel _potDetail;
		public UISprite[] _totalPotChipIcons;
		public UILabel _resultRankType;
		public UILabel _myPlayerNotice;
		public Transform _cardDealingPos;
		public ParticleSystem _winnerParticles;
		public UISprite[] _payChips;
		public UISprite[] _collectChips;
		public SpeechBubbleUi[] _speechBubbleUis;
		public GameObject _mainMenuPopupUi;
		public ChatMenuPopupUi _chatMenuPopupUi;
		public UILabel _developerTopLabel;
		public GameObject[] _developerObjects;
		public UILabel _playerLv;
		public UIProgressBar _playerExp;
		public Transform _timerParticlesTransform;
		public UIProgressBar _myHandPotential;
		public UILabel _myHandRank;
		public GameObject _actionButtonsRoot;
		public GameObject _reserveButtonsRoot;
		public GameObject[] _leagueTrophies;
		public UIWidget[] _myPlayerLvFacilityWidgets;
		public AIControlEntryUi[] _aiControls;
		public TweenScale _lastActionLabelShowTween;
		public TweenScale _lastActionLabelHideTween;
		public UITweenObject _showHandsBt;
		public UISmartButton _beginPracticeBt;
		public UISmartButton _endPracticeBt;

		public static RoomMainUi Instance { get; private set; }

		RoomPlayerUi[] _alignedPlayerUis = new RoomPlayerUi[5];
		SpeechBubbleUi[] _alignedSpeechBubbleUis = new SpeechBubbleUi[5];
		

		RankingBoardUi _rankingBoardUi;

		Round _round = Round.Predeal;
		RoomConfig _roomConfig;
		RoomStatus _roomStatus = new RoomStatus();
		RoomDevOptions _devOptions;
		string _prevHistoryInfo { get; set; }// 디버깅용
		string _historyInfo; // 디버깅용

		// PS - WA - WA - WA - NC - WA - WA - NC - WS - WS
		enum ClientRoomState { None, PredealShow, HandAction, NewCardShow, WinnerShow, WaitBuyIn }

		public enum ActionMenuState { None, ActionActive, ReserveActive };

		float _stateTime;
		bool _isRoomExiting;
		bool _isPracticeMode = false;

		//bool _canBuyIn = true;
		ClientRoomState _clientRoomState = ClientRoomState.None;

		ActionMenuState _actionMenuState = ActionMenuState.None;


		[System.Flags]
		enum ModBits : uint
		{
			Round = 1 << 0,
			All = ~0u,
		}

		List<Tweener> _tweeners = new List<Tweener>();
		List<Vector3> _payChipsOrigPos = new List<Vector3>();
		Coroutine _currStateCoroutine = null;
		Vector3[] _frontCardPosFrom = new Vector3[2];
		Vector3[] _frontCardPosTo = new Vector3[2];
		RoomPlayerUi[] _allPlayerUis = new RoomPlayerUi[6];

		int _myPlayerUid;
		bool _amIPlaying; // 이번 경기에 내가 참여하고 있는가 (폴드여부 상관없음)
		int _mySeatIdx = -1;
		int _firstEmptySeat = -1; // 배치 기준: 내가 앉았으면 -1, 서 있으면 첫 빈자리, 서 있는데 빈자리가 없으면 NoEmptySeatWhileStanding
		const int NoEmptySeatWhileStanding = -2;
		bool _hasSentShowHands = false;

		BetButtonContext _bbc;

		class MatchContext
		{
			public int MyCardId0 = -1;
			public int MyCardId1 = -1;

			public HandActionTypes ReservedActionType = HandActionTypes.None;
			public long ReservedMoney;
			public int ReservedBetLv = 0;
			public int ReservedBetBtIdx = -1;
			public BetButtonType ReservedBetBtType = BetButtonType.None;
			public bool HasReserved() { return ReservedActionType != HandActionTypes.None; }

			public MatchContext()
			{
				// 라이브 빌드에서는 핸드마다 찍히는 로그를 끈다.
				if (!FrApplication.IsLiveMode)
					Debug.Log("<color=white>MatchContext Constructed: " + MyCardId0 + ", " + MyCardId1 + "</color>");
			}
		}
		MatchContext _match = new MatchContext();

		long _baseChips;

		System.DateTime _lastRoomMsgSendTime;

		class ChipStats
		{
		}

		void onReloginRequest(Protocol.Actions.Login login)
		{
			

			if (_isRoomExiting)
				return;
			// 마지막 통신후 너무 시간이 흘렸다.
			if (System.DateTime.Now - _lastRoomMsgSendTime > System.TimeSpan.FromSeconds(60))
				return;

			var enterRoom = new Protocol.Actions.EnterRoom();
			enterRoom.AutoTopOff = DeviceConfig.Instance.AutoTopOff;
			enterRoom.AutoReBuy = DeviceConfig.Instance.AutoReBuy;
			enterRoom.BuyIn = _uiParam.MyBuyIn;
			enterRoom.StageId = _uiParam.StageId;
			enterRoom.RoomUid = _uiParam.RoomStatus.RoomUid;
			login.EnterRoom = enterRoom;

		}
		void onBeforeSendMessage(INetMessage netMsg)
		{
			if (_isRoomExiting)
				return;
			if (netMsg.ProtoMsg is Protocol.Actions.Login)
				return;
			_lastRoomMsgSendTime = System.DateTime.Now;
		}

		public void OnRelogin(Protocol.Actions.EnterRoom enterRoom)
		{
			_uiParam.RoomConfig = enterRoom.RoomConfig;
			if (!enterRoom.IsPracticeMode)
				endPracticeMode();

			completeStateTweeners();
			if (_currStateCoroutine != null)
			{
				FrDebug.Log("Remove running courtine.", LogColorTag.Red);
				StopCoroutine(_currStateCoroutine);
				_currStateCoroutine = null;
			}

			cleanRoom();

			initByRoomStatus(enterRoom.RoomStatus, enterRoom.RoomConfig, enterRoom.DevOptions);
		}

		protected override void OnInit()
		{
			RoomMainUi.Instance = this;

			NetworkManager.Instance.ReloginRequestCallback += onReloginRequest;
			NetworkManager.Instance.BeforeSendMessageCallback += onBeforeSendMessage;
			NetworkManager.Instance.KeepAliveEnabled = true;

			_lastRoomMsgSendTime = System.DateTime.Now;

			// RoomStatus이전의 초기화
			///////////////////////////////

			for(int i=0; i<_tablePrefabs.Length; i++)
				_tablePrefabs[i].SetActiveEx(i+1 == _uiParam.StageId);
			
			//string tableSpriteName = "Table" + _uiParam.StageId;
			//foreach (UISprite sp in _tableSprites)
			//	sp.spriteName = tableSpriteName;

			for (int i = 0; i < 5; i++)
			{
				_aiControls[i].SeatIdx = i;
				_aiControls[i].OnClickAI = OnClickAIButton;
			}
			_baseChips = HandUtil.CalcBaseChips(_uiParam.RoomConfig.SBlind);

			for (int i = 0; i < _leagueTrophies.Length; i++)
				_leagueTrophies[i].SetActiveEx(i + 1 == LeagueManager.Instance.ZoneStatus.TierNo);


			for (int i = 0; i < 5; i++)
				_allPlayerUis[i] = _playerUis[i];
			_allPlayerUis[5] = _myPlayerUi;

			for (int i = 0; i < 5; i++)
				_playerUis[i].Index = i;

			_myPlayerUi.Index = 0;
			_myPlayerUi.IsMySeat = true;

			_myPlayerUi.OuterMyPlayerLvWidgets = _myPlayerLvFacilityWidgets;

			RoomEvent.HaveSit += HaveSit;
			RoomEvent.IsMatchPlaying += IsMatchPlaying;
			RoomEvent.GetRoomConfig += GetRoomConfig;

			foreach (var ui in _allPlayerUis)
			{
				ui.RefreshStateDebugText();
				ui.BaseChips = _baseChips;
				ui.onGetPrevNextPlayerId = onGetPrevNextPlayerId;
				ui.OnClickAvartar = onClickAvartar;
				ui.SetLastActionLabelTweens(_lastActionLabelShowTween, _lastActionLabelHideTween);
				ui.HideShowHandsUi(true);
				RoomEvent.OnRoomEventISit += ui.OnRoomEventISit;
				RoomEvent.OnRoomEventIStand += ui.OnRoomEventIStand;
				RoomEvent.OnRoomEventWaitBuyIn += ui.OnRoomEventWaitBuyIn;
			}

			_showHandsBt.Hide(false);

			// 모든 칩의 sprite를 ViewSettings에서.
			try
			{
				string[] chipSpNames = ViewSettings.Instance.Common.ChipSpritesForStages[_uiParam.StageId - 1].Split(new char[] { ',' });
				foreach(var ui in _allPlayerUis)
					ui._chipIcon.spriteName = chipSpNames[0];
				foreach (var chip in _collectChips)
					chip.spriteName = chipSpNames[0];
				for (int i = 0; i < _payChips.Length; i++)
					_payChips[i].spriteName = chipSpNames[1 + i % 2];
				_totalPotChipIcons[0].spriteName = chipSpNames[1];
				_totalPotChipIcons[1].spriteName = chipSpNames[2];
			}
			catch (System.Exception)
			{
			}

			_resultRankType.SetActiveEx(false);

			_myPlayerUid = PlayerManager.Instance.PlayerStatus.Uid;

			foreach (UIWidget chip in _payChips)
			{
				chip.gameObject.SetActive(false);
				_payChipsOrigPos.Add(chip.transform.position);
			}
			foreach (var chip in _collectChips)
				chip.gameObject.SetActive(false);

			foreach (var ui in _speechBubbleUis)
				ui.SetActiveEx(false);

			_timerParticlesTransform.SetActiveEx(false);
			_myHandPotential.SetActiveEx(false);
			_myHandPotential.value = 0;
			_myHandPotential.foregroundWidget.color = Color.red;

			_myHandRank.SetActiveEx(false);

			_mainMenuPopupUi.SetActiveEx(false);
			_chatMenuPopupUi.SetActiveEx(false);
			_chatMenuPopupUi.Setup();

			_actionButtonsRoot.SetActiveEx(false);
			_reserveButtonsRoot.SetActiveEx(false);

			_rankingBoardUi = GetComponent<RankingBoardUi>();
			_rankingBoardUi.InitObject(true);


			for (int i = 0; i < 2; i++)
			{
				_frontCardPosTo[i] = _myPlayerUi._cardUis[i].transform.localPosition;
				_frontCardPosFrom[i] = _frontCardPosTo[i] - new Vector3(0, 50, 0);
			}

			for (int i = 0; i < 2; i++)
			{
				_foldBts[i].SetClickHandler(OnClickActionBt); _foldBts[i].SetText(I18N.Translate("FOLD"));
				_checkBts[i].SetClickHandler(OnClickActionBt); _checkBts[i].SetText(I18N.Translate("CHECK"));
				_raiseBts[i].SetClickHandler(OnClickActionBt); _raiseBts[i].SetText(I18N.Translate("RAISE"));
				_raise2xBts[i].SetClickHandler(OnClickActionBt); _raise2xBts[i].SetText(string.Format(I18N.Translate("X{0}_RAISE"), 2));
				_raise4xBts[i].SetClickHandler(OnClickActionBt); _raise4xBts[i].SetText(string.Format(I18N.Translate("X{0}_RAISE"), 4));
				_allInBts[i].SetClickHandler(OnClickActionBt); _allInBts[i].SetText(I18N.Translate("ALL_IN"));
			}

			initByRoomStatus(_uiParam.RoomStatus, _uiParam.RoomConfig, _uiParam.RoomDevOptions);
			
			

			OnDevOptionChanged();

			GameEvents.OnPlayerModified += OnPlayerModified;
			GameEvents.OnLevelModified += OnLevelModified;
			GameEvents.OnDevOptionChanged += OnDevOptionChanged;
			PortraitTextureCache.Instance.OnPortraitLoad += onPortraitLoad;
		}

		protected override void OnClose()
		{
			NetworkManager.Instance.ReloginRequestCallback -= onReloginRequest;
			NetworkManager.Instance.BeforeSendMessageCallback -= onBeforeSendMessage;
			NetworkManager.Instance.KeepAliveEnabled = false;

			GameEvents.OnPlayerModified -= OnPlayerModified;
			GameEvents.OnLevelModified -= OnLevelModified;
			GameEvents.OnDevOptionChanged -= OnDevOptionChanged;
			PortraitTextureCache.Instance.OnPortraitLoad -= onPortraitLoad;

			RoomEvent.HaveSit -= HaveSit;
			RoomEvent.IsMatchPlaying -= IsMatchPlaying;
			RoomEvent.GetRoomConfig -= GetRoomConfig;

			foreach (var ui in _allPlayerUis)
			{
				RoomEvent.OnRoomEventISit -= ui.OnRoomEventISit;
				RoomEvent.OnRoomEventIStand -= ui.OnRoomEventIStand;
				RoomEvent.OnRoomEventWaitBuyIn -= ui.OnRoomEventWaitBuyIn;
			}

			FrUtil.SafeKill(_tweeners);
			FrUtil.SafeKill(_winnerTWeeners);
			HOTween.Kill();

			foreach (var seat in _roomStatus.Seats)
			{
				if (seat.PlayerUid != _myPlayerUid)
					PortraitTextureCache.Instance.UnRegPortrait(seat.PortraitEx);
			}
			GuiManager.Instance.FindUi(UiId.HandRankPopupUi)?.Close();
			GuiManager.Instance.FindUi(UiId.UserInfoRoomPopupUi)?.Close();

			_rankingBoardUi.CloseObject();

			RoomMainUi.Instance = null;
		}

		void initByRoomStatus(RoomStatus roomStatus, RoomConfig roomConfig, RoomDevOptions roomDevOptions)
		{
			_roomConfig = roomConfig;
			_devOptions = roomDevOptions;

			// 재접속(OnRelogin) 시 이전 핸드의 턴 상태가 남아 있으면 타이머 바·자동 체크/폴드가 동작하지 않으므로 초기화한다.
			// (아래 switch에서 WaitHandAction이면 HeroSeat로 다시 채운다)
			_handActionSent = false;
			_handActionSeatNo = -1;

			SetRoomStatus(roomStatus);
			
			_amIPlaying = _roomStatus.GetIfIAmPlaying();
			_roomStatus.GetMyCards(out _match.MyCardId0, out _match.MyCardId1);

			refreshDeveloperTopLabel();

			initSeatAndPositions();

			clearActionTimers();

			//--for (int i = 0; i < 4; i++)
			//--	_AIModeBts[i].SetText("AI" + (i + 1) + ": " + AIGameRoom.Instance.AccessAI(i).AIMode.ToString());
			setActionButtonState(ActionMenuState.None);

			_winnerParticles.gameObject.SetActive(false);

			updateUiWithRoomStatus(true, true);

			updatePracticeModeUi();

			//setMyPlayerNotice(I18N.Translate(LC.PLEASE_WAIT_FOR_THE_NEXT_HAND));
			updateMyPlayerNoticeText();

			
			//StartCoroutine(onEnterPredealShow());

			_stateTime = _roomStatus.StateTime;

			switch ((SvRoomStates)_roomStatus.RoomState)
			{
				case SvRoomStates.WaitBuyIn:
					_clientRoomState = ClientRoomState.WaitBuyIn;
					onEnterWaitBuyIn(true);
					break;

				case SvRoomStates.None:
					_clientRoomState = ClientRoomState.None;
					break;

				case SvRoomStates.PredealShow:// 카드를 나눠주고 있음
					_clientRoomState = ClientRoomState.PredealShow;
					startCardDistributeAnim(true);
					break;
				case SvRoomStates.WaitHandAction:
					// 라운드의 첫 액션이면 커뮤니티 카드 공개 타임이 포함되어 있다.
					if (_roomStatus.NoActionYet())
					{
						float cardShowDurTime = (_roomStatus.Round == (int)Round.Flop) ? GameConst.FlopCardShowDurTime : GameConst.OneCardShowDurTime;
						if (_stateTime > cardShowDurTime)
						{
							_clientRoomState = ClientRoomState.HandAction;
							_handActionSeatNo = _roomStatus.HeroSeat;
							_stateTime -= cardShowDurTime;
						}
						else
						{
							_clientRoomState = ClientRoomState.NewCardShow;
						}
					}
					else
					{
						_clientRoomState = ClientRoomState.HandAction;
						_handActionSeatNo = _roomStatus.HeroSeat;
					}

					break;

				// 재접속 시 이전 ClientRoomState가 그대로 남지 않도록 나머지 상태도 맞춰 준다.
				// (예: 이전 상태가 HandAction으로 남으면 승자 연출 중에 자동 체크/폴드가 나갈 수 있음)
				case SvRoomStates.StartBuffer:
					_clientRoomState = ClientRoomState.None;
					break;
				case SvRoomStates.WinnerShow:
					// 연출은 다시 재생하지 않고, 다음 상태 전환 시 onExitWinnerShow()에서 방을 정리하게 한다.
					_clientRoomState = ClientRoomState.WinnerShow;
					break;
			}

			// 재접속으로 내 턴 도중에 들어온 경우: onEnterHandAction()을 거치지 않으므로 턴 표시·버튼·사운드를 복구한다.
			if (_clientRoomState == ClientRoomState.HandAction
				&& _handActionSeatNo >= 0 && _handActionSeatNo < _roomStatus.Seats.Count)
			{
				_alignedPlayerUis[_handActionSeatNo].StartPortraitTurningAnim();

				HandAction dummyReserved;
				updateActionButtons(out dummyReserved);

				bool myTurn = (_roomStatus.Seats[_handActionSeatNo].PlayerUid == _myPlayerUid);
				if (myTurn && _stateTime < GameConst.ActionTimeoutForCl)
					SoundManager.Instance.PlaySoundClip(CachedSounds.Play_Me.Clip);
			}

			// 룸에서 재연결시엔 내가 플레이 중일 수도 있다.
			if (_amIPlaying &&
				((SvRoomStates)_roomStatus.RoomState == SvRoomStates.WaitHandAction
				|| (SvRoomStates)_roomStatus.RoomState == SvRoomStates.WinnerShow))
			{
				refreshMyHandType();
				var seatIdx = _roomStatus.GetMySeatIdx();
				_alignedPlayerUis[seatIdx].SetCards(_match.MyCardId0, _match.MyCardId1);
				for (int i = 0; i < 2; i++)
				{
					_alignedPlayerUis[seatIdx]._cardUis[i].transform.localPosition = _frontCardPosTo[i];
					_alignedPlayerUis[seatIdx]._cardUis[i].SetActiveEx(true);
				}
				if (!FrApplication.IsLiveMode)
					Debug.Log("<color=orange>My Card Show</color>");

			}
			Refresh();
		}

		void OnDevOptionChanged()
		{
			foreach (var obj in _developerObjects)
				obj.SetActiveEx(FrontInfo.DevOptionEnabled);
		}

		void OnPlayerModified(PlayerModFlags modFlags)
		{
			SetNeedRefresh();
		}

		void OnLevelModified()
		{
			Tracking.OnLevelUp();
			GuiManager.Instance.LoadStaticUi(UiId.LevelUpAnimUi);
		}

		void onPortraitLoad(long fbUserId, Texture2D tex, bool bigSize)
		{
			// 빈자리(PlayerUid==0)는 PortraitEx가 남아 있어도 빈자리 이미지를 유지한다(초상화 해제 알림으로 기본 초상화가 덮이지 않도록).
			int idx = _roomStatus.Seats.FindIndex(seat => seat.PortraitEx == fbUserId && seat.PlayerUid != 0);
			if (idx != -1)
				_alignedPlayerUis[idx].SetAsyncLoadedPortrait(tex);
		}

		protected override void OnUpdate()
		{
			_stateTime += Time.deltaTime;

			if (_clientRoomState == ClientRoomState.None)
				onUpdateNone();
			else if (_clientRoomState == ClientRoomState.WaitBuyIn)
				onUpdateWaitBuyIn();
			else if (_clientRoomState == ClientRoomState.PredealShow)
				onUpdatePredealShow();
			else if (_clientRoomState == ClientRoomState.NewCardShow)
				onUpdateNewCardShow();
			else if (_clientRoomState == ClientRoomState.HandAction)
				onUpdateHandAction();
			else if (_clientRoomState == ClientRoomState.WinnerShow)
				onUpdateWinnerShow();

			//updateActionTimer(new UpdateOption());
		}


		public void OnClickExitRoom()
		{

		}

		public void OnClickFinishQuick()
		{
		}

		public void OnClickShowHands()
		{
			if (_hasSentShowHands)
				return;
			_hasSentShowHands = true;
			if (_amIPlaying && _roomStatus.Seats[_mySeatIdx].HasFold && _roomStatus.Round >= (int)Round.Flop)
			{
				_myPlayerUi.ShowShowHandsUi(_match.MyCardId0, _match.MyCardId1, _roomStatus.CommCards.ToArray(), (Round)_roomStatus.Round, false);
				_showHandsBt.Hide(false);
				NetShowHoleCards net = new NetShowHoleCards();
				net.Send(() => {});
			}
		}

		public void openHandRankChart()
		{
			if (GuiManager.Instance.FindUi(UiId.HandRankPopupUi) != null)
				return;

			HandRankType handRank = HandRankType.None;
			if (_match.MyCardId0 != -1)
				handRank = HandUtil.CalcHandRankType(_match.MyCardId0, _match.MyCardId1, _roomStatus.CommCards.ToArray(), _roomStatus.Round);
			GuiManager.Instance.ShowPopup(UiId.HandRankPopupUi, new HandRankPopupUiParam() { rankType = handRank });
		}

		//int _testVal = 0;
		public void OnClickTest1()
		{
			//FrUtil.SafeKill(_tweeners);

			//startPayChipsAnim(_testVal);
			//_testVal++;
			//_testVal = _testVal % 4;

			startCardDistributeAnim();
			//_commCardsController.OpenCardTest();
		}

		public void OnClickAIMode()
		{
			//int seatNo = 0;
			//switch (UISmartButton.current._btId)
			//{
			//	case "AI1": seatNo = 0; break;
			//	case "AI2": seatNo = 1; break;
			//	case "AI3": seatNo = 2; break;
			//	case "AI4": seatNo = 3; break;
			//	default:
			//		break;
			//}
			//var ai = AIGameRoom.Instance.AccessAI(seatNo);
			//int newAi = ((int)ai.AIMode + 1) % 5;
			//ai.AIMode = (AIModes)newAi;

			//PlayerPrefs.SetInt("AIMode." + seatNo, newAi);

			//_AIModeBts[seatNo].SetText("AI" + (seatNo + 1) + ": " + ai.AIMode.ToString());
		}

		void exitCurrState()
		{
			if (_clientRoomState == ClientRoomState.None)
				onExitNone();
			if (_clientRoomState == ClientRoomState.PredealShow)
				onExitPredealShow();
			else if (_clientRoomState == ClientRoomState.NewCardShow)
				onExitNewCardShow();
			else if (_clientRoomState == ClientRoomState.HandAction)
				onExitHandAction();
			else if (_clientRoomState == ClientRoomState.WinnerShow)
				onExitWinnerShow();
			else if (_clientRoomState == ClientRoomState.WaitBuyIn)
				onExitWaitBuyIn();
		}

		struct StateParam
		{
			public Round shouldShowBoardCardFrom; // Round스킵이 발생했을 때 Flop,Turn,River값으로 채워진다.
		}
		StateParam _stateParam;

		void changeState(ClientRoomState newState, float newStateTime, bool force = false)
		{
			FrDebug.Log("<color=#008800>ClientRoom change state [" + _clientRoomState + "] to [" + newState + "] hero:" + _roomStatus.HeroSeat + "</color>");
			if (_clientRoomState == ClientRoomState.PredealShow && newState == ClientRoomState.None && !force)
			{
				FrDebug.Log("Invalid state transition.", LogColorTag.Red);
				return;
			}

			//--ClientRoomState oldState = _clientRoomState;
			_clientRoomState = newState;
			_stateTime = newStateTime;

			completeStateTweeners();

			if(newState == ClientRoomState.WaitBuyIn)
				StartCoroutineEx(onEnterWaitBuyIn(false));
			if (newState == ClientRoomState.None)
				StartCoroutineEx(onEnterNone());
			else if (newState == ClientRoomState.PredealShow)
				StartCoroutineEx(onEnterPredealShow());
			else if (newState == ClientRoomState.NewCardShow)
				StartCoroutineEx(onEnterNewCardShow());
			else if (newState == ClientRoomState.HandAction)
				StartCoroutineEx(onEnterHandAction());
			else if (newState == ClientRoomState.WinnerShow)
				StartCoroutineEx(onEnterWinnerShow(_stateParam));

			_stateParam = default(StateParam);
		}

		void StartCoroutineEx(IEnumerator routine)
		{
			if (_currStateCoroutine != null)
			{
				FrDebug.Log("Remove running courtine.", LogColorTag.Red);
				StopCoroutine(_currStateCoroutine);
				_currStateCoroutine = null;

				if (_nextRoomStatus != null)
					SetRoomStatus(_nextRoomStatus);
				_nextRoomStatus = null;

			}
			
			_currStateCoroutine = StartCoroutine(routine);
		}

		
		IEnumerator onEnterPredealShow()
		{
			updateUiWithRoomStatus(true);

			startCardDistributeAnim();

			//if (_amIPlaying)
			//	_canBuyIn = true;

			
			_currStateCoroutine = null;
			yield break;
		}

		
		void onUpdatePredealShow()
		{
			//var predealDurTime = new System.TimeSpan(GameConst.PredealShowUnitTime.Ticks * _roomStatus.Seats.CountIf(seat => seat.PlayerUID != 0) * 2 + GameConst.PredealShowBufferTime.Ticks);

			//if (_stateTime > predealDurTime)
			//{
			//	exitCurrState();
			//	_roomStatus.State = SvRoomStates.WaitHandAction;
			//	changeState(ClientRoomState.HandAction);
			//	_stateTime += predealDurTime;
			//}
		}

		IEnumerator onEnterWaitBuyIn(bool instant)
		{
			// BB 이하의 유저들은 BuyIn표시 시작.
			RoomEvent.OnRoomEventWaitBuyIn(_roomStatus);
			for (int i = 0; i < 5; i++)
			{
				var seat = _roomStatus.Seats[i];
				if (seat.PlayerUid <= 0)
					continue;
				if (seat.Money < RoomEvent.GetRoomConfig().SBlind * 2)
				{
					// 바이인 표시 띄우기

					// 나라면, 바이인 창 띄우기
					//if (seat.PlayerUid == _myPlayerUid)
					//	tryBuyInOrShop(false);
				}
			}


			_currStateCoroutine = null;
			yield break;
		}

		void onUpdateWaitBuyIn()
		{
			updatePlayerUiBuyInTimer();
		}

		void onExitWaitBuyIn()
		{

		}

		IEnumerator onEnterNone()
		{
			if (_mySeatIdx == -1)
				initSeatAndPositions();
			//updateUiWithRoomStatus(true);

			updatePracticeModeUi();

			_currStateCoroutine = null;
			yield break;
		}
		void onUpdateNone()
		{
			
		}

		void onExitNone()
		{
		}

		void onExitPredealShow()
		{
		}

		IEnumerator onEnterNewCardShow()
		{
			updateUiWithRoomStatus(false);
			if (_amIPlaying)
				updateUi_MyHandPotential();

			if (_roomStatus.Round == (int)Round.Flop)
			{
				_commCardsController.OpenCard(0, _roomStatus.CommCards[0], 0);
				_commCardsController.OpenCard(1, _roomStatus.CommCards[1], 0.1f);
				_commCardsController.OpenCard(2, _roomStatus.CommCards[2], 0.2f, onRoundBoardCardsOpened);
			}
			else if (_roomStatus.Round == (int)Round.Turn)
				_commCardsController.OpenCard(3, _roomStatus.CommCards[3], 0, onRoundBoardCardsOpened);
			else if (_roomStatus.Round == (int)Round.River)
				_commCardsController.OpenCard(4, _roomStatus.CommCards[4], 0, onRoundBoardCardsOpened);

			_currStateCoroutine = null;
			yield break;
		}

		void onRoundBoardCardsOpened()
		{
			refreshMyHandType();

			int[] boardCards = _roomStatus.CommCards.ToArray();
			foreach (var ui in _allPlayerUis)
			{
				if (ui.IsDoing_ShowHands())
				{
					ui.RefreshShowHandsRank(boardCards, (Round)_roomStatus.Round);
				}
			}

			//	HandRankType handRank = HandUtil.CalcHandRankType(_match.MyCardId0, _match.MyCardId1, _roomStatus.CommCards.ToArray(), _roomStatus.Round);
			//_myHandRank.text = RoomUtil.GetHandRankLocalText(handRank);

			//HandRankPopupUi ui = GuiManager.Instance.FindUi(UiId.HandRankPopupUi) as HandRankPopupUi;
			//if (ui) ui.SetHandRank(handRank);
		}

		void onUpdateNewCardShow()
		{
			float cardShowTime = (_roomStatus.Round == (int)Round.Flop ? GameConst.FlopCardShowDurTime : GameConst.OneCardShowDurTime);
			if (_stateTime > cardShowTime)
			{
				{
					exitCurrState();
					if (_roomStatus.RoomState == (int)SvRoomStates.WinnerShow)
						changeState(ClientRoomState.WinnerShow, _stateTime - cardShowTime);
					else
						changeState(ClientRoomState.HandAction, _stateTime - cardShowTime);
				}
			}
		}
		void onExitNewCardShow()
		{
		}

		int _handActionSeatNo = -1;
		bool _handActionSent = false;

		IEnumerator onEnterHandAction()
		{
			_handActionSeatNo = _roomStatus.HeroSeat;
			_handActionSent = false;

			_alignedPlayerUis[_handActionSeatNo].StartPortraitTurningAnim();

			bool myTurn = (_roomStatus.Seats[_handActionSeatNo].PlayerUid == _myPlayerUid);

			HandAction commitReserved;

			updateActionButtons(out commitReserved);

			if (myTurn)
			{
				// 예약 액션이 있는가
				if (commitReserved != null)
				{
					sendMyHandAction(commitReserved.ActionType, commitReserved.Amount);
					setActionButtonState(ActionMenuState.None);
				}
				else
				{
					SoundManager.Instance.PlaySoundClip(CachedSounds.Play_Me.Clip);

					if (DeviceConfig.Instance.Vibration)
						Handheld.Vibrate();
				}
			}
			
			if(myTurn)
			{
				yield return new WaitForSeconds(GameConst.ActionTimeoutForCl - 4);
				SoundManager.Instance.PlaySoundClip(CachedSounds.Play_Timer.Clip);
			}

			tryActivateShowHandsBt();

			_currStateCoroutine = null;
			yield break;
		}
		void onUpdateHandAction()
		{
			// Update the action timer
			updateActionTimers();

			bool isMyTurn = _amIPlaying && _mySeatIdx == _roomStatus.HeroSeat;
			
			// 자동 fold / check 처리
			if (isMyTurn && _stateTime >= GameConst.ActionTimeoutForCl && !_handActionSent && !_isRoomExiting)
			{
				if (!DeveloperConfig.Instance.Test.NoAutoHandCommit)
				{
					SoundManager.Instance.StopSound(CachedSounds.Play_Timer.Clip);
					SoundManager.Instance.PlaySoundClip(CachedSounds.Play_TimeOver.Clip);

					var betSliderUi = GuiManager.Instance.FindUi(UiId.BettingSliderUi) as BettingSliderUi;
					if (betSliderUi != null)
					{
						betSliderUi.CloseWithMoney();
						return;
					}
					else
					{
						HandActionTypes actionType = (_roomStatus.GetMyCallAmount() == 0) ? HandActionTypes.Check : HandActionTypes.Fold;
						sendMyHandAction(actionType, 0, true);
					}
				}
			}
		}
		void onExitHandAction()
		{
			if (_handActionSeatNo < 0 || _roomStatus.Seats.Count <= _handActionSeatNo)
			{
				// 개발 단계에서는 예외로 알리고, 라이브에서는 경고만 남긴 뒤 타이머 표시만 정리하고 빠진다.
				reportVerifyFailure("onExitHandAction invalid index:" + _handActionSeatNo);
				clearActionTimers();
				_handActionSeatNo = -1;
				return;
			}
			var seat = _roomStatus.Seats[_handActionSeatNo];
			_alignedPlayerUis[_handActionSeatNo].SetTimer(0);

			_alignedPlayerUis[_handActionSeatNo].UpdateWith(seat);

			if (seat.PlayerUid == _myPlayerUid)
				setActionButtonState(ActionMenuState.None);

			_handActionSeatNo = -1;
			_timerParticlesTransform.SetActiveEx(false);
		}

		IEnumerator onEnterWinnerShow(StateParam stateParam)
		{
			// 관전·다음 핸드 대기 중이면 내 JudgeInfo가 없다(null). 이때 (long)캐스팅이 예외를 내 연출 전체가 멈추던 문제 수정.
			// 칩 증감 Tracking은 이번 핸드에 참여한 경우에만 보낸다.
			if (_amIPlaying)
			{
				long lostChips = _roomStatus.GetMyCommitedThisRound();
				long winChips = (long)(_roomStatus.GetMyJudgeInfo()?.WinMoney ?? 0);

				long pureWinChips = winChips - lostChips;

				if (pureWinChips < 0)
					Tracking.OnChipsSpent(-pureWinChips, _uiParam.StageId);
				else if(pureWinChips > 0)
					Tracking.OnChipsAcquired(pureWinChips, _uiParam.StageId);
			}

			// Round스킵이 되어 보드카드를 펼쳐줘야 한다.
			if (stateParam.shouldShowBoardCardFrom >= Round.Preflop)
			{
				int cnt = 0;
				if (stateParam.shouldShowBoardCardFrom == Round.Preflop)
				{
					_commCardsController.OpenCard(0, _roomStatus.CommCards[0], 0);
					_commCardsController.OpenCard(1, _roomStatus.CommCards[1], 0.1f);
					_commCardsController.OpenCard(2, _roomStatus.CommCards[2], 0.2f);
					cnt = 3;
				}
				if (stateParam.shouldShowBoardCardFrom <= Round.Flop)
				{
					_commCardsController.OpenCard(3, _roomStatus.CommCards[3], 0.1f * cnt);
					cnt++;
				}
				if (stateParam.shouldShowBoardCardFrom <= Round.Turn)
				{
					_commCardsController.OpenCard(4, _roomStatus.CommCards[4], 0.1f * cnt);
					cnt++;
				}
				SoundManager.Instance.PlaySoundClip(CachedSounds.Play_OpenCard.Clip);

				if (_amIPlaying)
					updateUi_MyHandPotential();
				refreshMyHandType();

				yield return new WaitForSeconds(0.1f * cnt + 1f);
			}

			// 팟 칩 거두는 연출 고려
			yield return new WaitForSeconds(GameConst.WinnerShowPotGatherDurTime);

			if (!_roomStatus.Judges.IsNullOrEmpty())
			{
				// 승자당 연출 시간은 서버 WinnerShow 상태 시간 안에 끝나도록 계산한다(GameConst.CalcWinnerShowPerWinnerTime 참고).
				float perWinnerShowTime = GameConst.CalcWinnerShowPerWinnerTime(_roomStatus.Judges.CountIf(j => j.IsWinner));

				//if (_roomStatus.Round == (int)Round.Over)
				{
					foreach (var judge in _roomStatus.Judges)
					{
						int seatNo = judge.SeatIdx;
						if (judge.HoleCard0 != -1)
						{
							_alignedPlayerUis[seatNo].EnableCards(true);
							_alignedPlayerUis[seatNo].SetCards(judge.HoleCard0, judge.HoleCard1);
							uint resultEval;
							CardId[] resultCards;
							HandUtil.CalcHandRankType(judge.HoleCard0, judge.HoleCard1,
								_roomStatus.CommCards.ToArray(), _roomStatus.Round, out resultCards, out resultEval);
							// 클라 재계산 점수와 서버 점수 불일치: 개발 단계는 예외, 라이브는 경고만 남기고 서버 값(judge.Score, IsWinner)으로 진행.
							if (resultEval != (ulong)judge.Score)
								reportVerifyFailure("EvalScore not match. eval:" + resultEval + ", judgeScore:" + judge.Score);


						}
					}
				}

				List<JudgeInfo> sortedJudges = new List<JudgeInfo>(_roomStatus.Judges);
				sortedJudges.Sort((a, b) => b.Score.CompareTo(a.Score));

				foreach (var judge in sortedJudges)
				{
					int seatNo = judge.SeatIdx;
					if (judge.IsWinner)
					{
						//_winnerParticles.GetComponentsInChildren<ParticleSystem>(true).ForEach(ps => ps.time = 0);
						_winnerParticles.gameObject.SetActive(true);
						
						_winnerParticles.transform.position = _alignedPlayerUis[seatNo]._winnerEffectRoot.position;
						bool isRiverEnd = _roomStatus.CommCards.Count == 5;
						SoundManager.Instance.PlaySoundClip(seatNo==_mySeatIdx ? (isRiverEnd ? CachedSounds.Play_VictoryMe.Clip: CachedSounds.Play_VictoryFold.Clip) : CachedSounds.Play_Victory.Clip);

						uint resultEval;
						CardId[] resultCards = null;
						HandRankType handRank = HandRankType.None;
						//if (_roomStatus.Round == (int)Round.Over)
						{
							handRank = HandUtil.CalcHandRankType(judge.HoleCard0, judge.HoleCard1, _roomStatus.CommCards.ToArray(), _roomStatus.Round, out resultCards, out resultEval);
							startShowMatchingBoardCards(handRank, resultCards);
						}
						_alignedPlayerUis[seatNo].ShowWinnerFrame(true, handRank, false);

						startChipFlyToWinner(seatNo, judge.WinMoney);
						yield return new WaitForSeconds(perWinnerShowTime);

						_winnerParticles.gameObject.SetActive(false);
						_alignedPlayerUis[seatNo].ShowWinnerFrame(false, HandRankType.None, false);
					}
				}
			}

			_currStateCoroutine = null;

			//{
			//	exitCurrState();
			//	changeState(ClientRoomState.None, 0);
			//}
			yield break;
		}
		void onUpdateWinnerShow()
		{
			//if (_stateStartTime + new System.TimeSpan(GameConst.WinnerShowDurTime.Ticks * _roomStatus.Judges.CountIf(j => j.IsWinner)) <= ServerClock.Time)
			//{
			//}
		}

		void updateMyPlayerNoticeText()
		{
			if (_amIPlaying)
			{
				setMyPlayerNotice(string.Empty);
				return;
			}

			//// 참여하고 있지 않은 상태인 경우
			
			// 플레이어가 나혼자
			if (_roomStatus.Seats.CountIf(seat => seat.PlayerUid != 0) == 1)
				setMyPlayerNotice(I18N.Translate(LC.PLEASE_WAIT_FOR_THE_NEXT_HAND));
			// 칩부족
			else if (_roomStatus.GetMyChipLeft() < _roomConfig.SBlind * 2)
				setMyPlayerNotice(I18N.Translate(LC.NOT_ENOUGH_CHIPS));
			else
				setMyPlayerNotice(string.Empty);
		}

		void cleanRoom()
		{
			if (_nextRoomStatus != null)
			{
				SetRoomStatus(_nextRoomStatus);
				_nextRoomStatus = null;
			}
			clearActionTimers();
			_match = new MatchContext();
			_roomStatus.PrevTotalPot = 0;
			_roomStatus.MinRaise = 0;
			_roomStatus.HeroSeat = -1;
			_roomStatus.BetLevel = 0;
			_roomStatus.Round = (int)Round.Over;
			_roomStatus.RoomState = (int)SvRoomStates.None;
			_roomStatus.Judges.Clear();
			_roomStatus.CommCards.Clear();
			_resultRankType.SetActiveEx(false);
			_commCardsController.StopShowResultCards();
			_winnerParticles.gameObject.SetActive(false);

			for (int i = 0; i < 5; i++)
			{
				var seat = _roomStatus.Seats[i];
				seat.IsWorker = false;
				seat.LastAction = 0;
				var playerUi = _alignedPlayerUis[i];
				playerUi.UpdateWith(seat);
				//playerUi.SetWinner(string.Empty);
				playerUi.EnableCards(false);
				playerUi.HideLastAction();
				playerUi.ShowWinnerFrame(false, HandRankType.None, false);
				playerUi.ShowDealerIcon(false);
			}

			updateUiWithRoomStatus(true);

			_myHandPotential.SetActiveEx(false);
			_myHandPotential.value = 0;
			_myHandPotential.foregroundWidget.color = Color.red;

			_myHandRank.SetActiveEx(false);

			updateMyPlayerNoticeText();


			// 돈 부족
			if (_roomStatus.GetMyChipLeft() < _roomConfig.SBlind * 2)
			{

			}

			_hasSentShowHands = false;
			_amIPlaying = false;
			_showHandsBt.Hide(false);
			foreach (var ui in _allPlayerUis)
			{
				ui.HideShowHandsUi(true);
			}
		}

		void onExitWinnerShow()
		{
			FrUtil.SafeKill(_winnerTWeeners);

			cleanRoom();
			
		}

		void _DetermineActionBtEnablings()
		{
			if (_round == Round.Predeal)
			{

			}
		}

		void _OnEvent(HoldemLogic.RoomEvent e)
		{
		}

		void onEventSit(bool isMe)
		{

		}
		void onEventStand(bool isMe)
		{
		}

		void initSeatAndPositions()
		{
			int dealer = _roomStatus.Dealer;

			int firstEmptySeat = -1;
			bool showPersonalUi = (_mySeatIdx != -1) || (firstEmptySeat = _roomStatus.Seats.FindIndex(seat => seat.PlayerUid == 0)) != -1;

			//내가 Match에 참가하거나, 'Stand'중이라도 빈자리가 있으면 내 전용 UI를 띄운다.
			_myPlayerUi.SetActiveEx(showPersonalUi);
			_playerUis[0].SetActiveEx(!showPersonalUi);

			if (!showPersonalUi)
			{
				// 서 있는데 빈자리도 없는 배치임을 기록(checkMyAlignedSeatChanged()가 매번 재배치하지 않도록)
				_firstEmptySeat = NoEmptySeatWhileStanding;
				for (int i = 0; i < 5; i++)
				{
					_alignedPlayerUis[i] = _playerUis[i];
					_alignedSpeechBubbleUis[i] = _speechBubbleUis[i];
				}
				return;
			}

			// 내가 idx=M에 앉는 경우, 나를 중앙 아래(_playerUis[0])에 놓기 위해서 ccw로 쉬프트시킨다.
			// 다시 말해서, _playerUis[n]은 실제로 n+M 포지션을 뜻한다.
			int mySeat = (_mySeatIdx != -1) ? _mySeatIdx : firstEmptySeat;
			_firstEmptySeat = (_mySeatIdx != -1) ? -1 : firstEmptySeat;

			int seatShifting = (5 - mySeat) % 5;
			for (int i = 0; i < 5; i++)
			{
				int j = (i + seatShifting) % 5;
				_alignedPlayerUis[i] = (i== mySeat) ? _myPlayerUi: _playerUis[j];
				_alignedSpeechBubbleUis[i] = _speechBubbleUis[j];
			}

			for (int i = 0; i < _alignedPlayerUis.Length; i++)
			{
				var seat = _roomStatus.Seats[i];

				//_sortedPlayerUis[i].Setup(seat.Nickname, avartarImage, -1, -1, seat.Money);
				_alignedPlayerUis[i].UpdateWith(seat);
				_alignedPlayerUis[i].ShowDealerIcon(_roomStatus.IsPlayingState() && i == dealer);
				_alignedPlayerUis[i].EnableCards(false);
			}
		}

		void updateUiWithRoomStatus(bool commCards, bool instant = false)
		{
			if (commCards)
				_commCardsController.Setup(_roomStatus.CommCards);


			// update player card visibility
			//for(int i=0; i<5; i++)
			//{
			//	var seat = _roomStatus.Seats[i];
			//	_sortedPlayerUis[i].EnableCards(seat.PlayerUID != 0);
			//	if (_roomStatus.MySeat == i)
			//		_sortedPlayerUis[i].SetCards(_roomStatus.MyCard0, _roomStatus.MyCard1);
			//}

			// update the player money
			//for (int i = 0; i < 5; i++)
			//{
			//	var seat = _roomStatus.Seats[i];
			//	_alignedPlayerUis[i].UpdateWith(seat, instant);
			//}

			refreshPotUis();

			// Judge
			for (int i = 0; i < 5; i++)
			{
				var seat = _roomStatus.Seats[i];
				var playerUi = _alignedPlayerUis[i];
				if (i == _mySeatIdx)
				{
					seat.HoleCard0 = _match.MyCardId0;
					seat.HoleCard1 = _match.MyCardId1;
				}
				playerUi.UpdateWith(seat, instant);
				/*
				playerUi.SetWinner(string.Empty);
				playerUi.SetHandType(string.Empty);
				playerUi.SetCards(-1, -1);

				if (i == _mySeatIdx && _match.myCardId0 != -1 && _match.myCardId1 != -1)
				{
					playerUi.EnableCards(true);
					_sortedPlayerUis[i].SetCards(_match.myCardId0, _match.myCardId1);
				}
				else
				{
					playerUi.EnableCards(false);
					playerUi.SetCards(-1, -1);
				}
				playerUi.SetDark(seat.HasFold);

				if (seat.PlayerUid == 0)
				{
					_sortedPlayerUis[i]._smallCards[0].gameObject.SetActive(false);
					_sortedPlayerUis[i]._smallCards[1].gameObject.SetActive(false);
				}
				*/
			}

			HandAction dummy;
			updateActionButtons(out dummy);
		}

		void updateUi_MyHandPotential()
		{
			float rate = 0;

			if (_roomStatus.CommCards.Count >= 3)
			{
				ulong pocket = HandUtil.CardIdToBit(_match.MyCardId0) | HandUtil.CardIdToBit(_match.MyCardId1);
				ulong board = HandUtil.CardArrayToBits(_roomStatus.CommCards.ToArray());

				int numOpponents = _roomStatus.Seats.CountIf(s => s.PlayerUid != 0 && s.PlayerUid != _myPlayerUid && s.IsWorker && !s.HasFold);
				try
				{
					rate = HandUtil.CalcWinRate(pocket, board, numOpponents);
				}
				catch (System.Exception e)
				{
					// 승률 표시는 보조 정보이므로 라이브에서는 경고만 남기고 기존 표시를 그대로 둔다.
					reportVerifyFailure("CalcWinRate() Error." + " pocket:" + pocket + " board:" + board + " myCardIds:" + _match.MyCardId0 + ", " + _match.MyCardId1 + " ex:" + e.Message);
					return;
				}
			}
			else
			{
				switch (SmartAI.PreFlop(_match.MyCardId0, _match.MyCardId1))
				{
					case SmartAI.CardValuationType.Unplayable:
						rate = 0.1f;
						break;
					case SmartAI.CardValuationType.NotRecommended:
						rate = 0.25f;
						break;
					case SmartAI.CardValuationType.Risky:
						rate = 0.5f;
						break;
					case SmartAI.CardValuationType.Recommended:
						rate = 0.8f;
						break;
				}
			}

			_myHandPotential.SetActiveEx(true);

			if (_myHandPotential.alpha == 0)
				HOTween.To(_myHandPotential, 0.2f, new TweenParms().Prop("alpha", 1f).AutoKill(true));

			HOTween.To(_myHandPotential, 0.5f, new TweenParms().Prop("value", rate).AutoKill(true));

			Color color = Color.red;
			if (rate >= 0.75f)
				color = Color.green;
			else if (rate >= 0.5f)
				color = Color.yellow;
			else if (rate >= 0.25f)
				color = new Color(1f, 0.5f, 0.25f);
			HOTween.To(_myHandPotential.foregroundWidget, 0.5f, new TweenParms().Prop("color", color).AutoKill(true));
		}

		void refreshMyHandType()
		{
			if (!_amIPlaying)
				return;

			_myHandRank.SetActiveEx(true);
			HandRankType handRank = HandUtil.CalcHandRankType(_match.MyCardId0, _match.MyCardId1, _roomStatus.CommCards.ToArray(), _roomStatus.Round);
			_myHandRank.text = RoomUtil.GetHandRankLocalText(handRank);

			HandRankPopupUi ui = GuiManager.Instance.FindUi(UiId.HandRankPopupUi) as HandRankPopupUi;
			if (ui) ui.SetHandRank(handRank);
		}


		void updatePlayerUiBuyInTimer()
		{
			float remainRate = Mathf.Max(0, (GameConst.ActionTimeoutForCl - _stateTime) / GameConst.ActionTimeoutForCl);
			for (int i = 0; i < 5; i++)
			{
				var seat = _roomStatus.Seats[i];
				if (seat.PlayerUid == 0)
				{
					_alignedPlayerUis[i].SetTimer(0);
					continue;
				}
				if (seat.Money < _roomConfig.SBlind * 2)
					_alignedPlayerUis[i].SetTimer(remainRate);
			}
		}

		void clearActionTimers()
		{
			foreach(var ui in _alignedPlayerUis)
				ui.SetTimer(0);

			_timerParticlesTransform.SetActiveEx(false);
		}

		void updateActionTimers()
		{
			float remainRate = 0;

			if (_stateTime < GameConst.ActionTimeoutForCl)
			{
				if (_stateTime < GameConst.ActionPortraitTurningTimeout)
					remainRate = 0;
				else
				{
					float stateTime2 = _stateTime - GameConst.ActionPortraitTurningTimeout;
					float actionTimeout2 = GameConst.ActionTimeoutForCl - GameConst.ActionPortraitTurningTimeout;
					remainRate = (actionTimeout2 - stateTime2) / actionTimeout2;
				}
			}

			// 내 턴이고 액션을 이미 보냈다면 타이머를 그리지 않는다.
			if (_handActionSent)
				remainRate = 0;

			bool hasActiveTimer = false;
			for (int i = 0; i < 5; i++)
			{
				float val = (_roomStatus.HeroSeat != i) ? 0 : remainRate;
				_alignedPlayerUis[i].SetTimer(val);
				if (val > 0)
				{
					hasActiveTimer = true;
					if (_timerParticlesTransform.parent != _alignedPlayerUis[i].PortraitRoot)
					{
						_timerParticlesTransform.SetParent(_alignedPlayerUis[i].PortraitRoot);
						_timerParticlesTransform.localPosition = Vector3.zero;
						_timerParticlesTransform.localScale = Vector3.one;
					}
					_timerParticlesTransform.localRotation = Quaternion.Euler(new Vector3(0, 0, 360 * val));
				}
			}
			_timerParticlesTransform.SetActiveEx(hasActiveTimer);

		}

		class UpdateOption
		{
			//public bool CommCardOpen;
		}

		// [Sync] 룸유저 입장
		public void OnSync_RoomUserEnter(Protocol.Sync.RoomUserEnter msg)
		{
			RoomStatus roomStatus = _nextRoomStatus ?? _roomStatus;
			var seat = roomStatus.Seats[msg.SeatIdx];
			if (seat.PlayerUid != 0)
			{
				return;
			}

			//if (_isPracticeMode)
			//	endPracticeMode();

			SoundManager.Instance.PlaySoundClip(CachedSounds.Play_TableIn.Clip);

			seat.PlayerUid = msg.PlayerUid;
			seat.Nickname = msg.Nickname;
			seat.Money = msg.Money;
			seat.PortraitEx = msg.PortraitEx;
			seat.IsWorker = false;

			if (_mySeatIdx == -1)
				checkMyAlignedSeatChanged();

			var playerUi = _alignedPlayerUis[msg.SeatIdx];
			playerUi.UpdateWith(seat);

			updatePracticeModeUi();
		}

		RoomStatus _nextRoomStatus;
		bool _deferedWinnerShow = false;

		// [Sync] 내가 강퇴당함
		public void OnSync_MeExitRoom(Protocol.Actions.ExitRoom msg)
		{
			Close();
		}

		// [Sync] 룸유저 퇴장
		public void OnSync_RoomUserExit(Protocol.Sync.RoomUserExit msg)
		{
			if(msg.PlayerUid == _myPlayerUid)
			{
				_amIPlaying = false;
				_mySeatIdx = -1;
			}

			int seatIdx = _roomStatus.Seats.FindIndex(s => s.PlayerUid == msg.PlayerUid);
			if (seatIdx == -1 || msg.SeatIdx != seatIdx)
			{
				return;
			}
			if (_roomStatus.RoomState == (int)SvRoomStates.WinnerShow || _deferedWinnerShow)
			{
				_nextRoomStatus = msg.RoomStatus;
				return;
			}

			SoundManager.Instance.PlaySoundClip(CachedSounds.Play_TableOut.Clip);

			var seat = _roomStatus.Seats[seatIdx];
			seat.PlayerUid = 0;
			seat.Nickname = string.Empty;
			seat.Money = 0;
			seat.IsWorker = false;
			seat.LastAction = 0;

			if (_mySeatIdx == -1)
				checkMyAlignedSeatChanged();

			var playerUi = _alignedPlayerUis[seatIdx];
			playerUi.UpdateWith(seat);

			// HandAction응답과 동일한 처리를 하느냐 마느냐
			if (msg.RoomStateChanged
				|| (msg.IsHero && msg.SeatIdx == _roomStatus.HeroSeat && _clientRoomState == ClientRoomState.HandAction)
				|| msg.RoomStatus.RoomState == (int)SvRoomStates.WinnerShow
				)
			{
				//_nextRoomStatus = msg.RoomStatus;
				//StartCoroutine(handleSyncHandAction((int)HandActionTypes.Fold, msg.SeatIdx, msg.RoomStatus));
				handleSyncHandAction((int)HandActionTypes.Fold, msg.SeatIdx, msg.RoomStatus);
			}
			//else if(msg.IsHero && msg.SeatIdx == _roomStatus.HeroSeat && _clientRoomState == ClientRoomState.NewCardShow)
			//{
			//	_heroFoldReserved = msg;
			//	_roomStatus = msg.RoomStatus;
			//}
			else
			{
				// RoomStatus 바로 갱신 (CHECK: 위험할 수 있는가?)
				SetRoomStatus(msg.RoomStatus);
			}
			PortraitTextureCache.Instance.UnRegPortrait(seat.PortraitEx);

			updatePracticeModeUi();
		}

		public void OnSync_RoomUpdateState(Protocol.Sync.RoomUpdateState msg)
		{
			exitCurrState();
			SetRoomStatus(msg.RoomStatus);

			if (msg.RoomStatus.RoomState == (int)SvRoomStates.WaitBuyIn)
				changeState(ClientRoomState.WaitBuyIn, _roomStatus.StateTime);
			else if (msg.RoomStatus.RoomState == (int)SvRoomStates.None)
			{
				changeState(ClientRoomState.None, _roomStatus.StateTime);

				if (_isPracticeMode)
				{
					endPracticeMode();
				}
			}
		}

		public void OnSync_RoomPredeal(Protocol.Sync.RoomPredeal msg)
		{
			exitCurrState();
			SetRoomStatus(msg.RoomStatus);
				

			_prevHistoryInfo = _historyInfo;
			if(msg.HistoryInfo != null)
				_historyInfo = msg.HistoryInfo;

			initSeatAndPositions();

			_amIPlaying = _roomStatus.GetIfIAmPlaying();

			//if(_getChipsMenuBt)
			//	_getChipsMenuBt.buttonEnabled = !_amIPlaying && !RoomBuyInProcess.IsProgressing;

			_roomStatus.GetMyCards(out _match.MyCardId0, out _match.MyCardId1);
			// 내 홀카드가 담긴 로그이므로 라이브 빌드에서는 남기지 않는다.
			if (!FrApplication.IsLiveMode)
				Debug.Log("<color=white>OnSync_RoomPredeal() GetMyCards: " + _match.MyCardId0 + ", " + _match.MyCardId1 + "</color>");

			if (!_amIPlaying)
				setMyPlayerNotice(I18N.Translate(LC.NOT_ENOUGH_CHIPS));
			else
				setMyPlayerNotice(string.Empty);

			changeState(ClientRoomState.PredealShow, _roomStatus.StateTime);
		}

		public void OnSync_RoomPreflop(Protocol.Sync.RoomPreflop msg)
		{
			{
				exitCurrState();
				_roomStatus.HeroSeat = msg.HeroSeat;
				_roomStatus.Round = (int)Round.Preflop;
				_roomStatus.RoomState = (int)SvRoomStates.WaitHandAction;

				if (msg.RoomStatusIfHasWinner != null)
					SetRoomStatus(msg.RoomStatusIfHasWinner);

				if (msg.HistoryInfo != null)
					_historyInfo = msg.HistoryInfo;

				changeState(ClientRoomState.HandAction, _roomStatus.StateTime);
			}
		}

		// [Sync] Hand 액션
		public void OnSync_HandAction(Protocol.Sync.RoomHandAction msg)
		{
			if (msg.HistoryInfo != null)
				_historyInfo = msg.HistoryInfo;

			//StartCoroutine(handleSyncHandAction(msg.ActionType, msg.SeatIdx, msg.RoomStatus));
			handleSyncHandAction(msg.ActionType, msg.SeatIdx, msg.RoomStatus);
		}

		// [Sync] 누군가 홀 카드 공개함
		public void OnSync_ShowHoleCards(Protocol.Sync.ShowHoleCards msg)
		{
			int idx = _roomStatus.Seats.FindIndex(entry => entry.PlayerUid == msg.PlayerUid);
			if (idx == -1)
				return;
			var seat = _roomStatus.Seats[idx];

			if(_roomStatus.Round >= (int)Round.Flop)
				_alignedPlayerUis[idx].ShowShowHandsUi(msg.HoleCard0, msg.HoleCard1, _roomStatus.CommCards.ToArray(), (Round)_roomStatus.Round, false);
		}

		public void OnSync_Speech(Protocol.Sync.Speech msg)
		{
			showSpeechBubble(msg.PlayerUid, msg.MacroId, msg.Message);
		}

		public void OnResp_Speech(Protocol.Actions.Speech msg)
		{
			showSpeechBubble(_myPlayerUid, msg.MacroId, msg.Message);
		}

		// 말풍선 UI(_speechBubbleUis 인덱스)별로 숨김 코루틴을 하나만 유지한다.
		// (예전에는 같은 유저가 연달아 말하면 앞 코루틴이 2초 뒤 말풍선을 꺼서 새 말풍선이 일찍 사라졌다)
		Coroutine[] _speechBubbleHideCoroutines;

		void showSpeechBubble(int playerUid, int macroId, string message)
		{
			int idx = _roomStatus.Seats.FindIndex(seat => seat.PlayerUid == playerUid);
			if (idx == -1)
				return;
			if (macroId > 0)
				message = ChatCDB.Instance.FindDef(macroId)?.Message;
			if (message == null)
				return;
			if (macroId == 0)
			{
				message = BannedWordsUtil.MakeFilteredText_All(BannedWordsType.Chat, message);
			}
			SoundManager.Instance.PlaySoundClip(CachedSounds.Play_Chat.Clip);

			var ui = _alignedSpeechBubbleUis[idx];
			ui.Setup(message);
			ui.SetActiveEx(true);

			int uiIdx = System.Array.IndexOf(_speechBubbleUis, ui);
			if (uiIdx == -1)
				return;
			if (_speechBubbleHideCoroutines == null || _speechBubbleHideCoroutines.Length != _speechBubbleUis.Length)
				_speechBubbleHideCoroutines = new Coroutine[_speechBubbleUis.Length];
			if (_speechBubbleHideCoroutines[uiIdx] != null)
				StopCoroutine(_speechBubbleHideCoroutines[uiIdx]);
			_speechBubbleHideCoroutines[uiIdx] = StartCoroutine(hideSpeechBubbleLater(uiIdx, 2f));
		}

		IEnumerator hideSpeechBubbleLater(int uiIdx, float delay)
		{
			yield return new WaitForSeconds(delay);
			_speechBubbleUis[uiIdx].SetActiveEx(false);
			_speechBubbleHideCoroutines[uiIdx] = null;
		}
		//RoomStatus _nextRoomStatus;

		/*IEnumerator*/void handleSyncHandAction(int actionType, int seatIdx, RoomStatus roomStatus)
		{
			if (!FrApplication.IsLiveMode)
				Debug.Log("<color=white>handleSyncHandAction</color>");

			// 예외상황 주의: 유저 퇴장에 의해 seatIdx가 이전 _roomStatus.Hero가 아닐 수 있음

			Round prevRound = (Round)_roomStatus.Round;
			//--long prevRaise2x = _roomStatus.MinRaise + _roomStatus.Seats[seatIdx].CallAmount;

			bool roundChanged = prevRound != (Round)roomStatus.Round;

			// 상대방의 액션 사운드. (내사운드는 보낼때 출력)
			if (seatIdx != _mySeatIdx)
			{
				long prevMoney = _roomStatus.Seats[seatIdx].Money;
				long actionChips = roomStatus.Seats[seatIdx].Money - prevMoney;

				bool isBigBet = false;
				if (actionType == (int)HandActionTypes.Raise)
					isBigBet = true;// (actionChips > prevRaise2x);
				else
				{
					int div;
					long defBet = calcDefaultBetAmount(out div);
					isBigBet = actionChips >= defBet;
				}
				playActionSound(actionType, roomStatus.Seats[seatIdx].Money == 0, isBigBet);
			}

			var seat = _roomStatus.Seats[seatIdx];
			
			// HandAction 출력 + (새 커뮤니티카드 오픈) + 다음 턴 쿨타임 시작
			seat.LastAction = actionType;//, Chips = net.ActionChips, SeatNo = net.SeatNo };
			seat.CommittedThisRound = roomStatus.Seats[seatIdx].CommittedThisRound;
			
			_alignedPlayerUis[seatIdx].SetLastAction((HandActionTypes)actionType, seat.Money == 0, false);
			_alignedPlayerUis[seatIdx].SetBetMoney(seat.CommittedThisRound);

			// RoomStatus가 다음 상태로 갱신될 것이므로 잠깐 동안 LastAction등을 출력해준다.
			if (roundChanged || roomStatus.RoomState == (int)SvRoomStates.WinnerShow)
			{
				foreach (var playerUi in _alignedPlayerUis)
					playerUi.HideLastAction();

				//_alignedPlayerUis[seatIdx].UpdateWith(_roomStatus.Seats[seatIdx]);
				_deferedWinnerShow = true;

				//NetworkManager.Instance.PopMessageDelayTime = 1f;
				//yield return new WaitForSeconds(1.0f);

				// 베팅가능자가 없어서 최종라운드로 건너 뛴 경우
				if (prevRound < Round.River && roomStatus.RoomState == (int)SvRoomStates.WinnerShow && roomStatus.CommCards.Count == 5)
				{
					_stateParam.shouldShowBoardCardFrom = (Round)_roomStatus.Round;
				}
			}

			{
				if (_clientRoomState != ClientRoomState.WinnerShow)
					exitCurrState();

				if (roundChanged || roomStatus.RoomState == (int)SvRoomStates.WinnerShow)
				{
					if(_clientRoomState != ClientRoomState.WinnerShow)
						startGatherChipsAnimStart();
				}

				//// 이제 기존 _roomStatus를 새 roomtatus로 교체한다.

				SetRoomStatus(roomStatus);

				_deferedWinnerShow = false;

				_alignedPlayerUis[seatIdx].UpdateWith(_roomStatus.Seats[seatIdx]);

				refreshPotUis();

				if (actionType == (int)HandActionTypes.Fold && _amIPlaying && _roomStatus.Round >= (int)Round.Flop)
					updateUi_MyHandPotential();

				// ClientRoomState 결정. 
				// HandAction, NewCardShow, WinnerShow 중 하나가 된다.

				ClientRoomState newState = ClientRoomState.HandAction;

				if (_roomStatus.RoomState == (int)SvRoomStates.WinnerShow)
				{
					newState = ClientRoomState.WinnerShow;
				}
				else if (roundChanged)
				{
					newState = ClientRoomState.NewCardShow;
				}

				changeState(newState, _roomStatus.StateTime);
			}

			tryActivateShowHandsBt();

			//yield return null;
		}



		void startCardDistributeAnim(bool fromMidTime = false)
		{
			FrUtil.SafeKill(_tweeners);

			SoundManager.Instance.PlaySoundClip(CachedSounds.Play_GetCard.Clip);

			float elapsedTime = 0;
			for (int k = 0; k < 2; k++)
			{
				for (int i = 0; i < _roomStatus.Seats.Count; i++)
				{
					int seatIdx = (_roomStatus.Dealer + 1 + i) % _roomStatus.Seats.Count;
					var seat = _roomStatus.Seats[seatIdx];
					if (seat.PlayerUid == 0)
						continue;

					if (fromMidTime && _stateTime > elapsedTime)
					{
						// 이미 애니메이션 타이밍은 지나갔으니 최종 위치에서 보여준다.
						setCardDistributionEndPosition(k, _alignedPlayerUis[seatIdx]._smallCards[k], seatIdx);
					}
					else
					{
						startCardDistributionAnim(k, _alignedPlayerUis[seatIdx]._smallCards[k], elapsedTime, seatIdx);
					}
					elapsedTime += GameConst.PredealShowUnitTime;
				}
			}
		}

		void setCardDistributionEndPosition(int iHand, SmallCardUi smallCardUi, int seatIdx)
		{
			// 내 카드라면
			if (_roomStatus.GetMySeatIdx() == seatIdx && _roomStatus.GetIfIAmPlaying())
			{
				smallCardUi.SetActiveEx(false);

				_alignedPlayerUis[seatIdx]._cardUis[iHand].SetActiveEx(true);
				_alignedPlayerUis[seatIdx]._cardUis[iHand].transform.localPosition = _frontCardPosTo[iHand];

				if (iHand == 0)
				{
					// 아직 첫카드인 경우 뒷면.
					_alignedPlayerUis[seatIdx].SetCards(-1, -1);
				}
				else
				{
					// 두번째 카드 차례일때 첫번째 카드와 같이 보여준다.
					_alignedPlayerUis[seatIdx]._cardUis[0].Setup(_match.MyCardId0);
					_alignedPlayerUis[seatIdx]._cardUis[1].Setup(_match.MyCardId1);
				}
			}
		}

		void startCardDistributionAnim(int iHand, SmallCardUi cardUi, float startTime, int seatIdx)
		{
			//--bool isDealer = seatIdx == _roomStatus.Dealer;
			Transform dealerTr = _cardDealingPos;
			Vector3 finalPos = cardUi.transform.position;
			cardUi.transform.position = dealerTr.position;
			//float finalHeading = cardUi.transform.rotation.eulerAngles.z;
			//cardUi.Heading = 0;// isDealer ? 0 : (finalHeading + 360 * 3);
			cardUi.Alpha = 0;

			_tweeners.Add(HOTween.To(cardUi, 0.5f, new TweenParms().Prop(@"Alpha", 1.0f).Ease(EaseType.EaseOutExpo).Delay(startTime).OnUpdate(cb =>
			{
				cardUi.Heading = cardUi.Heading;
			})));
			_tweeners.Add(HOTween.To(cardUi.transform, 0.5f, new TweenParms().Prop(@"position", finalPos).Ease(EaseType.EaseOutSine).Delay(startTime).OnComplete((cb1) =>
			{
				// 내 카드라면
				if (_roomStatus.GetMySeatIdx() == seatIdx && _roomStatus.GetIfIAmPlaying())
				{
					_alignedPlayerUis[seatIdx].SetCards(-1, -1);
					Transform cardUiTrans = _alignedPlayerUis[seatIdx]._cardUis[iHand].transform;
					cardUiTrans.localPosition = _frontCardPosFrom[iHand];
					cardUiTrans.SetActiveEx(true);
					// 밑에서 위로 올라오는 연출
					_tweeners.Add(HOTween.To(cardUiTrans, 0.2f, new TweenParms().Prop(@"localPosition", _frontCardPosTo[iHand]).Ease(EaseType.EaseInSine).OnComplete((cb2) =>
					{
						// 두번째 카드가 올라왔으면
						if (iHand == 1)
						{
							// 두개의 카드를 반바퀴 돌림(스케일을 사용).
							for (int iHand2 = 0; iHand2 < 2; iHand2++)
							{
								int iHand3 = iHand2;
								Transform cardUiTrans2 = _alignedPlayerUis[seatIdx]._cardUis[iHand2].transform;
								_tweeners.Add(HOTween.To(cardUiTrans2, 0.2f * 0.5f, new TweenParms().Prop(@"localScale", new Vector3(0, 1, 1)).Ease(EaseType.Linear).Delay(0).OnComplete((cb3) =>
								{
									_alignedPlayerUis[seatIdx]._cardUis[iHand3].Setup(iHand3 == 0 ? _match.MyCardId0 : _match.MyCardId1);

									_tweeners.Add(HOTween.To(cardUiTrans2, 0.2f * 0.5f, new TweenParms().Prop(@"localScale", new Vector3(1, 1, 1)).Ease(EaseType.Linear).Delay(0.1f).OnComplete((cb4) =>
									{
										refreshMyHandType();

										if (_amIPlaying)
											updateUi_MyHandPotential();

									})));
								})));
							}
						}
					})));
				}
			})));
		}

		void startPayChipsAnim(int seat)
		{
			Vector3 goalPos = _alignedPlayerUis[seat]._avartar.transform.position;

			for (int i = 0; i < _payChips.Length; i++)
			{
				UIWidget chipIcon = _payChips[i];
				chipIcon.transform.position = _totalPot.transform.position;
				chipIcon.gameObject.SetActive(true);
				chipIcon.alpha = 1;
				float startTime = i * 0.05f;
				float durTime = 0.7f;
				_tweeners.Add(HOTween.To(chipIcon, durTime, new TweenParms().Prop(@"alpha", 0.0f).Ease(EaseType.EaseInExpo).Delay(startTime).OnUpdate(cb =>
				{
				})));
				_tweeners.Add(HOTween.To(chipIcon.transform, durTime, new TweenParms().Prop(@"position", goalPos).Ease(EaseType.Linear).Delay(startTime).OnComplete(delegate (TweenEvent p_callbackData)
				{
				})));
			}
		}
		void startGatherChipsAnimStart()
		{
			Vector3 goalPos = _totalPot.transform.position;

			long prevPot = _roomStatus.PrevTotalPot;

			for (int i = 0; i < _collectChips.Length; i++)
			{
				//_alignedPlayerUis[i].HideLastAction();

				long betThisRound = _roomStatus.Seats[i].CommittedThisRound;
				if (betThisRound == 0)
					continue;

				UIWidget chipIcon = _collectChips[i];
				chipIcon.transform.position = _alignedPlayerUis[i]._betMoney.transform.position;
				chipIcon.gameObject.SetActive(true);
				
				chipIcon.alpha = 1;
				float startTime = 0f;
				float durTime = 0.5f;
				//_tweeners.Add(HOTween.To(chipIcon, durTime, new TweenParms().Prop(@"alpha", 0.0f).Ease(EaseType.EaseInExpo).Delay(startTime).OnUpdate(cb =>
				//{
				//})));
				_tweeners.Add(HOTween.To(chipIcon.transform, durTime, new TweenParms().Prop(@"position", goalPos).Ease(EaseType.Linear).Delay(startTime).OnComplete(delegate (TweenEvent p_callbackData)
				{
					//int seatNo = (int)p_callbackData.parms[0];
					UIWidget chipIcon_ = p_callbackData.parms[1] as UIWidget;
					//--long betThisRound_ = (long)p_callbackData.parms[2];

					chipIcon_.gameObject.SetActive(false);
					prevPot += betThisRound;

					//_totalPot.text = "$" + prevPot;

					SoundManager.Instance.PlaySoundClip(CachedSounds.Play_Pot.Clip);

				}, i, chipIcon, betThisRound)));
			}
		}

		void updateActionButtons(out HandAction commitReserved)
		{
			commitReserved = null;

			bool enableButtons = true;
			if (_roomStatus.RoomState != (int)SvRoomStates.WaitHandAction)
				enableButtons = false;
			if (!_amIPlaying || _handActionSeatNo==-1 || _roomStatus.Seats[_mySeatIdx].HasFold)
				enableButtons = false;

			if (!enableButtons)
			{
				
				setActionButtonState(ActionMenuState.None);
				return;
			}

			if(_roomStatus.GetMyChipLeft() == 0)
			{
				setActionButtonState(ActionMenuState.None);
				return;
			}

			bool myTurn = (_roomStatus.Seats[_handActionSeatNo].PlayerUid == _myPlayerUid);
			int idx = myTurn ? 0 : 1;

			UISmartButton[] _subBetButtons = new UISmartButton[3];
			UISmartButton _foldBt;
			UISmartButton _checkBt;
			UISmartButton _raiseBt;
			UISmartButton _raise2xBt;
			UISmartButton _raise4xBt;
			UISmartButton _allInBt;

			_foldBt = _foldBts[idx];
			_checkBt = _checkBts[idx];
			_raiseBt = _raiseBts[idx];
			_raise2xBt = _raise2xBts[idx];
			_raise4xBt = _raise4xBts[idx];
			_allInBt = _allInBts[idx];
			_subBetButtons[0] = _raise2xBt;
			_subBetButtons[1] = _raise4xBt;
			_subBetButtons[2] = _allInBt;

			
			var seat = _roomStatus.Seats[_mySeatIdx];

			long callAmount = seat.CallAmount;
			long raise = _roomStatus.MinRaise;

			// check/call button
			if (seat.CallAmount == 0)
			{
				_foldBt.SetText(I18N.Translate(myTurn? "FOLD" : "CHECK/FOLD"));
				_checkBt.SetText(I18N.Translate("CHECK"));
			}
			else
			{
				//bool hasMinChips = (seat.Money >= seat.CallAmount);
				//_checkBt.buttonEnabled = true;// hasMinChips;
				_foldBt.SetText(I18N.Translate("FOLD"));
				_checkBt.SetText(I18N.Translate("CALL") + "\n$" + seat.CallAmount.ToMoneyStringKMBT(_baseChips));
			}

			_bbc = determineBetActions();

			
			_raiseBt.SetText(I18N.Translate((_roomStatus.BetLevel == 0) ? "BET" : "RAISE"));

			_raiseBt.buttonEnabled = myTurn && _bbc.showBetSlider; 

			for (int i = 0; i < _bbc.Infoes.Count; i++)
			{
				if (!FrApplication.IsLiveMode)
					Debug.Log($"Build Bet Button[{i}] - {_bbc.Infoes[i].Label}");
				//_subBetButtons[i].buttonEnabled = true;
				_subBetButtons[i].SetActiveEx(true);
				_subBetButtons[i].SetText(_bbc.Infoes[i].Label);
			}
			for (int i = _bbc.Infoes.Count; i<3;  i++)
				_subBetButtons[i].SetActiveEx(false);

			// 예약액션이 있더라도 베팅 레벨가 달라지면 예약을 취소한다. (예약 버튼이 리셋되어 다시 올라온다)
			if (_match.HasReserved())
			{
				if((_match.ReservedActionType == HandActionTypes.Bet || _match.ReservedActionType == HandActionTypes.Raise)
				&& _match.ReservedBetLv != _roomStatus.BetLevel)
					clearReservation();
				// CHECK를 예약했는데 콜 비용이 발생하면 예약 취소
				if (_match.ReservedActionType == HandActionTypes.Check && callAmount > 0)
					clearReservation();
				// 'CHECk/FOLD' 예약을 했는데 베팅 레벨이 0 --> 1이상이 되면 예약을 취소한다.
				if ((_match.ReservedActionType == HandActionTypes.Fold) 
				&& _match.ReservedBetLv==0 && _roomStatus.BetLevel > 0)
					clearReservation();
			}

			if (myTurn && _match.HasReserved())
			{
				// 예약액션이 있는 경우 자동 전송 준비
				var actionType = _match.ReservedActionType;
				var amount = _match.ReservedMoney;
				if (actionType == HandActionTypes.Fold && _match.ReservedBetLv == 0)
					actionType = HandActionTypes.Check;
				commitReserved = new HandAction() { ActionType = actionType, Amount = amount };
				clearReservation();
			}
			else
			{
				setActionButtonState(myTurn ? ActionMenuState.ActionActive : ActionMenuState.ReserveActive);
			}
		}

		long calcDefaultBetAmount(out int div)
		{
			div = 4;

			long amount = _roomStatus.PrevTotalPot / div;
			if (amount < _roomConfig.SBlind * 2)
			{
				div = 2;
				amount = _roomStatus.PrevTotalPot / div;
			}
			if (amount < _roomConfig.SBlind * 2)
			{
				div = 1;
				amount = _roomStatus.PrevTotalPot;
			}
			return amount;
		}

		BetButtonContext determineBetActions()
		{
			BetButtonContext bbc = new BetButtonContext();

			long myMoney = _roomStatus.GetMyChipLeft();
			long callAmount = _roomStatus.Seats[_mySeatIdx].CallAmount;
			long raise = _roomStatus.MinRaise;

			bbc.showBetSlider = myMoney > callAmount + _roomStatus.MinRaise;

			bbc.actionType = (_roomStatus.BetLevel == 0) ? HandActionTypes.Bet : HandActionTypes.Raise;
			bbc.MinBet = callAmount + _roomStatus.MinRaise;
			bbc.MaxBet = myMoney;

			if (bbc.actionType == HandActionTypes.Raise)
			{
				string suffix = (_roomStatus.Round == (int)Round.Preflop && _roomStatus.BetLevel == 1) ? "BLIND" : "RAISE";
				long amount = callAmount + raise;
				if (amount < myMoney)
				{
					bbc.Infoes.Add(new BetButtonInfo() { Type = BetButtonType.X2, Label = string.Format(I18N.Translate("X{0}_" + suffix), 2), Amount = amount });

					amount = callAmount + raise * 3;
					if (amount < myMoney)
						bbc.Infoes.Add(new BetButtonInfo() { Type = BetButtonType.X4, Label = string.Format(I18N.Translate("X{0}_" + suffix), 4), Amount = amount });
				}
				bbc.Infoes.Add(new BetButtonInfo() { Type = BetButtonType.AllIn, Label = I18N.Translate("ALL_IN"), Amount = myMoney });
			}
			else // BET
			{
				int div = 4;
				long amount = calcDefaultBetAmount(out div);
				
				if (amount < myMoney)
				{
					string label = (div == 1) ? I18N.Translate("POT") : string.Format(I18N.Translate("{0}_POT"), "1/" + div);
					bbc.Infoes.Add(new BetButtonInfo() { Type = BetButtonType.X2, Label = label, Amount = amount });

					if (div > 1)
					{
						div = 1;
						amount = _roomStatus.PrevTotalPot;

						if (amount < myMoney)
						{
							label = (div == 1) ? I18N.Translate("POT") : string.Format(I18N.Translate("{0}_POT"), "1/" + div);
							bbc.Infoes.Add(new BetButtonInfo() { Type = BetButtonType.X4, Label = label, Amount = amount });
						}
					}
				}
				bbc.Infoes.Add(new BetButtonInfo() { Type = BetButtonType.AllIn, Label = I18N.Translate("ALL_IN"), Amount = myMoney });

			}
			return bbc;
		}

		public void OnClickAIButton(int index, string name)
		{
			string indexS = index.ToString();
			switch (name)
			{
				case "Del":
					_mainMenuPopupUi.SetActiveEx(false);
					new NetDeveloperCmd("RemoveAI", indexS).Send(() => { });
					break;
				case "Fold":
					_mainMenuPopupUi.SetActiveEx(false);
					new NetDeveloperCmd("AddAI", indexS, "2").Send(() => { });
					break;
				case "Smart":
					_mainMenuPopupUi.SetActiveEx(false);
					new NetDeveloperCmd("AddAI", indexS, "0").Send(() => { });
					break;
				case "Call":
					_mainMenuPopupUi.SetActiveEx(false);
					new NetDeveloperCmd("AddAI", indexS, "1").Send(() => { });
					break;
				case "Raise":
					_mainMenuPopupUi.SetActiveEx(false);
					new NetDeveloperCmd("AddAI", indexS, "3").Send(() => { });
					break;
				case "AllIn":
					_mainMenuPopupUi.SetActiveEx(false);
					new NetDeveloperCmd("AddAI", indexS, "4").Send(() => { });
					break;
			}
		}

		void startExitRoom()
		{
			_isRoomExiting = true;
			var net = new NetExitRoom();
			net.Send(() =>
			{
				Close();
			});
		}

		public void OnClickButton()
		{
			switch(UISmartButton.current._btId)
			{
				case "OpenMainMenu":
					_mainMenuPopupUi.SetActiveEx(true);
					break;
				case "CloseMainMenu":
					_mainMenuPopupUi.SetActiveEx(false);
					break;
				case "ExitRoom":
					{
						_mainMenuPopupUi.SetActiveEx(false);
						if (!_isPracticeMode 
							&& (_clientRoomState == ClientRoomState.PredealShow
							|| _clientRoomState == ClientRoomState.HandAction
							|| _clientRoomState == ClientRoomState.NewCardShow))
						{
							MsgBoxUi.Show(I18N.Translate("LEAVE_STAGE_IN_BET"), MsgBoxType.OkCancel).SetResultCb<UiResult>(uiResult =>
							{
								if (uiResult.btId == ButtonId.OK)
									startExitRoom();
							});
						}
						else
						{
							startExitRoom();
						}
						
					}
					break;
				case "NewTable":
					_mainMenuPopupUi.SetActiveEx(false);
					if (!_isPracticeMode
							&& (_clientRoomState == ClientRoomState.PredealShow
							|| _clientRoomState == ClientRoomState.HandAction
							|| _clientRoomState == ClientRoomState.NewCardShow))
					{
						MsgBoxUi.Show(I18N.Translate("LEAVE_STAGE_IN_BET"), MsgBoxType.OkCancel).SetResultCb<UiResult>(uiResult =>
						{
							if (uiResult.btId == ButtonId.OK)
								enterNewRoom();
						});
					}
					else
					{
						enterNewRoom();
					}
					break;
				case "HandRank":
					_mainMenuPopupUi.SetActiveEx(false);
					openHandRankChart();
					break;
				case "OpenChatMenu":
					_chatMenuPopupUi.SetActiveEx(true);
					break;
				case "ChatManual":
					break;
				case "CloseChatMenu":
					_chatMenuPopupUi.SetActiveEx(false);
					break;
				case "OpenShop":
					{
						_chatMenuPopupUi.SetActiveEx(false);

						NetGetShopStatus net = new NetGetShopStatus();
						net.Send(() =>
						{
							GuiManager.Instance.ShowPopup(UiId.ShopPopupUi, new ShopPopupUiParam(net.msg.LgTierNo));
						});
					}
					//_chatMenuPopupUi.SetActiveEx(false);
					//if (_roomStatus.GetIfIAmPlaying())
					//	break;
					//RoomBuyInProcess.TryBuyInOrShop(_uiParam.StageId, (buyInAmount, isAutoBuyIn) =>
					//{
					//	// 바이인 성공 (강퇴당한 경우엔 UI가 이미 닫혔다는 점 주의)
					//	if (buyInAmount >= _roomConfig.SBlind * 2 && _uiState == UiState.Inited)
					//	{
					//		_roomStatus.SetMyChipManually(buyInAmount);
					//		if(_roomStatus.GetMySeatIdx() != -1)
					//			_playerUis[0].SetMoney(buyInAmount);
					//	}
					//});
					break;
				
				case "RemoveAIs":
					_mainMenuPopupUi.SetActiveEx(false);
					new NetDeveloperCmd("RemoveAIs").Send(() => { });
					break;
				
				case "Toggle_IgnoreActionTimeout":
					_mainMenuPopupUi.SetActiveEx(false);
					new NetDeveloperCmd("Toggle_IgnoreActionTimeout").Send(() => { _devOptions.Flags^=(int)RoomDevOptionFlags.IgnoreActionTimeout; refreshDeveloperTopLabel(); });
					break;
				case "Toggle_FastAI":
					_mainMenuPopupUi.SetActiveEx(false);
					new NetDeveloperCmd("Toggle_FastAI").Send(() => { _devOptions.Flags ^= (int)RoomDevOptionFlags.FastAI; refreshDeveloperTopLabel(); });
					break;
				case "Stand":
					_mainMenuPopupUi.SetActiveEx(false);
					new NetDeveloperCmd("Stand").Send(() => {
						if (_mySeatIdx != -1)
						{
							_mySeatIdx = -1;
							_amIPlaying = false;
							_myPlayerUi.SetActiveEx(false);
							_playerUis[0].SetActiveEx(true);
							int idx = _alignedPlayerUis.IndexOf(_myPlayerUi);
							if (idx != -1) _alignedPlayerUis[idx] = _playerUis[0];
							_roomStatus.ClearMySeatManually();
							for (int i = 0; i < 5; i++)
								if (_roomStatus.Seats[i].PlayerUid == 0)
									_alignedPlayerUis[i].SetToEmpty(true);
						}
					});
					break;
				case "LetFirstUserLose":
					_mainMenuPopupUi.SetActiveEx(false);
					new NetDeveloperCmd("LetFirstUserLose").Send(() => { _devOptions.Flags ^= (int)RoomDevOptionFlags.LetFirstUserLose; refreshDeveloperTopLabel(); });
					break;
			}
		}

		/// <summary>
		/// 같은 스테이지의 다른 방으로 이동
		/// </summary>
		void enterNewRoom()
		{
			int stageId = _roomStatus.RoomUid / 10000;
			if(stageId == 0)
			{
				InstantMsgUi.Show("(Not allowed on the test room)");
				return;
			}
			StageDef stageDef = StageCDB.Instance.GetDef(stageId);


			long chipLeft = _roomStatus.GetMyChipLeft();

			// 보유액이 최소 MinBuyIn은 되야 한다.
			long myMoney = PlayerManager.Instance.PlayerStatus.Money;
			if (myMoney < stageDef.MinBuyIn)
			{
				GuiManager.Instance.ShowMsgBox(UiId.GoshopConfirmBoxUi, null).SetResultCb<UiResult>(uiResult =>
				{
					if (uiResult.btId == ButtonId.OK)
					{
						ShopPopupUi.ShowDeferred();
					}
					if (uiResult.btId == ButtonId.Cancel)
					{
						var netExit = new NetExitRoom();
						netExit.Send(() =>
						{
							Close();
						});
					}
					return;
				});
				
				return;
			}

			// 되도록이면 현재 칩 그대로 이동. Min/MaxBuyIn으로 제한.
			long newBuyIn = System.Math.Max(chipLeft, stageDef.MinBuyIn);
			if (newBuyIn > myMoney) // 동기화 오류로 보유금액이 더 적은 경우
				newBuyIn = myMoney;

			if(newBuyIn > stageDef.MaxBuyIn)
				newBuyIn = stageDef.MaxBuyIn;

			//새로운 룰. 보유액이 MaxBuyIn은 되야 한다.
			//long myMoney = PlayerManager.Instance.PlayerStatus.Money;
			//if (myMoney < stageDef.MaxBuyIn)
			//{
			//	ShopPopupUi.ShowDeferred();
			//	return;
			//}

			NetEnterRoom net = new NetEnterRoom(stageId, newBuyIn, true);
			net.Send(() =>
			{
				Close();
				GuiManager.Instance.LoadMainUi(UiId.RoomMainUi, new RoomMainUiParam(stageId, newBuyIn, net.msg.RoomConfig, net.msg.RoomStatus, net.msg.DevOptions), UiPush.Push);
			});
		}

		public void OnClickPracticeMode()
		{
			if(!_isPracticeMode)
			{
				NetBeginPractice net = new NetBeginPractice();
				net.Send(() =>
				{
					_isPracticeMode = true;
					SetRoomStatus(net.msg.RoomStatus);
					updateUiWithRoomStatus(true, true);
					initSeatAndPositions();
					updatePracticeModeUi();
				});
			}

		}

		public void OnClickEndPracticeMode()
		{
			if (_isPracticeMode)
			{
				NetEndPractice net = new NetEndPractice();
				net.Send(() =>
				{
					_isPracticeMode = false;
					SetRoomStatus(net.msg.RoomStatus);
					
					cleanRoom();
					changeState(ClientRoomState.None, _roomStatus.StateTime);
					initSeatAndPositions();
					updatePracticeModeUi();
				});
			}
		}

		void OnClickActionBt()
		{
			if (UISmartButton.current == _raiseBts[0])
			{
				var betSlider = GuiManager.Instance.FindUi(UiId.BettingSliderUi) as BettingSliderUi;
				if(betSlider)
				{
					betSlider.CloseWithMoney();
					return;
				}
				_raiseBts[0].SetText(I18N.Translate("CONFIRM"));

				_raise2xBts[0].SetActiveEx(false);
				_raise4xBts[0].SetActiveEx(false);
				_allInBts[0].SetActiveEx(false);

				var uiParam = new BettingSliderUiParam();
				uiParam.BigBlind = _roomConfig.SBlind * 2;
				uiParam.MinMoney = _bbc.MinBet;
				uiParam.MaxMoney = _bbc.MaxBet;
				uiParam.BetButtonInfos = _bbc.Infoes;

				GuiManager.Instance.LoadChildUi(this, UiId.BettingSliderUi, uiParam).SetResultCb<BettingSliderUiResult>(uiResult =>
				{
					if(uiResult.btId == ButtonId.OK)
					{
						sendMyHandAction(_bbc.actionType, uiResult.Money);
					}
				});
				return;
			}

			//bool hasBet = _roomStatus.BetLevel > 0;
			long minRaise = _roomStatus.MinRaise;
			//--var seats = _roomStatus.Seats;
			//--int hero = _roomStatus.HeroSeat;

			var seat = _roomStatus.Seats[_mySeatIdx];

			long heroChips = seat.Money;
			long commited = seat.CommittedThisRound;
			long callAmount = seat.CallAmount;

			HandActionTypes myAction = HandActionTypes.None;
			long commitChips = 0;
			BetButtonType betBtType = BetButtonType.None;
			int betBtIdx = -1;

			int group; // 0은 액션 버튼들, 1은 예약 버튼들
			for (group = 0; group < 2; group++)
			{
				if (UISmartButton.current == _foldBts[group])
				{
					myAction = HandActionTypes.Fold;
					commitChips = 0;
				}

				if (UISmartButton.current == _checkBts[group])
				{
					if (seat.CallAmount == 0)
					{
						myAction = HandActionTypes.Check;
						commitChips = 0;
					}
					else
					{
						myAction = HandActionTypes.Call;
						commitChips = System.Math.Min(seat.Money, callAmount);
					}
				}


				if (UISmartButton.current == _raiseBts[group] || UISmartButton.current == _raise2xBts[group])
				{
					betBtType = _bbc.Infoes[0].Type;
					betBtIdx = 0;
				}
				if (UISmartButton.current == _raise4xBts[group])
				{
					betBtType = _bbc.Infoes[1].Type;
					betBtIdx = 1;
				}
				if (UISmartButton.current == _allInBts[group])
				{
					betBtType = _bbc.Infoes[2].Type;
					betBtIdx = 2;
				}

				if (betBtType != BetButtonType.None)
				{
					myAction = _bbc.actionType;
					var betBtInfo = _bbc.Infoes.Find(info => info.Type == betBtType);
					if(betBtInfo != null)
						commitChips = betBtInfo.Amount;
					break;
				}
				if (myAction != HandActionTypes.None)
					break;
			}

			if (group == 0)
				sendMyHandAction(myAction, commitChips);
			else if (group == 1)
			{
				if (_match.ReservedActionType == myAction && _match.ReservedBetBtType == betBtType)
					clearReservation(); 
				else
					reserveMyHandAction(myAction, commitChips, _roomStatus.BetLevel, betBtType, betBtIdx);
			}
		}

		void sendMyHandAction(HandActionTypes action, long commitMoney, bool isAutoCommit = false)
		{
			SoundManager.Instance.StopSound(CachedSounds.Play_Timer.Clip);

			_handActionSent = true;
			setActionButtonState(ActionMenuState.None);
			_timerParticlesTransform.SetActiveEx(false);

			// 내 PlayerUi는 응답전에 빠르게 갱신해준다.
			var mySeat = _roomStatus.Seats[_mySeatIdx];
			mySeat.LastAction = (int)action;
			mySeat.CommittedThisRound += commitMoney;
			_alignedPlayerUis[_mySeatIdx].UpdateWith(mySeat);
			bool isAllIn = (mySeat.Money - commitMoney) == 0;
			_alignedPlayerUis[_mySeatIdx].SetLastAction(action, isAllIn, false);
			_alignedPlayerUis[_mySeatIdx].SetMoney(mySeat.Money - commitMoney);

			// 액션 사운드
			bool isBigBet = false;
			if (action == HandActionTypes.Raise)
				isBigBet = true;// commitMoney > _roomStatus.MinRaise + mySeat.CallAmount;
			else
			{
				int div;
				long defBet = calcDefaultBetAmount(out div);
				isBigBet = commitMoney >= defBet;
			}
			playActionSound((int)action, mySeat.Money == commitMoney, isBigBet);

			NetHandAction net = new NetHandAction(_mySeatIdx, action, commitMoney, isAutoCommit);
			net.Send(() =>
			{
				var msg = net.msg;
				if (msg.HistoryInfo != null)
					_historyInfo = msg.HistoryInfo;
				if (!FrApplication.IsLiveMode)
					Debug.Log("<color=white>StartCoroutine(handleSyncHandAction())</color>");
				//StartCoroutine(handleSyncHandAction(msg.ActionType, msg.SeatIdx, msg.RoomStatus));
				handleSyncHandAction(msg.ActionType, msg.SeatIdx, msg.RoomStatus);
			});
		}

		void reserveMyHandAction(HandActionTypes action, long commitMoney, int betLv, BetButtonType betBtType, int betBtIdx)
		{
			_match.ReservedActionType = action;
			_match.ReservedMoney = commitMoney;
			_match.ReservedBetLv = betLv;
			_match.ReservedBetBtType = betBtType;
			_match.ReservedBetBtIdx = betBtIdx;
			refreshReservationIndicator();
		}

		void startShowMatchingBoardCards(HandRankType rankType, CardId[] resultCards)
		{
			_commCardsController.StartShowResultCards(resultCards);
		}

		List<Tweener> _winnerTWeeners = new List<Tweener>();

		void startChipFlyToWinner(int seatNo, long winChips)
		{
			FrUtil.SafeKill(_winnerTWeeners);

			// float(유효숫자 약 7자리)로 넘기면 약 1,677만 초과 금액이 반올림되어 표시되므로 double로 넘긴다.
			var nt = NumberTween.Start((double)_roomStatus.TotalPot, (double)(_roomStatus.TotalPot - winChips));
			nt.onUpdate = (ev) =>
			{
				_totalPot.text = "$" + ((long)ev.number).ToMoneyStringKMBT(_baseChips);
			};
			nt.onComplete = (ev) =>
			{
				_roomStatus.TotalPot -= winChips;
			};
			_winnerTWeeners.Add(nt.tweener);

			nt = NumberTween.Start((double)(_roomStatus.Seats[seatNo].Money - winChips), (double)_roomStatus.Seats[seatNo].Money);
			nt.onUpdate = (ev) =>
			{
				_alignedPlayerUis[seatNo]._remainMoney.text = "$" + ((long)ev.number).ToMoneyStringKMBT(_baseChips);
			};
			_winnerTWeeners.Add(nt.tweener);

			startPayChipsAnim(seatNo);
		}

		void refreshPotUis()
		{
			// Pot
			if (_roomStatus.PrevTotalPot == 0)
			{
				_totalPot.SetActiveEx(false);
				_potDetail.SetActiveEx(false);
			}
			else
			{
				_totalPot.SetActiveEx(true);
				_potDetail.SetActiveEx(true);
				string totalPotText = "$" + _roomStatus.PrevTotalPot.ToMoneyStringKMBT(_baseChips);
				if (_totalPot.text != totalPotText)
				{
					_totalPot.text = totalPotText;
					foreach(var icon in _totalPotChipIcons)
						icon.GetComponentsInChildren<UITweener>().ForEach(t => { t.ResetToBeginning(); t.PlayForward(); });
				}

				// 팟별 상세는 사이드팟이 있을 때만 보인다(팟이 하나면 총 팟과 같은 값이라 중복). 0원 팟은 뺀다.
				StringBuilder sb = new StringBuilder();
				int potCount = 0;
				foreach (var pot in _roomStatus.Pots)
				{
					if (pot <= 0)
						continue;
					potCount++;
					sb.Append("$");
					sb.Append(pot.ToMoneyStringKMBT(_baseChips));
					sb.Append(" ");
				}
				_potDetail.SetActiveEx(potCount > 1);
				_potDetail.text = sb.ToString();
			}
		}
		
		void showErrorAndExitRoom(string error)
		{
			MsgBoxUi.Show(null, error).SetResultCb<UiResult>((uiResult) =>
			{
				var net = new NetExitRoom();
				net.Send(() =>
				{
					Close();
				});
			});
		}

		protected override bool OnEscapeKey()
		{
			if(_mainMenuPopupUi.activeInHierarchy)
			{
				_mainMenuPopupUi.SetActiveEx(false);
				return true;
			}
			if (_chatMenuPopupUi.gameObject.activeInHierarchy)
			{
				_chatMenuPopupUi.SetActiveEx(false);
				return true;
			}
			return base.OnEscapeKey();
		}

		protected override void OnRefresh(int flags)
		{
			var playerStatus = PlayerManager.Instance.PlayerStatus;
			
			_playerLv.text = "Lv. " + playerStatus.Lv.ToString();
			_playerExp.value = (float)playerStatus.Exp / LevelCDB.Instance.GetDef(playerStatus.Lv).Exp;// playerStatus.Exp.ToString();
		}

		void setMyPlayerNotice(string msg)
		{
			_myPlayerNotice.text = msg;
			_myPlayerNotice.SetActiveEx(!string.IsNullOrEmpty(msg));
		}

		// 클라 검증을 엄격하게(예외로) 처리하는 개발 단계인가.
		// 서비스 단계가 심사(Submission) 이전이거나 개발자 옵션이 켜져 있으면 개발 단계로 본다(CDB.cs, NetUtil.cs의 단계 판별 방식과 같은 기준).
		static bool isStrictClientVerify()
		{
			return FrontInfo.ServiceStage < ServiceStages.Submission || FrontInfo.DevOptionEnabled;
		}

		// 클라 검증 실패 보고. 개발 단계에서는 기존처럼 예외를 던져 바로 알 수 있게 하고,
		// 라이브에서는 예외 팝업·연출 중단 없이 경고 로그만 남긴다(표시·판정은 서버 값을 따른다).
		// TODO: 원격 오류 리포트 수단이 정해지면 라이브 경고도 함께 보낸다.
		void reportVerifyFailure(string msg)
		{
			if (isStrictClientVerify())
				ExceptionUtil.Throw("{0}", msg);
			else
				FrDebug.Warning("[RoomVerify] " + msg);
		}

		void completeStateTweeners()
		{
			int counter = 0;
			while (_tweeners.Exists(t => !t.destroyed && !t.isComplete))
			{
				for (int i = _tweeners.Count - 1; i >= 0; --i)
				{
					var tweener = _tweeners[i];
					if (!tweener.destroyed && !tweener.isComplete)
					{
						//HOTween.Complete(tweener);
						tweener.GoToAndPlay(tweener.position + 1);
						if (!FrApplication.IsLiveMode)
							Debug.Log($"<color=red>Force Complete Tweener : {tweener.target.ToString()}</color>");
						counter++;
					}
				}
			}
			
			if (counter > 0 && !FrApplication.IsLiveMode)
				Debug.Log($"<color=white>Total Force Completed Tweeners : {counter}</color>");
		}

		void refreshDeveloperTopLabel()
		{
			_developerTopLabel.text = "(";
			_developerTopLabel.text += $"RoomUID:{_roomStatus.RoomUid}";
			if (_devOptions.Flags.HasFlag(RoomDevOptionFlags.IgnoreActionTimeout))
				_developerTopLabel.text += ", ActionTimeoutOff";
			if (_devOptions.Flags.HasFlag(RoomDevOptionFlags.FastAI))
				_developerTopLabel.text += ", FastAI";
			if (_devOptions.Flags.HasFlag(RoomDevOptionFlags.LetFirstUserLose))
				_developerTopLabel.text += ", FirstUsrLose";
			_developerTopLabel.text += ")";
		}

		public void setActionButtonState(ActionMenuState state)
		{
			if(_actionMenuState == state)
				return;
			if (_actionMenuState == ActionMenuState.ActionActive)
				showActionButtons(false);
			if (_actionMenuState == ActionMenuState.ReserveActive)
				showReserveButtons(false);

			var betSlider = GuiManager.Instance.FindUi(UiId.BettingSliderUi);
			if (betSlider)
				betSlider.Close();

			_actionMenuState = state;

			if (state == ActionMenuState.ActionActive)
				showActionButtons(true);
			else if (state == ActionMenuState.ReserveActive)
				showReserveButtons(true);

			if (_actionMenuState != ActionMenuState.ReserveActive)
				clearReservation();
			else
				refreshReservationIndicator();
		}

		void showReserveButtons(bool show)
		{
			showSomeActionButtons(_reserveButtonsRoot, show);
		}

		void showActionButtons(bool show)
		{
			showSomeActionButtons(_actionButtonsRoot, show);
		}

		void showSomeActionButtons(GameObject root, bool show)
		{
			if (show)
			{
				root.GetComponentsInChildren<UISmartButton>(true).ForEach(bt => bt.enabled = true);
				root.SetActiveEx(true);
				var tween = root.GetComponent<TweenAlpha>();
				tween.onFinished.Clear();
				root.GetComponentsInChildren<UITweener>().ForEach(tw => tw.PlayForward());
			}
			else
			{
				root.GetComponentsInChildren<UISmartButton>(true).ForEach(bt => bt.enabled = false);
				var tween = root.GetComponent<TweenAlpha>();
				tween.onFinished.Clear();
				tween.onFinished.Add(new EventDelegate(() => { if(!show) root.SetActiveEx(false); }));
				tween.PlayReverse();
			}
		}

		void clearReservation()
		{
			if (_match.ReservedActionType != HandActionTypes.None)
			{
				_match.ReservedMoney = 0;
				_match.ReservedActionType = HandActionTypes.None;
				_match.ReservedBetLv = 0;
				_match.ReservedBetBtType = BetButtonType.None;
				_match.ReservedBetBtIdx = -1;
				refreshReservationIndicator();
			}
		}

		void refreshReservationIndicator()
		{
			HandActionTypes type = _match.ReservedActionType;
			bool isFold = type == HandActionTypes.Fold;
			bool isCC = type == HandActionTypes.Call || type == HandActionTypes.Check;
			bool isRB = type == HandActionTypes.Raise || type == HandActionTypes.Bet;
			//BetButtonType betBtType = _match.ReservedBetBtType;

			_resIndFold.SetActiveEx(isFold);
			_resIndCheck.SetActiveEx(isCC);
			_resIndRaise.SetActiveEx(isRB);

			var settings = ViewSettings.Instance.Common;
			_foldBts[1].GetComponent<UIWidget>().color = isFold ? settings.ReserveBtFoldColor : settings.ReserveBtDefaultColor;
			_checkBts[1].GetComponent<UIWidget>().color = isCC ? settings.ReserveBtCallColor : settings.ReserveBtDefaultColor;
			_raiseBts[1].GetComponent<UIWidget>().color = isRB ? settings.ReserveBtBetColor : settings.ReserveBtDefaultColor;
			_raise2xBts[1].GetComponent<UIWidget>().color = (isRB && _match.ReservedBetBtIdx ==  0) ? settings.ReserveBtBetColor : settings.ReserveBtDefaultColor;
			_raise4xBts[1].GetComponent<UIWidget>().color = (isRB && _match.ReservedBetBtIdx ==	1) ? settings.ReserveBtBetColor : settings.ReserveBtDefaultColor;
			_allInBts[1].GetComponent<UIWidget>().color = (isRB && _match.ReservedBetBtIdx == 2) ? settings.ReserveBtBetColor : settings.ReserveBtDefaultColor;
		}

		KeyValuePair<int, int> onGetPrevNextPlayerId(int curPosition, bool isPrev)
		{
			for (int i = curPosition+1; i < _roomStatus.Seats.Count; i++)
			{
				var playerId = _roomStatus.Seats[i].PlayerUid;
				if (playerId != 0)
					return new KeyValuePair<int,int>(i, playerId > 0 ? playerId: _myPlayerUid);
			}
			for (int i = 0; i < curPosition; i++)
			{
				var playerId = _roomStatus.Seats[i].PlayerUid;
				if (playerId != 0)
					return new KeyValuePair<int, int>(i, playerId > 0 ? playerId : _myPlayerUid);
			}
			return new KeyValuePair<int, int>(curPosition, _myPlayerUid);
		}

		void onClickAvartar(int seatIdx, bool isMySeat)
		{
			if (seatIdx == -1)
			{
				if(isMySeat)
				{
					if (_mySeatIdx == -1)
						trySit();
				}
				else
				{

				}
			}
			else
			{
				var seat = _roomStatus.Seats[seatIdx];

				if (isMySeat)
				{
					// 자리에서 쫓겨나기전 칩구매 기회. 
					if (_clientRoomState == ClientRoomState.WaitBuyIn && seat.Money < _roomConfig.SBlind * 2)
					{
						coseAllUtilPopup();
						tryBuyInOrShop(false);
						return;
					}
				}
				
				if (GuiManager.Instance.FindUi(UiId.UserInfoRoomPopupUi))
					return;

				// AI는 띄울게 없으니 내 정보를 띄워준다.
				int uid = seat.PlayerUid > 0 ? seat.PlayerUid : PlayerManager.Instance.PlayerStatus.Uid;

				ViewHelper.ShowRoomUserPopupUiDefered(seatIdx, uid, onGetPrevNextPlayerId);
			}
		}

		void coseAllUtilPopup()
		{
			GuiManager.Instance.FindUi(UiId.HandRankPopupUi)?.Close();
			GuiManager.Instance.FindUi(UiId.UserInfoRoomPopupUi)?.Close();
			_mainMenuPopupUi.SetActiveEx(false);
			//_chatMenuPopupUi.SetActiveEx(false);
		}

		void trySit()
		{
			tryBuyInOrShop(true);

			//NetRoomSit net = new NetRoomSit();
			//net.Send(() =>
			//{
			//	_roomStatus.SetMyChipManually
			//});
		}

		bool HaveMySeat()
		{
			return _mySeatIdx != -1;
		}

		void SetRoomStatus(RoomStatus roomStatus)
		{
			int prevMySeatIdx = _roomStatus.GetMySeatIdx();
			_roomStatus = roomStatus;
			_mySeatIdx = _roomStatus.GetMySeatIdx();

			if (_mySeatIdx != -1)
				_firstEmptySeat = -1;

			if (_mySeatIdx == -1)
				checkMyAlignedSeatChanged();

			if (prevMySeatIdx == -1 && _mySeatIdx != -1)
			{
				//SoundManager.Instance.PlaySoundClip(CachedSounds.Play_TableIn.Clip);
				RoomEvent.OnRoomEventISit();
			}
			else if (prevMySeatIdx != -1 && _mySeatIdx == -1)
			{
				//SoundManager.Instance.PlaySoundClip(CachedSounds.Play_TableOut.Clip);
				RoomEvent.OnRoomEventIStand();
			}

			// 연습모드시 패배한 BOT은 교체되는데 이를 위해 portrait가 변경되었는지 체크.
			foreach (var seat in _roomStatus.Seats)
			{
				var playerUi = _alignedPlayerUis[seat.SeatIdx];
				if (playerUi != null && seat.PortraitEx != 0 && seat.PortraitEx != playerUi.PortraitEx)
				{
					playerUi.ChangePortrait(seat.PortraitEx);
					playerUi.StartPortraitTurningAnim();
				}
			}
		}

		void checkMyAlignedSeatChanged()
		{
			// 배치 기준 자리(내가 앉았으면 -1, 아니면 첫 빈자리)가 실제로 바뀐 경우에만 연출을 정리하고 재배치한다.
			// (예전에는 내 자리가 없을 때 RoomStatus 갱신마다 트윈 강제완료 + 상태 코루틴 중단이 일어나 관전 중 승자 연출이 끊겼다)
			// initSeatAndPositions()에서 _firstEmptySeat를 같은 기준으로 저장한다.
			int firstEmptySeat = (_mySeatIdx != -1) ? -1 : _roomStatus.Seats.FindIndex(seat => seat.PlayerUid == 0);
			if (_mySeatIdx == -1 && firstEmptySeat == -1)
				firstEmptySeat = NoEmptySeatWhileStanding;
			if (_firstEmptySeat == firstEmptySeat)
				return;

			completeStateTweeners();
			if (_currStateCoroutine != null)
			{
				StopCoroutine(_currStateCoroutine);
				_currStateCoroutine = null;
			}

			// 중단된 승자 연출이 남긴 파티클·승자 프레임 정리(재배치 후 다른 PlayerUi에 남지 않도록)
			FrUtil.SafeKill(_winnerTWeeners);
			_winnerParticles.gameObject.SetActive(false);
			foreach (var ui in _allPlayerUis)
				ui.ShowWinnerFrame(false, HandRankType.None, false);

			initSeatAndPositions();
		}

		RoomBuyInProcess _roomBuyInProcess;

		void tryBuyInOrShop(bool isSitting)
		{
			_roomBuyInProcess = new RoomBuyInProcess();
			_roomBuyInProcess.TryBuyInOrShop(_uiParam.StageId, isSitting, (buyInAmount, isAutoBuyIn, seatIdx) =>
			{
				// 바이인 성공 (강퇴당한 경우엔 UI가 이미 닫혔다는 점 주의)
				if (buyInAmount >= _roomConfig.SBlind * 2 && _uiState == UiState.Inited)
				{
					if (isSitting)
					{
						_roomStatus.SetMySeatManually(seatIdx, buyInAmount);
						_mySeatIdx = seatIdx;
						checkMyAlignedSeatChanged();
						_myPlayerUi.UpdateWith(_roomStatus.Seats[seatIdx]);
					}
					else
					{
						_roomStatus.SetMyChipManually(buyInAmount);

						if (_roomStatus.GetMySeatIdx() != -1)
							_myPlayerUi.SetMoney(buyInAmount);
					}
				}
			});
		}

		bool HaveSit()
		{
			return _mySeatIdx != -1;
		}
		bool IsMatchPlaying()
		{
			return _roomStatus.IsPlayingState();
		}
		RoomConfig GetRoomConfig()
		{
			return _roomConfig;
		}

		void playActionSound(int actionType, bool isAllIn, bool isBigBet = false)
		{
			switch((HandActionTypes)actionType)
			{
				case HandActionTypes.Call:
					SoundManager.Instance.PlaySoundClip(CachedSounds.Bet_Bet.Clip);
					break;
				case HandActionTypes.Bet:
				case HandActionTypes.Raise:
					SoundManager.Instance.PlaySoundClip(isAllIn ? CachedSounds.Bet_Allin.Clip : isBigBet ? CachedSounds.Bet_Bet02.Clip : CachedSounds.Bet_Bet.Clip);
						break;
				case HandActionTypes.Check:
					SoundManager.Instance.PlaySoundClip(CachedSounds.Bet_Check.Clip);
						break;
				case HandActionTypes.Fold:
					SoundManager.Instance.PlaySoundClip(CachedSounds.Bet_Fold.Clip);
					break;
			}
		}

		void tryActivateShowHandsBt()
		{
			if (_amIPlaying && _roomStatus.Seats[_mySeatIdx].HasFold && _roomStatus.RoomState >= (int)SvRoomStates.WinnerShow && !_hasSentShowHands)
			{
				_showHandsBt.Show(true);
			}
		}

		public Transform GetMyPortraitPos()
		{
			return _myPlayerUi.PortraitRoot.transform;
		}

		void updatePracticeModeUi()
		{
			bool onlyMe = _roomStatus.OnlyMeIsSitting();

			_beginPracticeBt.SetActiveEx(onlyMe && _roomStatus.RoomState == (int)SvRoomStates.None);
			_endPracticeBt.SetActiveEx(_isPracticeMode);
		}

		void endPracticeMode()
		{
			if (_isPracticeMode)
			{
				_isPracticeMode = false;
				initSeatAndPositions();
				setMyPlayerNotice(I18N.Translate(LC.PLEASE_WAIT_FOR_THE_NEXT_HAND));
				
				updatePracticeModeUi();
				InstantMsgUi.Show(I18N.Translate(LC.PRACTICE_MODE_HAS_ENDED));
			}
		}
	}

	public class RoomMainUiParam : UiParam
	{
		public int StageId;
		public long MyBuyIn;
		public RoomConfig RoomConfig;
		public RoomStatus RoomStatus;
		public RoomDevOptions RoomDevOptions;

		//public HandPreset Preset;

		public RoomMainUiParam(int stageId, long myBuyIn, RoomConfig roomConfig, RoomStatus roomStatus, RoomDevOptions roomDevOptions)
		{
			this.MyBuyIn = myBuyIn;
			this.StageId = stageId;
			this.RoomConfig = roomConfig;
			this.RoomStatus = roomStatus;
			this.RoomDevOptions = roomDevOptions;
		}
	}
}