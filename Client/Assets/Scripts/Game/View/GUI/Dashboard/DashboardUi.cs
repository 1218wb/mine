using UnityEngine;
using System.Collections;
using System;
using Holoville.HOTween;
using System.Collections.Generic;

public enum DashboardGoodsType
{
	None = 0,
	Food = 1,
	BloodCrystal = 2,
	EvilCrystal = 3,
	GwarSupply = 4,
	Crystal = 5,
	Gold = 6,
	GuildCoin = 7,
	AncientCoin = 8,
	Gem = 9,
	BossTicket = 10,
}
public enum DashboardLayoutType
{
	None,
	Home,
	Worldmap,
	Inventory,
	Guildwar,
	BattleScene,
	Talk,
	TitleOnly,
}
public enum DashboardOpacity
{
	Hide,
	SemiAlpha,
	Opaque,
}
public class DashboardUi : UiCtrl
{
	[Space(10)]
	public UILabel _title;
	public UILabel _playerLv;
	public UILabel _playerName;
	public UILabel _playerExp;
	public UIProgressBar _playerExpGauge;
	//CHECK: 제거 필요
	public UILabel _vipLv;  // vip point
	public UISprite _vipRedMark;
	public GameObject _playerRenameBalloon;

	//  재화 블럭의 icon 교체 
	public UISprite _iconGoodsA;
	public UISprite _iconGoodsB;
	public UISprite _iconGoodsC;

	public UISprite _backFrame;
	public UISprite _backFrameForTransparent;

	public UILabel _cntGoodsA;
	public UILabel _cntGoodsB;
	public UILabel _cntGoodsC;


	[Serializable]
	public class IconSpriteName
	{
		public string keyName;
		
		public string spriteName;
	}

	[Serializable]
	public class GoodsTypeSpritePair
	{
		public DashboardGoodsType type;
		public string spriteName;
	}

	public GoodsTypeSpritePair[] _goodsTypeSpriteNames;

	public GameObject _newChatMarker;
	public UILabel _newChatMarkerCount;
	public GameObject _newMailMarker;
	public UILabel _newMailMarkerCount;
	
	[Space(10)]
	public Transform _portraitBlock;
	public Transform _titleBlock;
	public Transform _goodsCoinBlock;
	public Transform _goodsGemBlock;
	public Transform _goodsSteminaBlock;
	public Transform _guildwarResBlock;
	public Transform _chatboardBlock;

	public Transform _chatButtonBlock;
	public Transform _mailButtonBlock;
	public Transform _optionButtonBlock;
	public Transform _antennaBlock;

    public GameObject _parkingUi;

	public UISmartButton _vipShopRewardsBt;

	public UISprite staminaPlus;

	[Serializable]
	public class Attrib
	{
		public Transform pivot;
		// 속성을 추가
	}
	[Serializable]
	public class PivotGroup
	{
		public Attrib portrait;
		public Attrib title;
		
		// 재화에대한 위치 재 수정
		public Attrib goodsCoin;
		public Attrib goodsGem;
		public Attrib goodsStemina;
		public Attrib guildwarRes;

		public Attrib chatboard;

		public Attrib chatButton;
		public Attrib mailButton;
		public Attrib optionButton;

		public Attrib antenna;
		
	}

	[Space(10)]
	public PivotGroup _homeScenePivots;
	public PivotGroup _worldScenePivots;
	public PivotGroup _inventoryScenePivots;
	public PivotGroup _guildwarScenePivots;
	public PivotGroup _battleScenePivots;
	public PivotGroup _talkScenePivots;
	public PivotGroup _titleOnlyScenePivots;
	// 이것은 DashboardUiCtrl.LayoutType.BattleScene과 TalkScene 에서만 사용된다.
	//public GameObject _topBg;

	DashboardGoodsType _currGoodsTypeA = DashboardGoodsType.Gold;
	DashboardGoodsType _currGoodsTypeC = DashboardGoodsType.Food;

	public UILabel _battleTimer; // 핵 디텍트 용

