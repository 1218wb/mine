using Basis.CDB;
using Game.Entity;
using HoldemLogic;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace Game.View.GUI
{
	public class UserInfoUi : MonoBehaviour
	{
		public UITexture _portrait;
		public UILabel _nickname;
		public UILabel _lv;
		public UILabel _exp;
		public UILabel _money;
		public UISprite _nation;
		public GameObject _avartarMenuGo;
		public GameObject _addFriendBtRoot;
		public UISmartButton _addFriendBt;
		public UISmartButton _addFriendNowBt;
		public UISmartButton _RemoveFriendNowBt;

		public UILabel _winRatio;
		public UILabel _maxWinChips;
		public UILabel _maxPrizeChips;
		public UILabel _maxLeagueTier;
		public UILabel _leaguePnt;

		public CardUi[] _bestHandCards;
		public UILabel _bestHandType;

		public UILabel[] _flopRatios;
		public UISmartButton _nicknameEditBt;
		public UISmartButton _avartarEditBt;
		public UISmartButton _avartarEditBt2;
		public UISmartButton _nationalFlagEditBt;
		public UIInput _nicknameInput;
		public UISprite _leagueTex;
		public GameObject[] _developerObjects;

		UserInfoUiContext _context;
		public void Setup(UserInfoUiContext context)
		{
			_context = context;

			_avartarMenuGo.SetActiveEx(false);

			_nickname.text = _context.Nickname;
			_lv.text = I18N.Translate("LEVEL") + " " + _context.Lv;
			_money.text = "$" + I18N.Number(_context.Money);
			_nation.spriteName = _context.Profile.Country.ToString();
			var nationBt = _nation.GetComponent<UISmartButton>();
			if (nationBt)
				nationBt.enabled = _context.IsMe;

			int wins = _context.CntStats.Wins;
			int total = _context.CntStats.Wins + _context.CntStats.Loses;
			int percent = total == 0 ? 0 : (wins * 100 / total);

			_winRatio.text = string.Format(I18N.Translate(LC.A_OF_B), wins, total);
			_winRatio.text += $" ({percent}%)";

			_maxWinChips.text = _context.MaxStats.MaxWinChips == 0 ? "-" : ("$" + I18N.Number(_context.MaxStats.MaxWinChips));
			if (_maxPrizeChips)
				_maxPrizeChips.text = _context.MaxStats.MaxPrize == 0 ? "-" : ("$" + I18N.Number(_context.MaxStats.MaxPrize));

			_maxLeagueTier.text = LeagueCDB.Instance.FindDef(_context.MaxStats.MaxLeague)?.Name;
			if (_leaguePnt)
				_leaguePnt.text = _context.LeagueScore == 0 ? "-" : I18N.Number(_context.LeagueScore);

			_leagueTex.spriteName = "Trophy_" + _context.LeagueTierNo;

			refreshFriendsState();

			_addFriendBtRoot.SetActiveEx(!_context.ForceHideAddFriendsBt && !_context.IsMe);

			if (!_bestHandCards.IsNullOrEmpty())
			{
				if (_context.MaxStats.BestHScore == 0)
				{
					_bestHandCards.ForEach(card => card.Setup(-1));
					if (_bestHandType)
						_bestHandType.text = "-";
				}
				else
				{
					CardId[] bestCardIds;
					try
					{
						HandRankType rankType = HandUtil.GetHandElementsFromScore(_context.MaxStats.BestHCards, _context.MaxStats.BestHScore, 7, out bestCardIds);
						for (int i = 0; i < 5; i++)
							_bestHandCards[i].Setup(bestCardIds[i]);
						_bestHandType.text = RoomUtil.GetHandRankLocalText(rankType);
					}
					catch (System.Exception e)
					{
						_bestHandCards.ForEach(card => card.Setup(-1));
						_bestHandType.text = e.Message;
					}
				}
			}

			for (int i = 0; i < 4; i++)
			{
				int[] folds = _context.CntStats.RoundFolds;
				int totalFolds = _context.CntStats.Folds;
				int foldCnt = (folds != null && folds.Length > i) ? folds[i] : 0;
				float foldPer = totalFolds == 0 ? 0f : ((float)(foldCnt * 100) / totalFolds);
				_flopRatios[i].text = foldPer.ToString("0.00") + "%";
			}

			_nicknameInput.SetActiveEx(false);
			_nicknameEditBt.SetActiveEx(_context.IsMe);
			_avartarEditBt.SetActiveEx(_context.IsMe);
			if (_avartarEditBt) _avartarEditBt.enabled = _context.IsMe;
			if (_nationalFlagEditBt) _nationalFlagEditBt.enabled = _context.IsMe;

			OnDevOptionChanged();

			PortraitTextureCache.Instance.OnPortraitLoad += onPortraitLoad;
			GameEvents.OnLazyUpdate += OnLazyUpdate;
			GameEvents.OnDevOptionChanged += OnDevOptionChanged;

			refreshPortrait();
		}

		void OnDestroy()
		{
			PortraitTextureCache.Instance.OnPortraitLoad -= onPortraitLoad;
			GameEvents.OnLazyUpdate -= OnLazyUpdate;
			GameEvents.OnDevOptionChanged -= OnDevOptionChanged;
		}

		void OnDevOptionChanged()
		{
			foreach (var obj in _developerObjects)
				obj.SetActiveEx(FrontInfo.DevOptionEnabled);
		}

		protected void OnLazyUpdate(LazyUpdateType lazyType)
		{
			if (lazyType == LazyUpdateType.Every1s)
				if (_context.FriendState == FriendStatesEx.WillRemove)
					refreshFriendsState();
		}

		public void OnClickPortrait()
		{
			_avartarMenuGo.SetActiveEx(true);
		}

		public void OnClickCloseAvartarMenu()
		{
			_avartarMenuGo.SetActiveEx(false);
		}

		public void OnClickImportPhoto()
		{
			_avartarMenuGo.SetActiveEx(false);

			NetChangeProfile net = new NetChangeProfile(0);
			net.Send(() =>
			{
				refreshPortrait();
			});
		}

		public void OnClickAvartars()
		{
			if (!_context.IsMe)
				return;

			_avartarMenuGo.SetActiveEx(false);

			int currAvartarNo = _context.Profile.PortraitNo;
			GuiManager.Instance.ShowPopup(UiId.AvartarListPopupUi, new AvartarListPopupUiParam() { currAvartarNo = currAvartarNo }).SetResultCb<AvartarListPopupUiResult>(uiResult =>
			{
				if (uiResult.btId == ButtonId.OK)
				{
					if (currAvartarNo != uiResult.SelectedAvartarNo)
					{
						NetChangeProfile net = new NetChangeProfile(uiResult.SelectedAvartarNo);
						net.Send(() =>
						{
							refreshPortrait();
						});
					}
				}
			});
		}

		public void OnClickNicknameEdit()
		{
			if (!_context.IsMe)
				return;
			_nicknameEditBt.buttonEnabled = false;
			_nicknameInput.SetActiveEx(true);
			_nicknameInput.value = PlayerManager.Instance.PlayerStatus.Nickname;
			_nicknameInput.selectionStart = _nicknameInput.selectionEnd = _nicknameInput.value.Length;
			_nicknameInput.selectAllTextOnFocus = false;
			_nicknameInput.isSelected = true;
		}

		public void OnClickAddFriend()
		{
			if (_context.FriendState == FriendStatesEx.RequestSent
				|| _context.FriendState == FriendStatesEx.IsFriend
				|| _context.FriendState == FriendStatesEx.WillRemove
				)
				return;
			bool received = _context.FriendState == FriendStatesEx.RequestRecv;

			NetFriendOperation net = new NetFriendOperation(received ? FriendOpTypes.Accept : FriendOpTypes.Request, _context.PlayerId);
			net.Send(() =>
			{
				_context.FriendState = received ? FriendStatesEx.IsFriend : FriendStatesEx.RequestSent;
				refreshFriendsState();
			});
		}

		public void OnClickAddFriendNow()
		{
			if (_context.FriendState == FriendStatesEx.IsFriend)
				return;
			NetFriendOperation net = new NetFriendOperation(FriendOpTypes.AddNow, _context.PlayerId);
			net.Send(() =>
			{
				_context.FriendState = FriendStatesEx.IsFriend;
				refreshFriendsState();
			});
		}

		public void OnClickRemoveFriendNow()
		{
			if (_context.FriendState == FriendStatesEx.None)
				return;
			NetFriendOperation net = new NetFriendOperation(FriendOpTypes.RemoveNow, _context.PlayerId);
			net.Send(() =>
			{
				_context.FriendState = FriendStatesEx.None;
				refreshFriendsState();
			});
		}

		public void OnChangeNicknameInput()
		{

		}

		public void OnSummitNicknameInput()
		{
			_nicknameEditBt.buttonEnabled = true;
			_nicknameInput.SetActiveEx(false);

			string newName = _nicknameInput.value.Trim();
			if (newName.Length == 0)
			{
				_nickname.text = _context.Nickname;
				return;
			}

			_nickname.text = newName;

			NetChangeProfile net = new NetChangeProfile(-1, -1, newName);
			net.Send(() =>
			{
			});
		}

		public void OnClickNationalFlag()
		{
			if (!_context.IsMe)
				return;
			int oldVal = PlayerManager.Instance.PlayerProfile.Country;
			GuiManager.Instance.ShowPopup(UiId.NationalFlagListPopupUi, new NationalFlagListPopupUiParam() { currCountryNo = oldVal }).SetResultCb<NationalFlagListPopupUiResult>(uiResult =>
			{
				if (uiResult.btId == ButtonId.OK)
				{
					if (oldVal != uiResult.SelectedCountryNo)
					{
						NetChangeProfile net = new NetChangeProfile(-1, uiResult.SelectedCountryNo, null);
						net.Send(() =>
						{
							_nation.spriteName = net.msg.Country.ToString();
						});
					}
				}
			});
		}

		void refreshPortrait()
		{
			if (_context.IsMe)
				_context.Profile = PlayerManager.Instance.PlayerProfile;
			var profile = _context.Profile;
			var tex = PortraitTextureCache.Instance.LoadPortraitAsync(profile.PortraitNo == 0 ? profile.FbUserId : profile.PortraitNo, true);
			_portrait.mainTexture = tex;
		}

		void onPortraitLoad(long fbUserId, Texture2D tex, bool bigSize)
		{
			_portrait.mainTexture = tex;
		}

		void refreshFriendsState()
		{
			if (_addFriendBt)
			{
				_addFriendBt._label.text = I18N.Translate(LC.ADD_FRIENDS);
				if (_context.FriendState == FriendStatesEx.IsFriend)
					_addFriendBt._label.text = I18N.Translate(LC.YOUR_FRIEND);
				if (_context.FriendState == FriendStatesEx.RequestSent)
					_addFriendBt._label.text = I18N.Translate(LC.REQUEST_SENT);
				if (_context.FriendState == FriendStatesEx.RequestRecv)
					_addFriendBt._label.text = I18N.Translate(LC.REQUEST_RECV);
				if (_context.FriendState == FriendStatesEx.WillRemove)
					_addFriendBt._label.text = string.Format(I18N.Translate(LC.CAN_BE_FRIEND_IN), DateUtil.FormatTimeLeft_HMMSS((_context.FriendRemoveTime - ServerClock.Time).Ticks, true));
			}
		}
	}

	public class UserInfoUiContext
	{
		public bool IsMe;
		public int PlayerId;
		public string Nickname;
		public int Lv;
		public long Money;
		public PlayerProfile Profile;
		public PlayerHandCntStats CntStats;
		public PlayerHandMaxStats MaxStats;
		public long LeagueScore;
		public int LeagueTierNo;
		public FriendStatesEx FriendState;
		public System.DateTime FriendRemoveTime;

		public bool ForceHideAddFriendsBt;
	}

}