using UnityEngine;
using System.Collections;
using UnityEngine.Rendering;

// Battle 시각요소 관련 세팅.
// Instance화되지 않는다.
public class ViewSettings : MonoBehaviour
{
	static ViewSettings _Instance;
	public static ViewSettings Instance
	{
		get
		{
			if (_Instance == null)
				_Instance = FrUtil.LoadSettingsByName<ViewSettings>(@"ViewSettings");

			return _Instance;
		}
	}
	//public static ViewSettings Instance
	//{
	//	get { return GameSettings.Instance._viewSettings; }
	//}

	[Header("공통 리소스■■■■■■■■■■■■■■■■■■■")]
	public CommonSt Common;

	[System.Serializable]
	public struct CommonSt
	{
		[Header("[초상화 마스킹용 텍스쳐]")]
		public Texture2D PortraitMaskTex;
		[Space(5)]
		[Header("[티어진급 색상]")]
		public Color LeagueTierPromoteColor;
		[Header("[티어유지 색상]")]
		public Color LeagueTierKeepColor;
		[Header("[티어강등 색상]")]
		public Color LeagueTierRelegateColor;
		[Space(5)]
		[Header("[예약버튼 기본색상]")]
		public Color ReserveBtDefaultColor;
		[Header("[예약버튼 FOLD색상]")]
		public Color ReserveBtFoldColor;
		[Header("[예약버튼 CALL색상]")]
		public Color ReserveBtCallColor;
		[Header("[예약버튼 BET색상]")]
		public Color ReserveBtBetColor;
		[Space(5)]
		[Header("[스테이지별 칩종류(Bet,Pot1,Pot2)]")]
		public string[] ChipSpritesForStages;
		[Space(5)]
		[Header("[팝업시 BGM볼륨 (0 ~ 1 사이)]")]
		public float BgmVolumeOnPopup;
	}
	
	//[System.Serializable]
	//public struct CaptionTextColors
	//{
	//	public Color enabledBlue;
	//	public Color disabledRed;
	//	public Color lootingLocationOnChat;
	//	public Color enabledExclusiveGearSkill;		// 영웅전용장비 스킬 활성화 텍스트 색상
	//	public Color disabledExclusiveGearSkill;	// 영웅전용장비 스킬 비활성화 텍스트 색상
	//}
	//[Header("캡션 텍스트 색상 모음■■■■■■■■■■■■■■■■■■■")]
	//public CaptionTextColors captionTextColors;

	//[System.Serializable]
	//public struct ChatColors
	//{
	//}

	//[System.Serializable]
	//public struct Inven
	//{
	//	public Color[] rarityFrameColors;
	//	public Color[] rarityNameColors;
	//	//public Color rewardEntrySilverColor;
	//	//public Color rewardEntryGoldColor;
	//	public Color rewardEntryEntranceFeeColor;
	//	public Color[] promoteFrameColor;
	//	public Color[] promoteCharNameColor;

	//	[Space(5)]
	//	[Header("재화 등급별 컬러 2단계용 (길드코인, 아레나코인, 군단경험치)■■■■■■■■■■■")]
	//	public Color[] rewardTwoStepGradeColors;
	//	[Header("재화 등급별 컬러 3단계용 (루비)■■■■■■■■■■■")]
	//	public Color[] rewardThreeStepGradeColors;
	//	[Header("재화 등급별 컬러 4단계용 (골드)■■■■■■■■■■■")]
	//	public Color[] rewardFourStepGradeColors;

	//	public Color[] rewardEntryGoldFrameColors { get { return rewardFourStepGradeColors; }  }
	//	public Color[] rewardEntryCrystalFrameColors { get { return rewardThreeStepGradeColors; } }
	//	public Color[] rewardEntryGuildCoinColors { get { return rewardTwoStepGradeColors; } }
	//	public Color[] rewardEntryArenaCoinColors { get { return rewardTwoStepGradeColors; } }
	//	public Color[] rewardEntryPlayerExpColors { get { return rewardTwoStepGradeColors; } }