	// title을 동적으로 변경 기능(월드맵에서 각 모드에 따라 사용)
	public string Title
	{
		get { return _title.text;  }

		set	{ _title.text = value; }   
	}

	// 클라이언트에서 가상으로 소비된 골드
	//--int _tempConsumedGold = 0;
	

	[HideInInspector]
	public DashboardLayoutType _layoutType;

	static DashboardUi _Instance = null;
	public static DashboardUi Instance
	{
		get
		{
			//if(_Instance == null)
			//	_Instance = GuiManager.Instance.LoadStaticUi(UiId.DashboardUi) as DashboardUiCtrl;
			return _Instance;
		}
	}

	public static void Validate()
	{
		if (_Instance == null)
		{
			_Instance = GuiManager.Instance.LoadStaticUi(UiId.DashboardUi) as DashboardUi;
			UiCtrl ui = GuiManager.Instance.GetCurrMainUi();
			if (ui != null)
				ui._DoModifyDashboard();
		}
	}

	
	protected override void OnInit()
	{
		
		_vipLv.gameObject.SetActive(false);
		_vipRedMark.gameObject.SetActive(false);
		_vipShopRewardsBt.gameObject.SetActive(false);
		
        /*--
		LogicEvents.onGameMsg += OnGameMsg;
		//LogicEvents.onUiEnabled += OnUiEnabled;
		LogicEvents.onPlayerModified += OnPlayerChanged;
		LogicEvents.onGuildwarPlayerDataModified += OnGuildwarPlayerDataChanged;
		LogicEvents.onGuildwarTeamDataModified += OnGuildwarTeamDataChanged;
		//LogicEvents.onGoldChanged += OnGoldChanged;
		//LogicEvents.onOnUserIconModified += OnUserIconChanged;

		OnPlayerChanged();
		OnWorldChanged();
		//OnGuildwarPlayerDataChanged(null);
		
		// 읽지 않은 메일 노티 카운팅 추가
		IMailManager_.Instance.StartUnreadMailCounting();

		IconSetting();
		
        var thumb = Framework.Utils.SceneHelper.SearchedDownComponent<UserThumbUi>(_portraitBlock.gameObject);
        if ( thumb != null )
        {
            thumb.OnClickAction = () => OnClickPortrait();
			PlayerStatus player = IPlayerManager_.Instance.GetPlayerData();
            thumb.Setup( player.portrait, player.badge, IGuildManager_.Instance.myNobility, -1 );
        }
        --*/
	}

	void _UpdatePlayerUi()
	{
	}

	private void IconSetting()
	{
		
		

	}

	protected override void OnClose()
	{
        /*--
		LogicEvents.onGameMsg -= OnGameMsg;
		//LogicEvents.onUiEnabled -= OnUiEnabled;
		LogicEvents.onPlayerModified -= OnPlayerChanged;
		LogicEvents.onGuildwarPlayerDataModified -= OnGuildwarPlayerDataChanged;
		LogicEvents.onGuildwarTeamDataModified -= OnGuildwarTeamDataChanged;
		//LogicEvents.onGoldChanged -= OnGoldChanged;
		//LogicEvents.onOnUserIconModified -= OnUserIconChanged;
		// 읽지 않은 메일 노티 카운팅 추가
		IMailManager_.Instance.StopUnreadMailCounting();
        --*/
	}

	protected override void OnUpdate()
	{
	}

	protected override void OnLazyUpdate(LazyUpdateType lazyType)
	{
		switch (_layoutType)
		{
			case DashboardLayoutType.Home:
			case DashboardLayoutType.Worldmap:
			case DashboardLayoutType.Inventory:
				if (lazyType == LazyUpdateType.Every100ms)
					_cntGoodsC.text = GetGoodsQuantityText(_currGoodsTypeC);
				break;
		}

	}

	protected override void OnRefresh(int flags)
	{
		//UiCtrl uiCtrl = GuiManager.Instance.GetCurrMainUi();

		//// 언어변경시 title 재갱신
		//if(uiCtrl != null)
		//OnUiEnabled(uiCtrl, true);
	}

