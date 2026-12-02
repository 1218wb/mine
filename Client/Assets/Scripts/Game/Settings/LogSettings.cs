#define NO_CHECK_LOCALIZE // localize helper툴의 '로컬라이즈 안된 텍스트가 검색'에서 제외시킨다.
using UnityEngine;
using System;
using System.Collections.Generic;
using System.Linq;

//public class LogCat
//{
//	public static readonly string InvalidLogCat = "InvalidLogCat";
//	public static readonly string DamageCalculation = "DamageCalculation";
//	public static readonly string SfxUtil = "SfxUtil";
//	public static readonly string Net = "Net";
//	public static readonly string TextureLoader = "TextureLoader";
//	public static readonly string AssetBundleTest = "AssetBundleTest";
//	public static readonly string Sound = "Sound";
//	public static readonly string MoveUi = "MoveUi";
//	public static readonly string DbLoadTime = "DbLoadTime";
//	public static readonly string CharacterStat = "CharacterStat";
//	public static readonly string DebugUI = "DebugUI";
//	public static readonly string PathFind = "DebugPathFind";
//}

[System.Flags]
public enum FrLogTagFlags
{
	//{{ 시스템
	Default = 1 << 0,
	Net = 1 << 1,
	SfxUtil = 1 << 2,
	DamageCalculation = 1 << 3,
	TextureLoader = 1 << 4,
	AssetBundleTest = 1 << 5,
	Sound = 1 << 6,
	MoveUi = 1 << 7,
	DBLoadTime = 1 << 8,
	CharacterStat = 1 << 9,
	DebugUI = 1 << 10,
	PathFind = 1 << 11,
	UUnit = 1 << 12,
	Noti = 1 << 13,
	Login = 1 << 14,
	SkillAction = 1 << 15,
	Scenario = 1 << 16,
	Tutorial = 1 << 17,
	Purchase = 1<<18,
	//}}

	//{{ 컨텐츠 관련
	ChatMainUi = 1 << 20,
	//}}

	//주의: 32개 Flag로 부족하면 long형 enum으로 바꾸세요 /ukyang
}

public class LogTags
{
	public static LogTag Default = new FrLogTag(FrLogTagFlags.Default);
	public static LogTag Net = new FrLogTag(FrLogTagFlags.Net);
	public static LogTag SfxUtil = new FrLogTag(FrLogTagFlags.SfxUtil);
	public static LogTag DamageCalculation = new FrLogTag(FrLogTagFlags.DamageCalculation);
	public static LogTag TextureLoader = new FrLogTag(FrLogTagFlags.TextureLoader);
	public static LogTag AssetBundleTest = new FrLogTag(FrLogTagFlags.AssetBundleTest);
	public static LogTag Sound = new FrLogTag(FrLogTagFlags.Sound);
	public static LogTag MoveUi = new FrLogTag(FrLogTagFlags.MoveUi);
	public static LogTag DBLoadTime = new FrLogTag(FrLogTagFlags.DBLoadTime);
	public static LogTag CharacterStat = new FrLogTag(FrLogTagFlags.CharacterStat);
	public static LogTag DebugUI = new FrLogTag(FrLogTagFlags.DebugUI);
	public static LogTag PathFind = new FrLogTag(FrLogTagFlags.PathFind);
	public static LogTag UUnit = new FrLogTag(FrLogTagFlags.UUnit);
	public static LogTag Noti = new FrLogTag(FrLogTagFlags.Noti);
	public static LogTag Login = new FrLogTag(FrLogTagFlags.Login);
	public static LogTag SkillAction = new FrLogTag(FrLogTagFlags.SkillAction);
	public static LogTag Scenario = new FrLogTag(FrLogTagFlags.Scenario);
	public static LogTag Tutorial = new FrLogTag(FrLogTagFlags.Tutorial);
	public static LogTag Purchase = new FrLogTag(FrLogTagFlags.Purchase);

	public static LogTag ChatMainUi = new FrLogTag(FrLogTagFlags.ChatMainUi);
}
public class FrLogTag : LogTag
{
	public FrLogTag(FrLogTagFlags flag)
		: base((int)flag, flag.ToString())
	{
	}
}


public class LogSettings : MonoBehaviour
{
	static LogSettings _Instance;
	public static LogSettings Instance
	{
		get
		{
			if (_Instance == null)
				_Instance = FrUtil.LoadSettingsByName<LogSettings>(@"LogSettings");

			return _Instance;
		}
	}
	
	public bool _enableLog;

	[EnumFlagAttributeEx]
	public FrLogTagFlags _tagFlags;


}