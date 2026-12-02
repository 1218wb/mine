using Basis.CDB;
using Game.Entity;
using Google.Protobuf.Collections;
using Holoville.HOTween;
using Protocol.Entities;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace Game.View.GUI
{
	public class RankingBoardUi : MonoBehaviour
	{
		//public UIListView _listView;
		public UIScrollViewEx _scrollView;
		public UILabel _rankingEntrySubtitleUiTempl;
		public RankingEntryUi _rankingEntryUiTempl;

		public UILabel _tierName;
		public UILabel _prizeAmount;
		public UILabel _timeLeft;
		public GameObject _overlayGo;
		public UILabel _overlayLabel;
		public GameObject _overlayWaitingCursor;

		// allPrizes UI
		public GameObject _allPrizesContentRoot;
		public TweenPosition _allPrizesPosTween;
		public TweenAlpha _allPrizesAlphaTween;
		public UITexture _allPrizesLeaderPortrait; // 'All Prize'UI확장한 경우만
		public UILabel _allPrizesLeaderPrize; // 'All Prize'UI확장한 경우만


		long _prizeAmountPrev = 0;
		NumberTween _prizeAmountTween;

		List<ZonePlayer> _zonePlayers = new List<ZonePlayer>();

		UILabel[] _rankingEntrySubtitleUis;
		RankingEntryUi[] _rankingEntryUis = new RankingEntryUi[50];

		long _allPrizesLeaderPortraitEx = 0; // 마지막 Refresh시의 번호
		long _lastRefreshedTotalPrize = 0;

		LeagueManager _leagueMgr;
		bool _isRoom;

		public void InitObject(bool isRoom)
		{
			_leagueMgr = LeagueManager.Instance;
			_isRoom = isRoom;

			_overlayGo.SetActiveEx(false);

			_allPrizesPosTween?.ResetToBeginning();
			_allPrizesAlphaTween?.ResetToBeginning();

			// 편집 실수로 켜놓은 경우 대비.
			if(_allPrizesPosTween)
				_allPrizesPosTween.enabled = false;
			if(_allPrizesAlphaTween)
				_allPrizesAlphaTween.enabled = false;

			_rankingEntrySubtitleUiTempl = GuiUtil.CloneYFlippedIfNeeded(_rankingEntrySubtitleUiTempl, transform);
			_rankingEntryUiTempl = GuiUtil.CloneYFlippedIfNeeded(_rankingEntryUiTempl, transform);


			if (_rankingEntrySubtitleUiTempl)
			{
				_rankingEntrySubtitleUis = new UILabel[3];
				for (int i = 0; i < _rankingEntrySubtitleUis.Length; i++)
				{
					_rankingEntrySubtitleUis[i] = FrUtil.AddChild(_scrollView.gameObject, _rankingEntrySubtitleUiTempl.gameObject).GetComponent<UILabel>();
					_rankingEntrySubtitleUis[i].transform.localPosition = new Vector3(_rankingEntrySubtitleUiTempl.transform.localPosition.x, 0, 0);
				}
				_rankingEntrySubtitleUis[0].color = ViewSettings.Instance.Common.LeagueTierPromoteColor;
				_rankingEntrySubtitleUis[1].color = ViewSettings.Instance.Common.LeagueTierKeepColor;
				_rankingEntrySubtitleUis[2].color = ViewSettings.Instance.Common.LeagueTierRelegateColor;
			}

			for (int i = 0; i < 50; i++)
			{
				_rankingEntryUis[i] = FrUtil.AddChild(_scrollView.gameObject, _rankingEntryUiTempl.gameObject).GetComponent<RankingEntryUi>();
				_rankingEntryUis[i].transform.localPosition = new Vector3(_rankingEntryUiTempl.transform.localPosition.x, 0, 0);
				_rankingEntryUis[i].gameObject.AddComponent<UIDragScrollView>().scrollView = _scrollView;
				//var widget = _rankingEntryUis[i].GetComponent<UIWidget>();
				//widget.width = Mathf.RoundToInt(_scrollView.GetComponent<UIPanel>().baseClipRegion.z);

				var expansionRoot = _rankingEntryUis[i]._expansionRoot;
				if (expansionRoot)
				{
					_rankingEntryUis[i].SetExpansionPosFactor(0);
					expansionRoot.alpha = 0;
				}
			}

			_scrollView.OnClickEntryUi = onClickListEntryUi;
			_scrollView.OnUpdateEntryUi = onUpdateListEntryUi;

			OnRefresh(false);

			GameEvents.OnLeagueModified += onLeagueModified;
			GameEvents.OnPlayerModified += onPlayerModified;
			GameEvents.OnLazyUpdate += onLazyUpdate;

			PortraitTextureCache.Instance.OnPortraitLoad -= onPortraitLoad;
			PortraitTextureCache.Instance.OnPortraitLoad += onPortraitLoad;
		}

		public void CloseObject()
		{
			PortraitTextureCache.Instance.OnPortraitLoad -= onPortraitLoad;
			GameEvents.OnLeagueModified -= onLeagueModified;
			GameEvents.OnPlayerModified -= onPlayerModified;
			GameEvents.OnLazyUpdate -= onLazyUpdate;
			_prizeAmountTween?.tweener?.Kill();
		}
		void Start()
		{
			fitEntrySizeToClipSize();
		}

		void fitEntrySizeToClipSize()
		{
			var clipWidth = Mathf.RoundToInt(_scrollView.GetComponent<UIPanel>().baseClipRegion.z);
			foreach (var entryUi in _rankingEntryUis)
			{
				var widget = entryUi.GetComponent<UIWidget>();
				widget.width = clipWidth;
			}
		}

		void OnDestroy()
		{
			
		}

		void Update()
		{
			if(_allPrizesPosTween && _allPrizesPosTween.tweenFactor != 0) // 접혀있지 않으면 항상 갱신
			{
				foreach (var entryUi in _rankingEntryUis)
				{
					entryUi.SetExpansionPosFactor(_allPrizesPosTween.tweenFactor);
					entryUi._expansionRoot.alpha = _allPrizesAlphaTween.value;
				}
			}
		}


		void OnRefresh(bool byLeagueModifying, List<ZonePlayer> customList = null)
		{
			var leagueMgr = LeagueManager.Instance;
			bool isSettleMode = leagueMgr.IsSettlement;

			if (customList != null)
				_zonePlayers = customList;
			else
			{
				_zonePlayers.Clear();
				_zonePlayers.AddRange(leagueMgr.ZoneStatus.ZonePlayers);
			}
			int tierNo = System.Math.Max(1, LeagueManager.Instance.ZoneStatus.TierNo);
			LeagueDef leagueDef = LeagueCDB.Instance.GetDef(tierNo);
			_tierName.text = leagueDef.Name;

			_overlayGo.SetActiveEx(leagueMgr.IsSettlement || leagueMgr.IsZoneStatusDeferred);
			_overlayLabel.text = leagueMgr.IsZoneStatusDeferred ? "League Ready" : "Calculating..";
			_overlayWaitingCursor.SetActiveEx(leagueMgr.IsSettlement);

			int zonePlayerCnt = _zonePlayers.Count;
			int myPos = _zonePlayers.FindIndex(zp => zp.PlayerUid == PlayerManager.Instance.PlayerStatus.Uid);
			//RankingEntryUi myRankingEntry = (0 <= myPos && myPos < 50) ? _rankingEntryUis[myPos] : null;

			int realPromoteCnt = 0;

			// 승급 명수, 유지 명수 조정 - 승급순위에 들더라도 점수가 0이면 유지 그룹으로 변경.
			{
				int iMax = Mathf.Min(leagueDef.Results[0], zonePlayerCnt);
				for (int i = 0; i < iMax; i++)
				{
					if (_zonePlayers[i].Score > 0)
						realPromoteCnt++;
				}
			}

			int promoteCnt = realPromoteCnt;
			int keepCnt = leagueDef.Results[1] + leagueDef.Results[0] - realPromoteCnt;
			int relegrateCnt = leagueDef.Results[2];
			float y = 0;

			//// 승급 그룹

			if (!_rankingEntrySubtitleUis.IsNullOrEmpty())
				_rankingEntrySubtitleUis[0].SetActiveEx(promoteCnt > 0);

			if (promoteCnt > 0)
			{
				if (!_rankingEntrySubtitleUis.IsNullOrEmpty())
				{
					_rankingEntrySubtitleUis[0].SetActiveEx(true);
					_rankingEntrySubtitleUis[0].text = string.Format(I18N.Translate(LC.LEAGUE_RANK_GROUP_SUBTITLE_A), LeagueCDB.Instance.GetDef(tierNo + 1).Name);
					positionEntry(_rankingEntrySubtitleUis[0], ref y);
				}

				for (int i = 0; i < promoteCnt; i++)
				{
					positionEntry(_rankingEntryUis[i].GetComponent<UIWidget>(), ref y);
					_rankingEntryUis[i].PlayerUid = _zonePlayers[i].PlayerUid;
				}
			}
			else
			{
				//if(_rankingEntrySubtitleUiTempl)
				//	_rankingEntrySubtitleUis[0].SetActiveEx(false);
			}

			//// 유지 그룹
			
			if (keepCnt > 0 && zonePlayerCnt > promoteCnt)
			{
				if (!_rankingEntrySubtitleUis.IsNullOrEmpty())
				{
					_rankingEntrySubtitleUis[1].SetActiveEx(true);
					_rankingEntrySubtitleUis[1].text = I18N.Translate(LC.LEAGUE_RANK_GROUP_SUBTITLE_B);
					positionEntry(_rankingEntrySubtitleUis[1], ref y);
				}

				int iMax = Mathf.Min(promoteCnt + keepCnt, zonePlayerCnt);
				for (int i = promoteCnt; i < iMax; i++)
				{
					positionEntry(_rankingEntryUis[i].GetComponent<UIWidget>(), ref y);
					_rankingEntryUis[i].PlayerUid = _zonePlayers[i].PlayerUid;
				}
			}
			else
			{
				if (!_rankingEntrySubtitleUis.IsNullOrEmpty())
					_rankingEntrySubtitleUis[1].SetActiveEx(false);
			}

			// 강등 그룹
			
			if (relegrateCnt > 0 && zonePlayerCnt > promoteCnt + keepCnt)
			{
				if (!_rankingEntrySubtitleUis.IsNullOrEmpty())
				{
					_rankingEntrySubtitleUis[2].SetActiveEx(true);
					_rankingEntrySubtitleUis[2].text = string.Format(I18N.Translate(LC.LEAGUE_RANK_GROUP_SUBTITLE_C), LeagueCDB.Instance.GetDef(tierNo - 1).Name);
					positionEntry(_rankingEntrySubtitleUis[2], ref y);
				}

				int iMax = Mathf.Min(promoteCnt + keepCnt + relegrateCnt, zonePlayerCnt);
				for (int i = promoteCnt + keepCnt; i < iMax; i++)
				{
					positionEntry(_rankingEntryUis[i].GetComponent<UIWidget>(), ref y);
					_rankingEntryUis[i].PlayerUid = _zonePlayers[i].PlayerUid;
				}
			}
			else
			{
				if (!_rankingEntrySubtitleUis.IsNullOrEmpty())
					_rankingEntrySubtitleUis[2].SetActiveEx(false);
			}
			for (int i = zonePlayerCnt; i < _rankingEntryUis.Length; i++)
			{
				_rankingEntryUis[i].SetActiveEx(false);
				_rankingEntryUis[i].PlayerUid = -1;
			}
			_scrollView.Init(_rankingEntryUis, _zonePlayers.Count, myPos);

			if (_prizeAmount != null)
				refreshTotalPrize(byLeagueModifying);

			if (_allPrizesPosTween != null && _allPrizesPosTween.tweenFactor != 0)
				RefreshLeaderAndEntryExpansionUi();
		}

		void RefreshMyRankingEntryPortrait()
		{
			var myPlayerUid = PlayerManager.Instance.PlayerStatus.Uid;
			var entry = _rankingEntryUis.Find(p => p.PlayerUid == myPlayerUid);
			if(entry != null)
			{
				// 내 초상화 바꿀 때 리그정보까지 갱신하지 않아도 되게끔 PlayerStatus를 사용.
				PlayerProfile pp = PlayerManager.Instance.PlayerProfile;
				long portraitNoOrFbUserId = pp.PortraitNo == 0 ? pp.FbUserId : pp.PortraitNo;
				entry.SetPortrait(portraitNoOrFbUserId);
			}

		}

		public void RefreshScrollViewKeepingPos()
		{
			OnRefresh(true);
			//_scrollView.Init(_rankingEntryUis, LeagueManager.Instance.ZoneStatus.ZonePlayers.Count, -1);
		}

		void RefreshLeaderAndEntryExpansionUi()
		{
			var leagueMgr = LeagueManager.Instance;
			//bool isSettleMode = leagueMgr.IsSettlement;
			int zonePlayerCnt = _zonePlayers.Count;


			// 1위 초상화
			_allPrizesLeaderPortrait.SetActiveEx(zonePlayerCnt > 0);
			long portraitEx = _zonePlayers[0].FbUserId;
			if (portraitEx == 0)
				portraitEx = _zonePlayers[0].PortraitNo;
			_allPrizesLeaderPortraitEx = portraitEx;

			Texture2D tex = PortraitTextureCache.Instance.LoadPortraitAsync(portraitEx, true);
			_allPrizesLeaderPortrait.mainTexture = tex;

			RefreshEntryExpansionUi();
		}

		void RefreshEntryExpansionUi()
		{
			var leagueMgr = LeagueManager.Instance;
			int tierNo = System.Math.Max(1, LeagueManager.Instance.ZoneStatus.TierNo);
			LeagueDef leagueDef = LeagueCDB.Instance.GetDef(tierNo);
			int zonePlayerCnt = _zonePlayers.Count;

			// 각 순위 상금 계산
			long[] prizes = calcAllRankPrizes(_lastRefreshedTotalPrize, _zonePlayers, leagueDef);

			// 1위 상금 출력
			_allPrizesLeaderPrize.text = prizes.Length == 0 ? "-" : ("$" + prizes[0].ToMoneyString());

			// 각 순위 상금 출력
			for (int i = 0; i < prizes.Length; i++)
			{
				if (!_rankingEntryUis[i]._prize)
					continue;
				_rankingEntryUis[i]._prize.text = "$" + prizes[i].ToMoneyString();
				_rankingEntryUis[i]._prizeRatio.text = I18N.Number(leagueDef.RewardsRatio[i]) + "%";
			}
		}

		void positionEntry(UIWidget w, ref float y)
		{
			w.transform.localPosition = new Vector3(w.transform.localPosition.x, y - w.height / 2, 0);
			y -= w.height;
		}

		long[] calcAllRankPrizes(long totalMoney, List<ZonePlayer> players, LeagueDef leagueDef)
		{
			long[] prizes = new long[players.Count];

			long remainMoney = totalMoney;
			// 1등은 2~50등이 빼가고 남은 돈을 가져감.
			for (int i = players.Count - 1; i >= 0; i--)
			{
				var player = players[i];
				long reward = 0;
				if (i > 0)
				{
					float ratio = leagueDef.RewardsRatio[i] / 100f;
					reward = (long)System.Math.Ceiling(totalMoney * ratio);
					remainMoney -= reward;
				}
				else
				{
					reward = remainMoney;
				}
				prizes[i] = reward;
			}
			return prizes;
		}

		void refreshTotalPrize(bool tween)
		{
			_prizeAmountTween?.tweener?.Kill();

			var leagueMgr = LeagueManager.Instance;
			int tierNo = System.Math.Max(1, LeagueManager.Instance.ZoneStatus.TierNo);
			LeagueDef leagueDef = LeagueCDB.Instance.GetDef(tierNo);

			long totalMoney = leagueMgr.PlayerTotalScore;

			// 시간보상은 없앰.
			long totalPrize = totalMoney /*-- + leagueMgr.CalcTimeRewards(ServerClock.Time) --*/;

			_lastRefreshedTotalPrize = totalPrize;

			if (tween)
			{
				_prizeAmountTween = NumberTween.Start(_prizeAmountPrev, totalPrize);
				_prizeAmountTween.onUpdate = (ev) =>
				{
					long curr = (long)ev.number;
					_prizeAmountPrev = curr;
					_prizeAmount.text = "$" + (curr).ToMoneyString(false);
				};
				_prizeAmountPrev = totalPrize;
			}
			else
			{
				_prizeAmountPrev = totalPrize;
				_prizeAmount.text = "$" + totalPrize.ToMoneyString(false);
			}
		}

		void onLazyUpdate(LazyUpdateType type)
		{
#if UNITY_EDITOR
			fitEntrySizeToClipSize();
#endif
			if (type == LazyUpdateType.Every1s)
			{
				if (LeagueManager.Instance.IsSettlement)
					_timeLeft.text = DateUtil.FormatTimeLeft_HHMMSS(0, false);
				else
				{
					System.TimeSpan timeLeft = LeagueManager.Instance.LeagueEndTime - ServerClock.Time;
					_timeLeft.text = DateUtil.FormatTimeLeft_HHMMSS(System.Math.Max(0, timeLeft.Ticks), false);
				}

				if (_prizeAmount != null)
				{
					// 시간 보상 없애기로
					/*--
					if ((ServerClock.Time.Ticks / System.TimeSpan.TicksPerSecond) % MiscCDB.Instance.PrizePoolTimeRewardsUpdateSec == 0)
					{
						refreshTotalPrize(true);
						if (_allPrizesPosTween != null && _allPrizesPosTween.tweenFactor != 0)
							RefreshEntryExpansionUi();
					}
					--*/
				}
			}
		}

		void onUpdateListEntryUi(GameObject go, int index)
		{
			//Debug.Log("onUpdateListEntryUi:" + index);
			int tierNo = System.Math.Max(1, LeagueManager.Instance.ZoneStatus.TierNo);
			LeagueDef leagueDef = LeagueCDB.Instance.GetDef(tierNo);

			var entryUi = go.GetComponent<RankingEntryUi>();
			var zp = _zonePlayers[index];
			bool isMe = zp.PlayerUid == PlayerManager.Instance.PlayerStatus.Uid;
			long portraitNoOrFbUserId = zp.PortraitNo == 0 ? zp.FbUserId : zp.PortraitNo;
			if (isMe)
			{
				// 내 초상화 바꿀 때 리그정보까지 갱신하지 않아도 되게끔 PlayerStatus를 사용.
				PlayerProfile pp = PlayerManager.Instance.PlayerProfile;
				portraitNoOrFbUserId = pp.PortraitNo == 0 ? pp.FbUserId : pp.PortraitNo;
			}

			int promoteGroup = CalcPromoteGroup(index, zp.Score, leagueDef);
			//int promoteGroup = index < leagueDef.Results[0] ? 0 : index < (leagueDef.Results[0] + leagueDef.Results[1]) ? 1 : 2;

			entryUi.Setup(zp.PlayerUid, zp.Nickname, portraitNoOrFbUserId, isMe, zp.Score, index + 1, promoteGroup);
		}

		void onClickListEntryUi(GameObject go, int index)
		{
			var zp = _zonePlayers[index];

			if(_isRoom)
				ViewHelper.ShowRoomUserPopupUiDefered(index, zp.PlayerUid, onGetPrevNextPlayerId);
			else
				ViewHelper.ShowUserPopupUiDefered(zp.PlayerUid);
		}

		KeyValuePair<int, int> onGetPrevNextPlayerId(int curPosition, bool isPrev)
		{
			for (int i = curPosition+1; i < _zonePlayers.Count; i++)
			{
				var playerId = _zonePlayers[i].PlayerUid;
				if (playerId != 0)
					return new KeyValuePair<int, int>(i, playerId);
			}
			for (int i = 0; i < curPosition; i++)
			{
				var playerId = _zonePlayers[i].PlayerUid;
				if (playerId != 0)
					return new KeyValuePair<int, int>(i, playerId);
			}
			return new KeyValuePair<int, int>(curPosition, PlayerManager.Instance.PlayerStatus.Uid);
		}

		public void OnClickAllPrizesToggle()
		{
			_allPrizesPosTween.Toggle();

			// 확장인 경우
			if (_allPrizesPosTween.tweenFactor == 0)
			{
				SoundManager.Instance.PlaySoundId("Popup_PrizeSlider");

				_allPrizesContentRoot.SetActiveEx(true);
				foreach (var entryUi in _rankingEntryUis)
					entryUi._expansionRoot?.SetActiveEx(true);

				RefreshLeaderAndEntryExpansionUi();
				_allPrizesAlphaTween.Play(true);
				_allPrizesPosTween.SetOnFinished(() => { });
			}
			else // 축소인 경우
			{
				_allPrizesAlphaTween.Play(false);
				_allPrizesPosTween.SetOnFinished(() =>
			   {
				   _allPrizesContentRoot.SetActiveEx(false);
				   foreach (var entryUi in _rankingEntryUis)
					   entryUi._expansionRoot?.SetActiveEx(false);
			   });
			}
		}

		void onLeagueModified()
		{
			// 랭킹 연출 중엔 변동이 있어도 무시
			if (_rankingElevationTweenBegun)
				return;

			bool pointUp = _leagueMgr.MyScoreDelta > 0;
			bool rankUp = _leagueMgr.MyRank > 0 && _leagueMgr.MyRankDelta < 0 && (_leagueMgr.MyRank - _leagueMgr.MyRankDelta) <= _leagueMgr.ZoneStatus.ZonePlayers.Count;
			if (_isRoom && (pointUp || rankUp))
			{
				if (pointUp)
					startParticleMovingEffect();

				if(rankUp)
					StartCoroutine(startRankUpTween());
			}
			else
				OnRefresh(true);
		}

		void onPlayerModified(PlayerModFlags modFlags)
		{
			if (modFlags.HasFlag(PlayerModFlags.Portrait))
			{
				RefreshMyRankingEntryPortrait();
			}
		}
		void onPortraitLoad(long fbUserId, Texture2D tex, bool bigSize)
		{
			if (bigSize && fbUserId == _allPrizesLeaderPortraitEx)
				_allPrizesLeaderPortrait.mainTexture = tex;
		}

		public void Test_FillDummyPlayers()
		{
			var leagueMgr = LeagueManager.Instance;
			leagueMgr.ZoneStatus.TierNo = 2;
			List<ZonePlayer> players = new List<ZonePlayer>();
			for (int i = 0; i < 45; i++)
				players.Add(new Protocol.Entities.ZonePlayer() { Nickname = "Nickname" + i, PortraitNo = i + 1, Score = i, PlayerUid = (i == 10 ? PlayerManager.Instance.PlayerStatus.Uid : 0) });

			OnRefresh(false, players);
		}

		int CalcPromoteGroup(int rank, long score, LeagueDef leagueDef)
		{
			// 리그업
			if (rank <= leagueDef.Results[0] && score > 0)
				return 0;
			// 리그유지
			if (rank <= leagueDef.Results[0] + leagueDef.Results[1])
				return 1;
			// 리그다운
			return 2;
		}

		void startParticleMovingEffect()
		{
			// 내 랭킹패널을 가운데로.
			var myRankingEntryUi = _rankingEntryUis.Find(entryUi => entryUi.PlayerUid == PlayerManager.Instance.PlayerStatus.Uid);
			if (!myRankingEntryUi)
			{
				Debug.Log("Not found my rankingEntry.");
				return;
			}
			Debug.Log("LocalPosY:" + myRankingEntryUi.transform.localPosition.y);
			SpringPanel springPanel = GuiUtil.CenterOn(myRankingEntryUi.transform, _scrollView, 0, 0, false, () =>
			{
			});

			springPanel.onUpdateCurrentPosition = () => {
				_scrollView.RestrictWithinBounds(true);
			};

			_RankingElevationEffectState = RankingElevationEffectStates.RankingPointParticleMoving;
			if (_ParticleEffectUi == null)
			{
				_ParticleEffectUi = FrUtil.InstantiatePrefab("GUI/Room/RankingPointParticleEffectUi", GuiManager.Instance._uiSlot.transform);
			}
			_ParticleEffectUi.SetActiveEx(true);

			ChipsMovingTween2 particleTween = _ParticleEffectUi.GetComponent<ChipsMovingTween2>();
			RoomMainUi roomMainUi = GuiManager.Instance.GetCurrMainUi() as RoomMainUi;
			if (roomMainUi)
				particleTween._startPos = roomMainUi.GetMyPortraitPos();
			particleTween._moveDestPos = myRankingEntryUi.GetCenterTransform();

			particleTween.OnLastMoveFinished.Clear();
			particleTween.OnLastMoveFinished.Add(new EventDelegate(delegate ()
			{
				_RankingElevationEffectState = RankingElevationEffectStates.None;
			}));
			particleTween.DoStart();
		}

		IEnumerator startRankUpTween()
		{
			// 파티클 연출 끝날 때까지 기다림.

			while (_RankingElevationEffectState != RankingElevationEffectStates.None)
				yield return null;

			_RankingElevationEffectState = RankingElevationEffectStates.RankingPanelMoving;

			LeagueDef leagueDef = LeagueCDB.Instance.GetDef(_leagueMgr.ZoneStatus.TierNo);

			List<ZonePlayer> players = new List<ZonePlayer>(_leagueMgr.ZoneStatus.ZonePlayers);
			// 우선 최종 결과로 ScrollView 빌드
			OnRefresh(false, players);
			
			int iRankTo = _leagueMgr.MyRank - 1;
			int iRankFrom = iRankTo - _leagueMgr.MyRankDelta;

			// 최종 위치를 얻어둔다.
			Vector3 scrollPosTo = _scrollView.transform.localPosition;
			Vector3 entryPosTo = _rankingEntryUis[iRankTo].transform.localPosition;

			// rankTo를 rankFrom 자리로 먼저 내려둔다.
			var player = players[iRankTo];
			players.RemoveAt(iRankTo);
			players.Insert(iRankFrom, player);

			// 다시 ScrollView 빌드
			OnRefresh(true, players);

			for (int i = 0; i < players.Count; i++)
			{
				long score = players[i].Score;

				_rankingEntryUis[i].SetRank(i + 1);
				_rankingEntryUis[i].SetPromoteColor(CalcPromoteGroup(i + 1, score, leagueDef), i == iRankTo);
			}

			Vector3 scrollPosFrom = _scrollView.transform.localPosition;
			Vector3 entryPosFrom = _rankingEntryUis[iRankFrom].transform.localPosition;

			Vector3 scrollDelta = scrollPosTo - scrollPosFrom;
			Vector3 entryDelta = entryPosTo - entryPosFrom;
			StartRankingElevationTween(iRankTo, iRankFrom, scrollDelta, entryDelta);
		}

		GameObject _ParticleEffectUi;
		enum RankingElevationEffectStates
		{
			None,
			RankingPointParticleMoving,
			RankingPanelMoving,
		}
		RankingElevationEffectStates _RankingElevationEffectState = RankingElevationEffectStates.None;

		public void Test_RankingElevationTween()
		{
			StartCoroutine(Test_RankingElevationTween2());
		}
		public IEnumerator Test_RankingElevationTween2()
		{
			_RankingElevationEffectState = RankingElevationEffectStates.RankingPointParticleMoving;

			startParticleMovingEffect();

			while (_RankingElevationEffectState != RankingElevationEffectStates.None)
				yield return null;

			_leagueMgr.ZoneStatus.TierNo = 2;

			LeagueDef leagueDef = LeagueCDB.Instance.GetDef(_leagueMgr.ZoneStatus.TierNo);

			int rankTo = 0;
			int rankFrom = 2;
			// 10->3등으로 올랐다고 가정.
			List<ZonePlayer> players = new List<ZonePlayer>();
			for (int i = 0; i < 3; i++)
				players.Add(new Protocol.Entities.ZonePlayer() { Nickname = "Nickname" + i, PortraitNo = i + 1, Score = i, PlayerUid = (i == 0 ? PlayerManager.Instance.PlayerStatus.Uid : 0) });

			
			OnRefresh(false, players);

			Vector3 scrollPosTo = _scrollView.transform.localPosition;
			Vector3 entryPosTo = _rankingEntryUis[rankTo].transform.localPosition;

			// rankTo를 rankFrom 자리로 먼저 내려둔다.
			var player = players[rankTo];
			players.RemoveAt(rankTo);
			players.Insert(rankFrom, player);
			
				
			OnRefresh(false, players);

			for (int i = 0; i < players.Count; i++)
			{
				_rankingEntryUis[i].SetRank(i + 1);
				_rankingEntryUis[i].SetPromoteColor(CalcPromoteGroup(i + 1, players[i].Score, leagueDef), i == rankTo);
			}

			Vector3 scrollPosFrom = _scrollView.transform.localPosition;
			Vector3 entryPosFrom = _rankingEntryUis[rankFrom].transform.localPosition;

			Vector3 scrollDelta = scrollPosTo - scrollPosFrom;
			Vector3 entryDelta = entryPosTo - entryPosFrom; 
			StartRankingElevationTween(rankTo, rankFrom, scrollDelta, entryDelta);
		}

		bool _rankingElevationTweenBegun = false;

		public void StartRankingElevationTween(int iRankTo, int iRankFrom, Vector3 scrollMoveDelta, Vector3 entryMoveDelta)
		{
			LeagueDef leagueDef = LeagueCDB.Instance.GetDef(_leagueMgr.ZoneStatus.TierNo);

			_rankingElevationTweenBegun = true;

			var myEntryUi = _rankingEntryUis[iRankFrom];
			var goalEntryUi = _rankingEntryUis[iRankTo];

			Transform srcTrans = myEntryUi.transform;
			Transform goalTrans = goalEntryUi.transform;

			//float initialY = srcTrans.localPosition.y;

			int rankDelta = iRankFrom - iRankTo;
			if (rankDelta == 1)
				SoundManager.Instance.PlaySoundId("Play_UpRank");
			else
				SoundManager.Instance.PlaySoundId("Play_UpRank02");

			// 1. 뎁쓰를 올려놓고
			myEntryUi.MoveDepth(1000);

			// 2. 스케일을 키운다.
			HOTween.To(myEntryUi.transform, 0.5f, new TweenParms().Prop("localScale", new Vector3(1.3f, 1.3f, 1)).Ease(EaseType.EaseOutExpo).AutoKill(true).OnComplete(()=> 
			{
				EaseType ease = EaseType.EaseInOutSine;
				float duration = 0.5f + Mathf.Abs(scrollMoveDelta.y) * 0.001f;
				//float durPerEntry = duration / (iRankFrom - iRankTo);

				float widgetH = _rankingEntryUis[0].GetComponent<UIWidget>().height;
				float swapYOfs = widgetH * 0.2f;

				int iNextEntry = iRankFrom - 1;
				float nextEntryY = _rankingEntryUis[iNextEntry].transform.localPosition.y;

				// 미리 정의
				System.Action fnUpdateEntryMoving = () =>
				{
					while (myEntryUi.transform.localPosition.y > nextEntryY - swapYOfs && iNextEntry >= iRankTo)
					{
						//// 내 엔트리가 올라감에 따라, 현재 내 포지션 위에 있는 엔트리는 밑으로 끌어내린다.
						
						// 끌어내릴 엔트리
						var nextEntryUi = _rankingEntryUis[iNextEntry];
						// 한단계 밑으로
						int oppRank = iNextEntry + 1 + 1;
						int myRank = iNextEntry + 1;

						nextEntryUi.SetRank(oppRank);
						nextEntryUi.SetPromoteColor(CalcPromoteGroup(oppRank, nextEntryUi.Score, leagueDef), false);
						myEntryUi.SetRank(myRank);
						myEntryUi.SetPromoteColor(CalcPromoteGroup(myRank, myEntryUi.Score, leagueDef), true);
						HOTween.To(nextEntryUi.transform, 0.2f, new TweenParms().Prop("localPosition", nextEntryUi.transform.localPosition - new Vector3(0, widgetH, 0)).Ease(EaseType.EaseOutExpo).AutoKill(true));
						
						iNextEntry--;
						if (iNextEntry >= iRankTo)
							nextEntryY = _rankingEntryUis[iNextEntry].transform.localPosition.y;
					}
				};

			// 스크롤뷰는 아래로 이동
			HOTween.To(_scrollView.panel, duration, new TweenParms().Prop("clipOffset", _scrollView.panel.clipOffset - (Vector2)scrollMoveDelta).Ease(ease).AutoKill(true));
			HOTween.To(_scrollView.transform, duration, new TweenParms().Prop("localPosition", _scrollView.transform.localPosition + scrollMoveDelta).Ease(ease).AutoKill(true));
				// 내 엔트리는 위로 이동
			HOTween.To(myEntryUi.transform, duration, new TweenParms().Prop("localPosition", _rankingEntryUis[iRankFrom].transform.localPosition + entryMoveDelta).Ease(ease).AutoKill(true)
					.OnUpdate(() =>
					{
						fnUpdateEntryMoving();
					})
					.OnComplete(() =>
					{
						fnUpdateEntryMoving();

						// 스케일을 원상복귀 한다.
						HOTween.To(myEntryUi.transform, 0.5f, new TweenParms().Prop("localScale", Vector3.one).Ease(EaseType.EaseOutExpo).AutoKill(true).OnComplete(() =>
						{
							// 뎁스를 원상복귀 한다.
							myEntryUi.MoveDepth(-1000);
							_rankingElevationTweenBegun = false;

							_RankingElevationEffectState = RankingElevationEffectStates.None;
						}));
						
					}));

			}));

			
			
		}


	}
}