	void _RefreshGold()
	{
        /*--
		PlayerStatus player = IPlayerManager_.Instance.GetPlayerData();
		if (player == null)
			return;
		if (_currGoodsTypeA == DashboardGoodsType.Gold)
			_cntGoodsA.text = GetGoodsQuantityText(_currGoodsTypeA);
		else if (_currGoodsTypeC == DashboardGoodsType.Gold)
			_cntGoodsC.text = GetGoodsQuantityText(_currGoodsTypeC);
        --*/
	}

	void OnPlayerChanged()
	{
        /*--
		if (IPlayerManager_.Instance == null)
			return;

		PlayerStatus player = IPlayerManager_.Instance.GetPlayerData();

		if ( player == null )
			return;

		//todo _title.text = player.gold.ToString();
		_playerName.text = player.name;
		_playerLv.text = (player.lv + 1).ToString();

		var levelDef = PlayerLevelDB.Inst.GetDef(player.lv + 1);
		int expPercent = (levelDef.exp == 0) ? 0 : player.exp * 100 / levelDef.exp;

		if (player.lv >= MiscDB.Inst.maxPlayerLv0b)
		{
			_playerExp.text = @"MAX";
			_playerExpGauge.value = 1;
		}
		else
		{
			_playerExp.text = string.Format("{0}%", expPercent);
			_playerExpGauge.value = expPercent / 100f;
		}
		_cntGoodsA.text = GetGoodsQuantityText(_currGoodsTypeA);
		_cntGoodsB.text = I18N.Number(player.cash);
		_cntGoodsC.text = GetGoodsQuantityText(_currGoodsTypeC);

        var thumb = Framework.Utils.SceneHelper.SearchedDownComponent<UserThumbUi>(_portraitBlock.gameObject);
        if ( thumb != null )
            thumb.Setup( player.portrait, player.badge, IGuildManager_.Instance.myNobility, -1 );
        --*/
	}

	void OnWorldChanged()
	{
		
	}

	public void Hide()
	{
		ShowWithLayout(DashboardLayoutType.None, DashboardOpacity.Hide);
	}

	public void ShowWithLayout(DashboardLayoutType newLayout)
	{
		ShowWithLayout(newLayout, DashboardOpacity.Opaque, DashboardGoodsType.Gold, DashboardGoodsType.Food);
	}

	public void ShowWithLayout(DashboardLayoutType newLayout, DashboardOpacity backFrameType)
	{
		ShowWithLayout(newLayout, backFrameType, DashboardGoodsType.Gold, DashboardGoodsType.Food);
	}

	public void ShowWithLayout(DashboardLayoutType newLayout, DashboardOpacity backFrameType, DashboardGoodsType goodsTypeA)
	{
		ShowWithLayout(newLayout, backFrameType, goodsTypeA, DashboardGoodsType.Food);
	}