	//	//[Space(5)]
	//	//[Header("리워드 재화 수량 등급별 범위 ■■■■■■■■■■■■■■■■■■■")]
	//	//public RangePair[] rewardEntryGoldQuantityRanges;
	//	//public RangePair[] rewardEntryCrystalQuantityRanges;
	//	//public RangePair[] rewardEntryGuildCoinQuantityRanges;
	//	//public RangePair[] rewardEntryArenaCoinQuantityRanges;
	//	//public RangePair[] rewardEntryPExpQuantityRanges;

	//	[Space(5)]
	//	public Color disabledIconColor;


	//	[Space(5)]
	//	[Header("보석슬롯색상■■■■■■■■■■■■■■■■■■■")]
	//	public Color redJewelSlotColor;
	//	public Color yellowJewelSlotColor;
	//	public Color blueJewelSlotColor;
	//	public Color whiteJewelSlotColor;
	//	public Color greenJewelSlotColor;
	//	public Color purpleJewelSlotColor;
	//	public Color skyBlueJewelSlotColor;
	//	public Color orangeJewelSlotColor;

	//       [Space(5)]
	//       [Header("적성슬롯색상■■■■■■■■■■■■■■■■■■■")]
	//       public Color jobExplorerColor;
	//       public Color jobGladiatorColor;
	//       public Color jobDragonSlayerColor;
	//       public Color jobConquerorColor;

	//	[Space(5)]
	//	[Header("영웅태생 등급색상(None,일반,희귀,전설)■■■■■■■■■■■■■■■■■■■")]
	//	public Color[] birthGradeColors;
	//	public Color[] birthGradeTextColors;

	//	[Space(5)]
	//	[Header("조각 게이지 색상■■■■■■■■■■■■■■■■■■■")]
	//	public Color soulGaugeColor;
	//	public Color maxSoulGaugeColor;

	//	public void updateItemColor(int rarity, UISprite frame, UILabel name)
	//	{
	//		if (frame) frame.color = rarityFrameColors[rarity];
	//		if (name) name.color = rarityNameColors[rarity];
	//	}

	//	public void updateCharColor(int rarity, UISprite frame, UILabel name)
	//	{
	//		if (frame) frame.color = promoteFrameColor[rarity];
	//		if (name) name.color = promoteCharNameColor[rarity];
	//	}

	//	public Color GetSoulItemColor(int birthGrade, bool isText)
	//	{
	//		return isText ? birthGradeTextColors[birthGrade] : birthGradeColors[birthGrade];
	//	}

	//	//public void updateCharJobTypeFrame(JobType jobType , UISprite frame)
	//	//{
	//	//	if (frame != null)
	//	//	{
	//	//		if (jobType == JobType.None)
	//	//		{
	//	//			frame.spriteName = HeroPromote.jobFrames[0];
	//	//		}
	//	//		else
	//	//		{
	//	//			frame.spriteName = HeroPromote.jobFrames[(int)jobType - 1];
	//	//		}
	//	//	}

	//	//}



	//	// rewardentry gold frame color
	//	public void updateRewardGoldFrame(int nGrade, UISprite frame)
	//       {
	//		updateRewardGoodsFrame(nGrade, rewardEntryGoldFrameColors,  frame);
	//	}

	//	// rewardentry crystal frame color
	//	public void updateRewardCrystalFrame(int nGrade, UISprite frame)
	//       {
	//		updateRewardGoodsFrame(nGrade, rewardEntryCrystalFrameColors, frame);
	//	}

	//	// rewardentry guildcoin frame color
	//	public void updateRewardGuildCoinFrame(int nGrade, UISprite frame)
	//       {
	//		updateRewardGoodsFrame(nGrade, rewardEntryGuildCoinColors, frame);
	//	}

	//	// rewardentry arenacoin frame color
	//	public void updateRewardArenaCoinFrame(int nGrade, UISprite frame)
	//       {
	//		updateRewardGoodsFrame(nGrade, rewardEntryArenaCoinColors, frame);
	//	}

