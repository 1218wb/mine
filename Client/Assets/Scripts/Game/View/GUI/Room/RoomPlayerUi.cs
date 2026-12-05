using Game.Entity;
using HoldemLogic;
using Holoville.HOTween;
using Protocol.Entities;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace Game.View.GUI
{
	public enum PlayerPositionType
	{
		Dealer,
		SB,
		BB,

	}

	public class RoomPlayerUi : MonoBehaviour
	{
		public CardUi[] _cardUis;
		public UILabel _playerName;
		public UILabel _remainMoney;
		public UILabel _lastAction;
		public UIWidget _lastActionBack;
		public UILabel _betMoney;
		//public UILabel _handType;
		public GameObject _SitNavigator;
		public UISprite _timer;
		public UISprite _timer1;
		public UITexture _avartar;
		public GameObject _dealerIcon;
		public SmallCardUi[] _smallCards;
		public Transform _winnerEffectRoot;
		public UIWidget _winnerFrame;
		public UILabel _finalHandRank;
		public UISprite _chipIcon;
		public UILabel _stateDebug;
		public ShowHandsUi _showHandsUi;

		public UIWidget[] OuterMyPlayerLvWidgets { get; set; }

		TweenScale _lastActionLabelShowTween;
		TweenScale _lastActionLabelHideTween;

		public void SetLastActionLabelTweens(TweenScale show, TweenScale hide)
		{
			_lastActionLabelShowTween = _lastAction.gameObject.AddComponent<TweenScale>();
			_lastActionLabelShowTween.enabled = false;
			copyScaleTween(_lastActionLabelShowTween, show);

			_lastActionLabelHideTween = _lastAction.gameObject.AddComponent<TweenScale>();
			_lastActionLabelHideTween.enabled = false;
			copyScaleTween(_lastActionLabelHideTween, hide);
			_lastActionLabelHideTween.onFinished.Add(new EventDelegate(delegate ()
			{
				_lastAction.SetActiveEx(false);
			}));
		}

		void copyScaleTween(TweenScale to, TweenScale from)
		{
			to.from = from.from;
			to.to = from.to;
			to.animationCurve = from.animationCurve;
			to.delay = from.delay;
			to.duration = from.duration;
			to.resetOnEnable = from.resetOnEnable;
		}

		//public PortraitTextureManager _ptMgr { get; set; }
		enum State
		{
			Empty,
			Sit,
			Playing,
			Fold,
			ReBuy,
			Stand,
		}
		//enum EmptyState
		//{
		//	None,
		//	Default,
		//	BuyIn,
		//}
		State _state;
		//EmptyState _emptyState;

		int _playerUid = int.MinValue;
		int _seatIdx = -1;
		int _seatIdx2 = 0;
		long _oldBetMoney;
		List<Tweener> _tweeners = new List<Tweener>();
		PortraitTurningAnim _portraitAnim = new PortraitTurningAnim();

		// 디버깅용
		public int Index { set; get; }
		public bool IsMySeat { set; get; }
		public long BaseChips { get; set; } = 1;
		public Transform PortraitRoot { get; private set; }
		public long PortraitEx { get; private set; }
		private void Awake()
		{
			_FixCardDepth();
			_lastAction.text = string.Empty;
			_remainMoney.text = string.Empty;
			SetBetMoney(0);
			_winnerFrame.SetActiveEx(false);
			onEnterState_Empty();
			_portraitAnim.Setup(_avartar.transform.parent);
			_playerName.text = string.Empty;
			PortraitRoot = _avartar.transform.parent;
			SetTimer(0);
			OnDevOptionChanged();
			GameEvents.OnDevOptionChanged += OnDevOptionChanged;
		}

		private void OnDestroy()
		{
			GameEvents.OnDevOptionChanged -= OnDevOptionChanged;
			FrUtil.SafeKill(_tweeners);
			_portraitAnim.Destroy();
		}

		void OnDevOptionChanged()
		{
			_stateDebug.SetActiveEx(FrontInfo.DevOptionEnabled);
		}

		[ContextMenu("Fix CardUi Depth")]
		void _FixCardDepth()
		{
			UIWidget[] widgets0 = _cardUis[0].GetComponentsInChildren<UIWidget>(true);
			UIWidget[] widgets1 = _cardUis[1].GetComponentsInChildren<UIWidget>(true);
			for (int i = 0; i < widgets0.Length; i++)
				widgets1[i].depth = widgets0[i].depth + 100;

		}

		static int IndexToDebug = 0;
		static bool OnlyMySeatDebug = true;

		void changeState(State newState)
		{
			if (_state == newState)
			{
				if((OnlyMySeatDebug && IsMySeat) || (!OnlyMySeatDebug && IndexToDebug == Index))
					FrDebug.Warning($"[RoomPlayerUi][{Index}][{IsMySeat}] Same state change {_state} => {newState}");
				return;
			}

			if ((OnlyMySeatDebug && IsMySeat) || (!OnlyMySeatDebug && IndexToDebug == Index))
				FrDebug.Log($"<color=white>[RoomPlayerUi][{Index}][{IsMySeat}] ChangeState {_state} => {newState}</color>");

			
			switch (_state)
			{
				case State.ReBuy:
					onExitState_ReBuy();
					break;
				case State.Empty:
					onExitState_Empty();
					break;
				case State.Sit:
					onExitState_Sit();
					break;
				case State.Fold:
					onExitState_Fold();
					break;
				case State.Playing:
					onExitState_Playing();
					break;
				case State.Stand:
					onExitState_Stand();
					break;
				default:
					break;
			}

			_state = newState;
			switch (_state)
			{
				case State.ReBuy:
					onEnterState_ReBuy();
					break;
				case State.Empty:
					onEnterState_Empty();
					break;
				case State.Sit:
					onEnterState_Sit();
					break;
				case State.Fold:
					onEnterState_Fold();
					break;

				case State.Playing:
					onEnterState_Playing();
					break;
				case State.Stand:
					onEnterState_Stand();
					break;
				default:
					break;
			}

			RefreshStateDebugText();

		}

		void onEnterState_Empty()
		{
			transform.Find("BackFrame").SetActiveEx(false);
			SetBetMoney(0);
			_remainMoney.SetActiveEx(false);
			_smallCards[0].SetActiveEx(false);
			_smallCards[1].SetActiveEx(false);
			_cardUis[0].SetActiveEx(false);
			_cardUis[1].SetActiveEx(false);
			_playerName.text = string.Empty;

			HideLastAction();
			
			//if (!RoomEvent.HaveSit())
			//	_SitNavigator.SetActiveEx(true);
		}
		void onExitState_Empty()
		{
			transform.Find("BackFrame").SetActiveEx(true);
			//_betMoney.SetActiveEx(true);
			_remainMoney.SetActiveEx(true);
			_SitNavigator.SetActiveEx(false);
		}

		void onEnterState_ReBuy()
		{
			_SitNavigator.SetActiveEx(true);
			_avartar.color = Color.gray;
		}
		void onExitState_ReBuy()
		{
			_SitNavigator.SetActiveEx(false);
			_avartar.color = Color.white;
		}

		void onEnterState_Sit()
		{
			//_SitNavigator.SetActiveEx(true);
			_betMoney.SetActiveEx(false);
			if(RoomEvent.IsMatchPlaying())
				SetDark(true);
		}
		void onExitState_Sit()
		{
			//_SitNavigator.SetActiveEx(false);
			SetDark(false);
		}

		void onEnterState_Fold()
		{
			//_betMoney.SetActiveEx(true);
			SetDark(true);
		}
		void onExitState_Fold()
		{
			SetDark(false);
		}

		void onEnterState_Playing()
		{
			_smallCards[0].SetActiveEx(true);
			_smallCards[1].SetActiveEx(true);
		}

		void onExitState_Playing()
		{
			_smallCards[0].SetActiveEx(false);
			_smallCards[1].SetActiveEx(false);
		}

		void onEnterState_Stand()
		{
			_SitNavigator.SetActiveEx(true);
			_avartar.color = Color.gray;
		}

		void onExitState_Stand()
		{
			_SitNavigator.SetActiveEx(false);
			_avartar.color = Color.white;
		}

		public void SetToEmpty(bool showSitNavi)
		{
			changeState(State.Empty);
			_SitNavigator.SetActiveEx(showSitNavi);
		}

		public void SetBetMoney(long money)
		{
			bool raised = _oldBetMoney < money;
			_oldBetMoney = money;

			_betMoney.SetActiveEx(money != 0);
			_betMoney.text = "$" + money.ToMoneyStringKMBT(BaseChips);
			if(raised)
				PlayBetChipTween();
			
		}

		public void PlayBetChipTween()
		{ 
			_chipIcon.GetComponentsInChildren<UITweener>().ForEach(t => { t.ResetToBeginning(); t.PlayForward(); });
		}

		public void ShowDealerIcon(bool show)
		{
			_dealerIcon.SetActive(show);
		}

		//public void SetPortrait(int playerUid, bool isMe)
		//{
		//	if (_playerUid == playerUid)
		//		return;
		//	_playerUid = playerUid;
		//	FrDebug.Log($"SetPortrait {_playerUid} => {playerUid}", LogColorTag.Red);

		//	string portraitName = "GUI/Avartars/Avartar_Empty";
		//	if (_playerUid != 0)
		//		portraitName = isMe ? "GUI/Avartars/Avartar_Dummy" : "GUI/Avartars/Avartar_DummyOther";
		//	_avatar.Load(portraitName);
		//}

		public void SetAsyncLoadedPortrait(Texture2D tex)
		{
			_avartar.mainTexture = tex;
		}

		public void ChangePortrait(long portraitEx)
		{
			var tex = PortraitTextureCache.Instance.LoadPortraitAsync(portraitEx, true);
			_avartar.mainTexture = tex;
		}

		public void UpdateWith(Protocol.Entities.Seat seat, bool instant = false)
		{
			_seatIdx2 = seat.SeatIdx;
			this.PortraitEx = seat.PortraitEx;

			if (seat.PlayerUid == 0)
			{
				Texture2D tex = null;
				if (IsMySeat)
				{
					long portraitEx = PlayerManager.Instance.PlayerProfile.PortraitNo;
					if (portraitEx == 0)
						portraitEx = PlayerManager.Instance.PlayerProfile.FbUserId;
					tex = PortraitTextureCache.Instance.LoadPortraitAsync(portraitEx, true);
				}
				else
				{
					tex = FrResources.Instance.Load("Images/Common/Avartar_Empty", typeof(Texture2D)) as Texture2D;
				}
				_avartar.mainTexture = tex;

				_playerUid = 0;
				_seatIdx = -1;
				if(IsMySeat)
					_SitNavigator.SetActiveEx(true);
			}
			else
			{
				_seatIdx = seat.SeatIdx;

				if (_playerUid != seat.PlayerUid)
				{
					_playerUid = seat.PlayerUid;
					
					//if (_playerUid < 0)
					//{
					//	Texture2D tex = FrResources.Instance.Load("Images/Avartar_Ai/Ai Avartar " + (-_playerUid), typeof(Texture2D)) as Texture2D;
					//	_avartar.SetSourceTexture(tex);
					//}
					//else
					{
						if (_playerUid == PlayerManager.Instance.PlayerStatus.Uid)
						{
							long portraitEx = PlayerManager.Instance.PlayerProfile.PortraitNo;
							if (portraitEx == 0)
								portraitEx = PlayerManager.Instance.PlayerProfile.FbUserId;
							var tex = PortraitTextureCache.Instance.LoadPortraitAsync(portraitEx, true);
							_avartar.mainTexture = tex;
						}
						else
						{
							var tex = PortraitTextureCache.Instance.LoadPortraitAsync(seat.PortraitEx, true);
							_avartar.mainTexture = tex;
						}
					}
				}
			}
			//SetPortrait(seat.PlayerUid, this.Index == 0);

			if (seat.PlayerUid == 0)
			{
				if (IsMySeat)
				{
					changeState(State.Stand);
				}
				else
				{
					changeState(State.Empty);
				}
					
				return;
			}

			_playerName.text = seat.Nickname;

			SetMoney(seat.Money);

			if (seat.HasFold)
			{
				changeState(State.Fold);

				// 방금 폴드를 했으면 LastAction 레이블은 출력해 준다.
				if (seat.LastAction == (int)HandActionTypes.Fold)
				{
					if(instant)
						SetLastAction(HandActionTypes.Fold, false, instant);
					SetBetMoney(0);
				}
			}
			else if (seat.IsWorker)
			{
				changeState(State.Playing);
				if(instant)
					SetLastAction((HandActionTypes)seat.LastAction, seat.Money == 0, instant);
				SetBetMoney(seat.CommittedThisRound);
			}
			else
			{
				changeState(State.Sit);
			}
			RefreshStateDebugText();
		}

		enum LastActionTweenState
		{
			Hide,
			Hiding,
			Show,
			Showing,
		}
		LastActionTweenState _lastActionTweenState = LastActionTweenState.Hide;

		public void SetLastAction(HandActionTypes actionType, bool isAllIn, bool instant)
		{
			if (instant)
			{
				_lastAction.gameObject.SetActive(actionType != HandActionTypes.None);
				_lastActionTweenState = (actionType != HandActionTypes.None) ? LastActionTweenState.Show : LastActionTweenState.Hide;
			}
			else
			{
				if (actionType != HandActionTypes.None)
				{
					if (_lastActionTweenState == LastActionTweenState.Hide)
					{
						_lastActionTweenState = LastActionTweenState.Show;
						_lastActionLabelHideTween.enabled = false;
						_lastAction.gameObject.SetActive(true);
						_lastActionLabelShowTween.ResetToBeginning();
						_lastActionLabelShowTween.PlayForward();
						//Debug.Log($"<color=white>SetLastActoin[{Index}]</color>");
					}
				}
				else
				{
					
					if (_lastActionTweenState == LastActionTweenState.Show)
					{
						_lastActionTweenState = LastActionTweenState.Hide;
						//_lastActionLabelShowTween.enabled = false;
						//Debug.Log($"<color=white>SetLastActoin - none[{Index}]</color>");
						_lastActionLabelHideTween.ResetToBeginning();
						_lastActionLabelHideTween.PlayForward();
					}
				}
			}

			//SetDark(actionType == HandActionTypes.Fold);

			switch (actionType)
			{
				case HandActionTypes.PostSmallBlind:
					_lastActionBack.color = new Color(0.8f, 0.8f, 0.8f);
					_lastAction.text = "S.BLIND";
					_lastAction.color = Color.black;
					break;
				case HandActionTypes.PostBigBlind:
					_lastActionBack.color = new Color(0.8f, 0.8f, 0.8f);
					_lastAction.text = "B.BLIND";
					_lastAction.color = Color.black;
					break;
				case HandActionTypes.Call:
					_lastActionBack.color = new Color(0.2f, 1, 0.2f);
					_lastAction.text = "CALL";
					_lastAction.color = Color.black;
					break;
				case HandActionTypes.Check:
					_lastActionBack.color = new Color(0.2f, 1, 0.2f);
					_lastAction.text = "CHECK";
					_lastAction.color = Color.black;
					break;
				case HandActionTypes.Bet:
					_lastActionBack.color = new Color(1, 1, 0.2f);
					_lastAction.text = "BET";
					_lastAction.color = Color.black;
					break;
				case HandActionTypes.Raise:
					_lastActionBack.color = new Color(1, 1, 0.2f);
					_lastAction.text = "RAISE";
					_lastAction.color = Color.black;
					break;
				case HandActionTypes.Fold:
					_lastActionBack.color = new Color(0.5f, 0.5f, 0.5f);
					_lastAction.text = "FOLD";
					_lastAction.color = Color.black;
					break;
				case HandActionTypes.None:

					break;
				default:
					_lastActionBack.color = Color.white;
					_lastAction.text = actionType.ToString();
					_lastAction.color = Color.black;
					break;
			}

			if (actionType != HandActionTypes.Fold && isAllIn) // 유저퇴장으로 Fold처리되는 경우엔 제외
			{
				_lastActionBack.color = new Color(1, 0.5f, 0.2f);
				_lastAction.color = Color.yellow;
				_lastAction.text = "ALL IN";
			}
			//SetBetMoney(betMoney);
			//if (_state != State.Fold)
			//{
			//	_betMoney.gameObject.SetActive(betMoney > 0);
			//	_betMoney.text = betMoney.ToString();
			//}
		}
		public void HideLastAction()
		{
			//Debug.Log($"<color=white>HideLastAction[{Index}]</color>");

			if (_lastActionLabelHideTween)
			{
				if (_lastActionTweenState == LastActionTweenState.Show)
				{
					_lastActionTweenState = LastActionTweenState.Hide;
					_lastActionLabelHideTween.ResetToBeginning();
					_lastActionLabelHideTween.PlayForward();
				}
			}
			else
			{
				_lastAction.SetActiveEx(false);
			}
		}

		public void SetMoney(long money)
		{
			_remainMoney.text = "$" + money.ToMoneyStringKMBT(BaseChips);
		}

		public void SetDark(bool dark)
		{
			//if ((_state == State.Fold) == state)
			//	return;

			//_state = state ? State.Fold : State.Empty;

			//_smallCards[0].gameObject.SetActive(!state);
			//_smallCards[1].gameObject.SetActive(!state);
			//_betMoney.gameObject.SetActive(!state);
			Color color = dark ? new Color(0.5f, 0.5f, 0.5f) : Color.white;

			_avartar.transform.parent.Find("Frame").GetComponent<UIWidget>().color = color;
			_playerName.color = color;
			_remainMoney.color = color;
			_avartar.color = color;

			// 내 UI 전용.
			if(OuterMyPlayerLvWidgets != null)
				foreach (var w in OuterMyPlayerLvWidgets)
					w.color = color;
		}

		//public void SetWinner(string text)
		//{
		//	if (text == string.Empty)
		//		_winner.gameObject.SetActive(false);
		//	else
		//	{
		//		_winner.gameObject.SetActive(true);
		//		_winner.text = text;
		//	}
		//}

		public void ShowWinnerFrame(bool isShow, HandRankType handRank, bool instant)
		{
			if (_winnerFrame == null) // '나'는 없음
				return;

			bool hasHandRank = handRank != HandRankType.None;

			if(_finalHandRank)
				_finalHandRank.text = (isShow && hasHandRank) ? I18N.Translate($"HANDRANK_{(int)handRank + 1}") : string.Empty;

			if (instant)
			{
				_winnerFrame.SetActiveEx(isShow && hasHandRank);
				_winnerFrame.transform.localScale = (isShow && hasHandRank) ? Vector3.one : Vector3.zero;
				return;
			}

			if (isShow)
			{
				_winnerFrame.SetActiveEx(true);
			}

			HOTween.To(_winnerFrame.transform, 0.2f, new TweenParms().Prop("localScale", isShow ? Vector3.one : Vector3.zero).AutoKill(true).OnComplete(() =>
			{
				if(!isShow)
					_winnerFrame.SetActiveEx(false);
			}));
		}

		// [폴리싱 B5/#16] 턴 타이머 임박 경고.
		// Timer_1 스프라이트는 무지개 그라디언트가 텍스처 자체에 들어 있어 tint(곱하기)만으로는 단색 링이 되지 않는다.
		// 그래서 평상시 표시는 그대로 두고, 남은 시간이 약 3초 이하일 때만 빨강 tint + 맥동(스케일)으로 경고한다.
		// 단색 링(금/녹)은 단색(흰색) 링 스프라이트가 추가돼야 가능하다(아트 작업, 보고서 참고).
		// 임시 가정: SetTimer(f)의 f는 남은 비율(1→0)이고, 3초 기준 비율은 액션 타이머 길이
		//          (ActionTimeoutForCl - ActionPortraitTurningTimeout = 9.5초) 기준으로 계산한다.
		//          바이인 대기 타이머(전체 ActionTimeoutForCl)에도 같은 비율이 적용되어 약 3.2초부터 경고가 시작된다.
		const float TimerWarningSeconds = 3f;
		const float TimerPulsePerSec = 2.5f;		// 맥동 속도(PingPong 기준)
		const float TimerPulseScale = 0.06f;		// 맥동 시 최대 확대 비율
		static readonly Color TimerWarningColor = new Color(1f, 0.25f, 0.2f, 1f);
		bool _timerWarning;
		Color _timerBaseColor = Color.white;
		Vector3 _timerBaseScale = Vector3.one;

		public void SetTimer(float f)
		{
			_timer.fillAmount = f;
			_timer1.fillAmount = f;
			updateTimerWarning(f);
		}

		void updateTimerWarning(float f)
		{
			float warningRate = TimerWarningSeconds / (GameConst.ActionTimeoutForCl - GameConst.ActionPortraitTurningTimeout);
			bool warning = f > 0 && f <= warningRate;

			if (!warning)
			{
				if (_timerWarning)
				{
					_timerWarning = false;
					_timer.color = _timerBaseColor;
					_timer.transform.localScale = _timerBaseScale;
				}
				return;
			}

			if (!_timerWarning)
			{
				_timerWarning = true;
				_timerBaseColor = _timer.color;
				_timerBaseScale = _timer.transform.localScale;
			}

			float pulse = Mathf.PingPong(Time.time * TimerPulsePerSec * 2f, 1f);	// 0..1 반복
			_timer.color = Color.Lerp(_timerBaseColor, TimerWarningColor, 0.6f + 0.4f * pulse);
			_timer.transform.localScale = _timerBaseScale * (1f + TimerPulseScale * pulse);
		}

		public void StartPortraitTurningAnim()
		{
			_portraitAnim.Start();

		}

		public void EnableCards(bool state)
		{
			_cardUis[0].gameObject.SetActive(state);
			_cardUis[1].gameObject.SetActive(state);
		}

		public void SetCards(int holeCard0, int holeCard1)
		{
			_cardUis[0].Setup(holeCard0);
			_cardUis[1].Setup(holeCard1);
		}

		//public void Setup(string name, string portraitName, int holeCard0, int holeCard1, long money)
		//{
		//	_lastAction.text = string.Empty;
		//	_playerName.text = name;

		//	
		//	_avatar.SetSourceTexture((portraitName);
		//	//_winner.gameObject.SetActive(false);
		//	//_winner.transform.localScale = Vector3.one;
		//	//_betMoney.gameObject.SetActive(false);
		//	SetBetMoney(0);
		//	SetDark(false);
		//	SetTimer(0);
		//	/*
		//	switch (posType)
		//	{
		//		default:
		//			_positionLabel.gameObject.SetActive(false);
		//			break;
		//		case PlayerPositionType.Dealer:
		//			_positionLabel.gameObject.SetActive(true);
		//			_positionLabel.text = "D";
		//			_positionLabel.color = Color.yellow;
		//			break;
		//		case PlayerPositionType.SB:
		//			_positionLabel.gameObject.SetActive(true);
		//			_positionLabel.text = "SB";
		//			_positionLabel.color = new Color(0, 1, 1);
		//			break;
		//		case PlayerPositionType.BB:
		//			_positionLabel.gameObject.SetActive(true);
		//			_positionLabel.text = "D";
		//			_positionLabel.text = "BB";
		//			_positionLabel.color = new Color(1, 0, 1);
		//			break;
		//	}
		//	*/
		//	_cardUis[0].Setup(holeCard0);
		//	_cardUis[1].Setup(holeCard1);
		//	SetMoney(money);
		//}

		public GetPrevNextPlayerIdCb onGetPrevNextPlayerId;
		public System.Action<int, bool> OnClickAvartar;

		public void OnClickAvartarBt()
		{
			if (OnClickAvartar != null)
				OnClickAvartar(_seatIdx, IsMySeat);

			
			
		}

		public void OnRoomEventWaitBuyIn(RoomStatus roomStatus)
		{
			if (_seatIdx == -1)
				return;
			var seat = roomStatus.Seats[_seatIdx];
			if(seat.Money < RoomEvent.GetRoomConfig().SBlind*2)
				changeState(State.ReBuy);
		}

		public void OnRoomEventISit()
		{
			if (IsMySeat)
			{
				changeState(State.Sit);
			}
		}
		public void OnRoomEventIStand()
		{
			if (IsMySeat)
			{
				changeState(State.Stand);
			}
		}

		public void RefreshStateDebugText()
		{
			_stateDebug.text = $"[{(IsMySeat? _seatIdx:_seatIdx2)}] {_state.ToString()}";
		}

		public bool IsDoing_ShowHands()
		{
			return _showHands_card0 != -1;
		}

		int _showHands_card0 = -1;
		int _showHands_card1 = -1;
		bool _showHands_DepthFixed = false;

		public void ShowShowHandsUi(int card0, int card1, int[] boardCards, Round round, bool instant)
		{
			_showHands_card0 = card0;
			_showHands_card1 = card1;

			_showHandsUi.Show(instant);
			_showHandsUi._card0.Setup(card0);
			_showHandsUi._card1.Setup(card1);

			if (!_showHands_DepthFixed)
			{
				_showHands_DepthFixed = true;
				UIWidget[] widgets0 = _showHandsUi._card0.GetComponentsInChildren<UIWidget>(true);
				UIWidget[] widgets1 = _showHandsUi._card1.GetComponentsInChildren<UIWidget>(true);
				for (int i = 0; i < widgets0.Length; i++)
					widgets1[i].depth = widgets0[i].depth + 100;
			}
			RefreshShowHandsRank(boardCards, round);
		}

		public void HideShowHandsUi(bool instant)
		{
			_showHands_card0 = -1;
			_showHands_card1 = -1;

			_showHandsUi.Hide(instant);
		}

		public void RefreshShowHandsRank(int[] boardCards, Round round)
		{
			HandRankType handRank = HandUtil.CalcHandRankType(_showHands_card0, _showHands_card1, boardCards, (int)round);
			_showHandsUi._handRankName.text = RoomUtil.GetHandRankLocalText(handRank);
		}

		public void RefreshShowHandsRank()
		{
			
		}

	}
}