	public void ShowWithLayout(DashboardLayoutType newLayout, DashboardOpacity backFrameType, DashboardGoodsType goodsTypeA, DashboardGoodsType goodsTypeC)
	{
		if (Application.isPlaying)
		{
			NGUITools.SetActive(gameObject, newLayout == DashboardLayoutType.None ? false : true);

			// 홈에서의 Parking 연출중에 챕터맵 등으로 넘어온 경우, 즉시 위치를 복귀시킨다.
			_parkingUi.transform.localPosition = Vector3.zero;
		}

		_layoutType = newLayout;
		_currGoodsTypeA = goodsTypeA;
		_currGoodsTypeC = goodsTypeC;

		PivotGroup group= null;
		//_topBg.SetActive(true);
		switch (_layoutType)
		{
			case DashboardLayoutType.None:
				break;
			case DashboardLayoutType.Home:
				group = _homeScenePivots;
				break;
			case DashboardLayoutType.Worldmap:
				group = _worldScenePivots;
				break;
			case DashboardLayoutType.Inventory:
				group = _inventoryScenePivots;
				break;
			case DashboardLayoutType.Guildwar:
				group = _guildwarScenePivots;
				break;
			case DashboardLayoutType.BattleScene:
				group = _battleScenePivots;
				//_topBg.SetActive(false);
				break;
			case DashboardLayoutType.Talk:
				//_topBg.SetActive(false);
				group = _talkScenePivots;
				break;
			case DashboardLayoutType.TitleOnly:
				group = _titleOnlyScenePivots;
				break;
		}
		if (group == null)
		{
			_ResetUiBlock(_portraitBlock);
			_ResetUiBlock(_titleBlock);
			
			// 재화 관련 block 위치 리셋
			_ResetUiBlock(_goodsCoinBlock);
			_ResetUiBlock(_goodsGemBlock);
			_ResetUiBlock(_goodsSteminaBlock);
			_ResetUiBlock(_guildwarResBlock);

			_ResetUiBlock(_chatboardBlock);
			_ResetUiBlock(_chatButtonBlock);
			_ResetUiBlock(_optionButtonBlock);
			_ResetUiBlock(_mailButtonBlock);
			_ResetUiBlock(_antennaBlock);
		}
		else
		{
			_ModifyUiBlock(_portraitBlock, group.portrait);
			_ModifyUiBlock(_titleBlock, group.title);

			// 재화 관련 block 위치 수정
			_ModifyUiBlock(_goodsCoinBlock, group.goodsCoin);
			_ModifyUiBlock(_goodsGemBlock, group.goodsGem);
			_ModifyUiBlock(_goodsSteminaBlock, group.goodsStemina);
			_ModifyUiBlock(_guildwarResBlock, group.guildwarRes);
			
			_ModifyUiBlock(_chatboardBlock, group.chatboard);
			_ModifyUiBlock(_chatButtonBlock, group.chatButton);
			_ModifyUiBlock(_optionButtonBlock, group.optionButton);
			_ModifyUiBlock(_mailButtonBlock, group.mailButton);
			_ModifyUiBlock(_antennaBlock, group.antenna);

			_backFrame.gameObject.SetActive(backFrameType == DashboardOpacity.Opaque);
			_backFrameForTransparent.gameObject.SetActive(backFrameType == DashboardOpacity.SemiAlpha);


			// 첫번째 재화 출력
			_iconGoodsA.spriteName = _GetGoodsSpriteName(goodsTypeA);

			// 두번째 재화 출력 (아직은 '크리스탈'로 고정 출력중)

			// 세번째 재화 출력
			_iconGoodsC.spriteName = _GetGoodsSpriteName(goodsTypeC);
			if(goodsTypeC == DashboardGoodsType.AncientCoin)
			{
				staminaPlus.gameObject.SetActive(false);
			}
			else
			{
				staminaPlus.gameObject.SetActive(true);
			}
		}
	}

	void _ResetUiBlock(Transform block)
	{
		// 원래 감추는 기능이지만, 에디터에서 참고가 가능하도록 activate시킨다.
		if (Application.isPlaying)
			NGUITools.SetActive(block, false);
		else
		{
			NGUITools.SetActive(block, true);
			block.transform.localPosition = Vector3.zero;
		}
	}

	void _ModifyUiBlock(Transform block, Attrib attrib)
	{
		if (attrib.pivot != null)
			block.position = attrib.pivot.position;
		NGUITools.SetActive(block, attrib.pivot != null);
	}

	bool CanUseBt()
	{
		return true;
	}

	public void OnClickOptionBt()
	{
	}

	public void OnClickChatBt()
	{
		//if (!CanUseBt())
		//	return;
		// 채팅 버튼 동작은 로비의 에니메이션과 상관이 없어서 use button을  주석처리함 
		//GuiManager.Instance.ShowPopup(UiId.ChatMainUi, null, UiPush.None);
		//ChatMainUi.ToggleChatUi();
	}

	public void OnClickMailBt()
	{

	}