	//	// rewardentry pexp frame color
	//	public void updateRewardPexpFrame(int nGrade, UISprite frame)
	//       {
	//		updateRewardGoodsFrame(nGrade, rewardEntryPlayerExpColors, frame);
	//	}

	//	private void updateRewardGoodsFrame(int nGrade, Color[] colors, UISprite frame)
	//	{
	//		nGrade = System.Math.Max(0, nGrade);
	//		nGrade = System.Math.Min(colors.Length - 1, nGrade);

	//		if (frame) frame.color = colors[nGrade];
	//	}
	//}
	//[Space(5)]
	//public Inven inven;

	//[Space(5)]
	//[Header("연맹 깃발 색상표■■■■■■■■■■■■■■■■■■■")]
	//public Color[] guildFlagColors;

	//[System.Serializable]
	//public struct PreloadResources
	//{
	//	public Texture white;
	//}
	//[Space(5)]
	//public PreloadResources preloadResources;

	//[System.Serializable]
	//public struct AmbientSettings
	//{
	//	public AmbientSetting portraitAmbient;
	//}
	//[Space(5)]
	//public AmbientSettings ambientSettings;


	//[System.Serializable]
	//public struct Sounds
	//{
	//	public string volumeChangeTestSoundId;
	//}
	//[Space(5)]
	//public Sounds sounds;

	//[System.Serializable]
	//public struct TimeColor
	//{
	//	public Color[] arenaTimeColor;

	//	public void updateArenaTimeColor(int nGrade, UILabel label)
	//	{
	//		if (arenaTimeColor.Length <= 0)
	//			return;

	//		nGrade = System.Math.Max(0, nGrade);
	//		nGrade = System.Math.Min(arenaTimeColor.Length - 1, nGrade);

	//		if (label) label.color = arenaTimeColor[nGrade];
	//	}
	//}
	//[Space(5)]
	//public TimeColor timeColor;

	//[System.Serializable]
	//public struct SystemColor
	//{
	//	public string key;
	//	public Color color;
	//}

	//[System.Serializable]
	//public struct SystemColors
	//{
	//	public SystemColor[] colors;

	//	public Color FindColor(string key)
	//	{
	//		var systemColor = colors.Find(x => x.key == key);
	//		if (systemColor.key.Length == 0)
	//			return Color.white;
	//		return systemColor.color;
	//	}

	//	public string FindColorHex(string key)
	//	{
	//		Color color = FindColor(key);
	//		string hex = ((int)(color.r * 255)).ToString(@"X2") + ((int)(color.g * 255)).ToString(@"X2") + ((int)(color.b * 255)).ToString(@"X2");
	//		return hex;
	//	}
	//}

	//[Space(5)]
	//public SystemColors systemColors;

	//[System.Serializable]
	//public struct LostTower
	//{
	//	public Color[] slateColors; // 0:ATK석판, 1:DEF석판, 2:HP석판
	//	public Color[] slateFlashColors;
	//	public Color[] difficultyColors;
	//}
	//[Space(5)]
	//public LostTower lostTower;

	[System.Serializable]
	public struct CommonScrollViewFactor
	{
		public float scrollWheelFactor;
		public float momentumAmount;
		public float momentumDampingFactor;
	}
	[Space(5)]
	public CommonScrollViewFactor[] commonScrollViewFactors;

	//   [System.Serializable]
	//public struct Arena
	//{
	//	public Color[] tierColors; // 티어 색깔
	//}

	//   [Space(5)]
	//   public Arena arena;

	//[Space(5)]
	//[Header("모델 카메라 속성■■■■■■■■■■■■■■■■■■■")]
	//public ModelCamAttrib[] modelCamAttribs;

	//[System.Serializable]
	//public class ModelCamAttrib
	//{
	//	public string name;
	//	public Vector3 lookPos;
	//	public Vector3 lookRot;
	//	public float fov;
	//	public float zoomFov;
	//	public float zoomDist;
	//	[Header("zoomDist를 추가보정 - 모델 콜라이더 두께 적용비율")]
	//	public float zoomDistExtra;
	//}
	//[Header("모델 카메라 줌 상태시 스프링 강도")]
	//public float zoomedCamSpringStrength = 20;
	//[Header("모델 카메라 줌 상태시 DyningAnim시 카메라 높이")]
	//public float zoomedCamLookYPosOnDyingAnim = 0;