	public void OnClickHomeBt()
	{
		//CHECK TUTORIAL
		//TutorialManager.ignoreTutorial = true;
		
		// 고급소환 할인율 카운트 리셋
		//MainFrame.Instance.HandleEscapeKey(true);

		//TutorialManager.ignoreTutorial = false;
	}

	/// <summary>
	/// 첫번째 재화 버튼 클릭
	/// </summary>
	public void OnClickPlusBt_GoodsA()
	{
		if (!CanUseBt())
			return;

		if (_currGoodsTypeA == DashboardGoodsType.Gold)
		{
			// 고급소환 할인율 이벤트 적용 때문에 바로가기 이전에 확인하기와 소환 횟수 리셋 프로토콜 보내기가 들어간다.
			//_HandleBuyCoin();
			//ILotteryManager_.Instance.ResetAdvancedSummonDiscount_HeroSummon(OnHandleBuyCoin);
		}
	}

	/// <summary>
	/// 두번째 재화 버튼 클릭
	/// </summary>
	public void OnClickPlusBt_GoodsB()
	{
		if (!CanUseBt())
			return;

		// 고급소환 할인율 이벤트 적용 때문에 바로가기 이전에 확인하기와 소환 횟수 리셋 프로토콜 보내기가 들어간다.
		//IShortcutManager_.Instance.GoToShopUi(ShortcutIndexer.crystalShop);
	}

	/// <summary>
	/// 세번째 재화 버튼 클릭
	/// </summary>
	public void OnClickPlusBt_GoodsC()
	{
		if (!CanUseBt())
			return;

		if (_currGoodsTypeC == DashboardGoodsType.Food)
		{
			//--GuiManager.Instance.ShowPopup(UiId.PurchaseStaminaPopUpUi, new ChargeStaminaUiParam(IDailyLimitManager_.Instance.staminaChargeCnt));
		}
		else if (_currGoodsTypeC == DashboardGoodsType.BossTicket)
		{
		}
	}

	public void OnClickLegionSkillBt()
	{
		if (!CanUseBt())
			return;
	}

	public void OnClickPortrait()
	{
	}

	public void OnClickPlayerName()
	{
	}

	public void OnHandleBuyCoin()
	{
	}

	public void OnHandleBuyRuby()
	{
	}

	public void OnHandleEscape()
	{
		MainFrame.Instance.HandleEscapeKey(true);
	}

	
	string _GetGoodsSpriteName(DashboardGoodsType goodsType)
	{
		GoodsTypeSpritePair pair = _goodsTypeSpriteNames.Find(s => s.type == goodsType);
		if (pair != null)
			return pair.spriteName;
		
		FrDebug.Error("Cannot find SpriteName for the Goods:" + goodsType.ToString());
		return @"White";
	}
    /*--
	string _BuildFeeQuantityString(EntranceFeeType feeType)
	{
		if(feeType == EntranceFeeType.BossTicket)
		{
			int cnt = IItemManager_.Instance.GetStackItemQuantity(GameConst.BossTicketItemId);
			return I18N.Number(cnt);
		}

		long timeToNext = 0, timeToMax = 0;

		EntranceFeeStorageStatus storage = IDailyLimitManager_.Instance.GetEntranceFeeStatus(feeType);

        if (storage != null)
        {
            // fee의 통합 으로 인한 db 작업 
            int staminaMax = GameConst.StaminaMax;
            int finalPnt = storage.now;

            switch (feeType)
            {
                case EntranceFeeType.Food:
                    {
                        if (finalPnt < staminaMax)
                            finalPnt = storage.GetNormalized(GameConst.StaminaMax, GameConst.Stamina1StepTime.Ticks, out timeToNext, out timeToMax).now;
                        break;
                    }
                //case EntranceFeeType.BloodCrystal:
                //    {
                //        if (finalPnt < staminaMax)
                //            finalPnt = storage.GetNormalized(GameConst.StaminaMax, staminaIncTime, out timeToNext, out timeToMax).now;
                //        break;
                //    }
                //case EntranceFeeType.EvilCrystal:
                //    {
                //        staminaIncTime = (int)IPlayerManager_.Instance.GetServerStatus().stamina3IncTime;
                //        if (finalPnt < staminaMax)
                //            finalPnt = storage.GetNormalized(GameConst.StaminaMax, staminaIncTime, out timeToNext, out timeToMax).now;
                //        break;
                //    }
            }

            string steminaText = string.Empty;
            steminaText = string.Format(@"{0} / {1}", finalPnt, staminaMax);

			if (finalPnt < staminaMax)
			{
				steminaText += string.Format(@"\n[cccccc]{0}", DateUtil.FormatTimeLeft_HMMSS(timeToNext));
            }
            return steminaText;
        }
        
        //FrDebug.Error("Cannot Build Quantity String For The Goods:" + feeType.ToString());
        return @"N/A";
	}
    --*/

	public string GetGoodsQuantityText(DashboardGoodsType goodsType)
	{
        return string.Empty;
        /*--
		switch (goodsType)
		{
			case DashboardGoodsType.Gold:
				return I18N.Number(IPlayerManager_.Instance.GetPlayerData().gold - _tempConsumedGold);
			case DashboardGoodsType.GuildCoin:
				return I18N.Number(IPlayerManager_.Instance.GetPlayerData().guildCoin);
			case DashboardGoodsType.AncientCoin:
				return I18N.Number(IPlayerManager_.Instance.GetPlayerData().ancientCoin);
			case DashboardGoodsType.Gem:
				return I18N.Number(IPlayerManager_.Instance.GetPlayerData().cash);
			case DashboardGoodsType.Food:
				return _BuildFeeQuantityString(EntranceFeeType.Food);
			case DashboardGoodsType.BloodCrystal:
				return _BuildFeeQuantityString(EntranceFeeType.Food);
			case DashboardGoodsType.EvilCrystal:
				return _BuildFeeQuantityString(EntranceFeeType.Food);
			case DashboardGoodsType.BossTicket:
				return _BuildFeeQuantityString(EntranceFeeType.BossTicket);
			default:
				FrDebug.Error("Cannot Build Quantity String For The Goods:" + goodsType.ToString());
				return @"N/A";
		}
        --*/
	}

	public void SetTitle(string title)
	{
		_title.text = title;
	}

	public void SetInterLocking(bool interLocking)
	{
		var coms = this.gameObject.GetComponentsInChildren<UISmartButton>();
		foreach (var com in coms)
			com.buttonEnabled = !interLocking;
	}

}


public class DashboardModification
{
	public string title;
	public DashboardLayoutType layout;
	public DashboardOpacity backFrameType;
	public DashboardGoodsType goodsTypeA; // 첫번째 재화 타입
	public DashboardGoodsType goodsTypeB; // 두번째 재화 타입
	public DashboardGoodsType goodsTypeC; // 세번째 재화 타입

	public DashboardModification(string title)
	{
		this.title = title;
	}
	public DashboardModification(DashboardLayoutType newLayout, string title = null)
		:this(newLayout, DashboardOpacity.Opaque, DashboardGoodsType.Gold, DashboardGoodsType.Food, title)
	{
	}

	public DashboardModification(DashboardLayoutType newLayout, DashboardOpacity backFrameType, string title = null)
		:this(newLayout, backFrameType, DashboardGoodsType.Gold, DashboardGoodsType.Food, title)
	{
	}

	public DashboardModification(DashboardLayoutType newLayout, DashboardOpacity backFrameType, DashboardGoodsType goodsTypeA, string title = null)
		:this(newLayout, backFrameType, goodsTypeA, DashboardGoodsType.Food, title)
	{
	}

	public DashboardModification(DashboardLayoutType newLayout, DashboardOpacity backFrameType, DashboardGoodsType goodsTypeA, DashboardGoodsType goodsTypeC, string title = null)
	{
		this.layout = newLayout;
		this.backFrameType = backFrameType;
		this.goodsTypeA = goodsTypeA;
		this.goodsTypeC = goodsTypeC;
		this.title = title;
	}
}