	//   [System.Serializable]
	//   public struct HemisphereAndRimLightColor
	//   {
	//       public Color skyColor;
	//       public Color groundColor;
	//       [Range(1.0f, 3.0f)]
	//       public float colorPower;
	//       public Color rimColor;
	//   }

	//   [Space(5)]
	//[Header("Hemisphere 컬러 세팅 ■■■■■■■■■■■■■■■■■■■")]
	//   public HemisphereAndRimLightColor hemisphereAndRimLightColor;

	//   [System.Serializable]
	//   public struct GachaColor
	//   {
	//       public Color starRed;
	//       public Color starGreen;
	//       public Color starBlue;
	//   }

	//   [Space(5)]
	//   [Header("가챠 컬러 세팅 ■■■■■■■■■■■■■■■■■■■")]
	//   public GachaColor gachaColor; 

	//public Vector3 GetModelCamPos(int index)
	//{
	//	if (index >= 0 && index < modelCamAttribs.Length)
	//		return modelCamAttribs[index].lookPos;
	//	return Vector3.zero;
	//}
	//public Quaternion GetModelCamRot(int index)
	//{
	//	if (index >= 0 && index < modelCamAttribs.Length)
	//		return Quaternion.Euler(modelCamAttribs[index].lookRot);
	//	return Quaternion.identity;
	//}
	//public ModelCamAttrib GetModelCamAttrib(int index)
	//{
	//	if (index >= 0 && index < modelCamAttribs.Length)
	//		return modelCamAttribs[index];
	//	return modelCamAttribs[0];
	//}

	[Space(5)]
	[Header("버튼 OnPressing이벤트 발생 가속정보■■■■■■■■■■■■■■■■■■■")]
	public ButtonAccelInfo[] buttonAccelInfos;

	//[Space(5)]
	//[Header("모델 콜라이더 속성■■■■■■■■■■■■■■■■■■■")]
	//public ModelColliderAttrib[] modelColliderAttribs;

	//[System.Serializable]
	//public class ModelColliderAttrib
	//{
	//	public string name;
	//	public float height;
	//	public float radius;
	//}

	//[Space(5)]
	//[Header("뱃지 프레임의 스프라이트 이름 ■■■■■■■■■■■■■■■■■■■")]
	//public BadgeSpriteInfo[] badgeSpriteInfos;

	//// 맞는 스프라이트 이름을 반환.만약 못 찾을 경우 string.Empty를 반환.
	//public string GetBadgeSpriteName(int badge)
	//{
	//	string badgeSpriteName = string.Empty;

	//	foreach (BadgeSpriteInfo info in badgeSpriteInfos)
	//	{
	//		if (info.badge == badge)
	//		{
	//			badgeSpriteName = info.spriteName;
	//			break;
	//		}
	//	}

	//	return badgeSpriteName;
	//}

	//[System.Serializable]
	//public struct QuestTicker
	//{
	//	public float lobbyTickerTime;
	//}

	//[Space(5)]
	//[Header("퀘스트 티커 시간 ■■■■■■■■■■■■■■■■■■■")]
	//public QuestTicker questTicker;


	//[System.Serializable]
	//public struct NpcTimeTicker
	//{
	//	public float npcNextAutoTime;
	//	public float npcTutorialAutoTime;
	//}

	//[Space(5)]
	//[Header("NPC대사 페이지 자동으로 넘어가는 시간 ■■■■■■■■■■■■■■■■■■■")]
	//public float npcDialogAutoNextTime;
	//public float tutorialDialogAutoNextTime;

	//[System.Serializable]
	//public class BadgeSpriteInfo
	//{
	//	public int badge;
	//	public string spriteName;
	//}
}
