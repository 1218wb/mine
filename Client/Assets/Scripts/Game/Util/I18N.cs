#define NO_CHECK_LOCALIZE // localize helper툴의 '로컬라이즈 안된 텍스트가 검색'에서 제외시킨다.
using UnityEngine;
using System.Collections;
using System.Collections.Generic;
using System.Globalization;
using System.Text.RegularExpressions;
using System;
using Basis.CDB;

public static class I18N
{
	[Flags]
	public enum TranslationOption
	{
		None = 0,
		AllowKeyAsValue = 1<<0, // 키를 값으로 사용 가능(DB검색 실패시, 키 자체를 리턴한다)
		SupressTransMaker = 1<<1, // 검증용 TransMaker를 리턴문자열에 추가하지 않는다
		//UseGuideLocalDB = 1<<2, // UI LocalDB 외에 GuideLocalDB도 사용한다.
		ReturnEmptyIfNoVaue = 1 << 3, // 값이 없으면 빈문자열을 리턴 (기본은 키값을 그대로 리턴함)
	}
	
	public const LangType DEFAULT_LANG = LangType.ENG;

	static LangType _currentLang = LangType.INVALID;

	public static LangType CurrentLang
	{
		get
		{
			return _currentLang;
		}
	}

	public static string Number(long n, SignPrefixType sign = SignPrefixType.Normal)
	{
		if ((sign == SignPrefixType.UsePlus && n > 0) || (sign == SignPrefixType.UsePlusFromZero && n >= 0))
			return string.Format("+{0:N0}", n);

		return string.Format("{0:N0}", n);
	}

	public static string Number(float n, SignPrefixType sign = SignPrefixType.Normal, int decimalPlaces=0)
	{
		if (n == (float)((int)n))
		{
			return Number((int)n);
		}
		else
		{
			if ((sign == SignPrefixType.UsePlus && n > 0) || (sign == SignPrefixType.UsePlusFromZero && n >= 0))
			{
				string form = (decimalPlaces > 0) ? string.Format("+{{0:N{0}}}", decimalPlaces) : "+{0:N}";
				return string.Format(form, n);
			}
			else
			{
				string form = (decimalPlaces > 0) ? string.Format("{{0:N{0}}}", decimalPlaces) : "{0:N}";
				return string.Format(form, n);
			}
		}
	}

	public static string Number(double n, SignPrefixType sign = SignPrefixType.Normal, int decimalPlaces = 0)
	{
		if (n == (double)((int)n))
		{
			return Number((int)n);
		}
		else
		{
			if ((sign == SignPrefixType.UsePlus && n > 0) || (sign == SignPrefixType.UsePlusFromZero && n >= 0))
			{
				string form = (decimalPlaces > 0) ? string.Format("+{{0:N{0}}}", decimalPlaces) : "+{0:N}";
				return string.Format(form, n);
			}
			else
			{
				string form = (decimalPlaces > 0) ? string.Format("{{0:N{0}}}", decimalPlaces) : "{0:N}";
				return string.Format(form, n);
			}
		}
	}

	public static string NumberWithFormat(string form, long n)
	{
		return string.Format(form, Number(n));
	}

	const long K = 1000;
	const long M = 1000000;
	const long B = 1000000000;
	const long T = 1000000000000;

	public static string ToMoneyString(this long money, bool useKMBT = true)
	{
		double f = money;// / 100;
		//if (f < M)
		//	return f.ToString("#,##0.##");
		if (money < M || !useKMBT)
			return money.ToString("#,##0");
		else if (f < B)
		{
			f /= K;
			return f.ToString("0.##K");
		}
		else if (f < T)
		{
			f /= M;
			return f.ToString("0.##M");
		}
		else
		{
			f /= B;
			return f.ToString("0.##B");
		}
	}

	public static string ToMoneyStringKMBT(this long money, long baseChips)
	{
		//if (baseChips < 100*K)
		//	return string.Format(CultureInfo.InvariantCulture, "{0:0,0}", money);

		//char symbol = 'K';
		//long div = K;

		//if (baseChips < 100 * B)
		//{
		//	symbol = 'M';
		//	div = M;
		//}
		//else if (baseChips < 100 * T)
		//{
		//	symbol = 'B';
		//	div = B;
		//}
		//else
		//{
		//	symbol = 'T';
		//	div = T;
		//}

		if (baseChips < K)
			return string.Format(CultureInfo.InvariantCulture, "{0:#,0}", money);

		char symbol = 'K';
		long div = K;

		if (baseChips < M)
		{

		}
		else if (baseChips < B)
		{
			symbol = 'M';
			div = M;
		}
		else if (baseChips < T)
		{
			symbol = 'B';
			div = B;
		}
		else
		{
			symbol = 'T';
			div = T;
		}

		// 단위보다 작은 금액은 "0.5K"나 "0K"처럼 보이지 않도록 그대로 표시한다.
		if (Math.Abs(money) < div)
			return string.Format(CultureInfo.InvariantCulture, "{0:#,0}", money);

		//return string.Format((lower == 0) ? "{0:#,##0}{2}" : "{0:#,##0}.{1}{2}", upper, lower2==0 ? lower1 : , symbol);
		return string.Format(CultureInfo.InvariantCulture, "{0:#,0.###}{1}", (double)money/div, symbol);
	}

	// 소수 둘째 자리까지 버림으로 표시한다. 예) 1,050 -> 1.05K, 1,500 -> 1.5K, 1,000 -> 1K
	static string formatKMBT(long money, long div, char symbol)
	{
		long whole = money / div;
		long frac = (money % div) * 100 / div;
		if (frac == 0)
			return string.Format(CultureInfo.InvariantCulture, "{0}{1}", whole, symbol);
		if (frac % 10 == 0)
			return string.Format(CultureInfo.InvariantCulture, "{0}.{1}{2}", whole, frac / 10, symbol);
		return string.Format(CultureInfo.InvariantCulture, "{0}.{1:D2}{2}", whole, frac, symbol);
	}

	//public static string FormatKMBTWith1Digit(char symbol, long upper, long lower)
	//{
	//}

	public static string ToMoneyStringKMBT(this long money)
	{
		

		long daller = money;// / 100;

		// 기존 코드는 소수부를 두 자리로 맞추지 않아 1,050이 "1.5K"로 표시됐다.
		if (daller < K)
			return string.Format("{0}", daller);
		else if (daller < M)
			return formatKMBT(daller, K, 'K');
		else if (daller < B)
			return formatKMBT(daller, M, 'M');
		else if (daller < T)
			return formatKMBT(daller, B, 'B');
		else
			return formatKMBT(daller, T, 'T');
	}

	public static string NumberWithKMG(float f)
	{
		if (f < 1000)
			return f.ToString("F0");
		else if (f < 1000000f)
			return string.Format("{0}K", (f * 0.001f).ToString("0.00"));
		else if (f < 1000000000f)
			return string.Format("{0}M", (f * 0.000001f).ToString("0.00"));
		else
			return string.Format("{0}G", (f * 0.000000001f).ToString("0.00"));
	}

	/// <summary>
	/// KMG표기로 출력한다. 주의: showFloatingPoint = false이면 결과값에서 소수점이하는 '버림'처리한다.
	/// </summary>
	public static string NumberWithKMG(long n, bool showFloatingPoint)
	{
		if (n < 1000)
			return n.ToString();
		else if (n < 1000000)
		{
			if (showFloatingPoint)
				return string.Format("{0}K", ((double)n * 0.001).ToString("0.00"));
			else
				return string.Format("{0}K", n / 1000);
		}
		else if (n < 1000000000)
		{
			if (showFloatingPoint)
				return string.Format("{0}M", ((double)n * 0.000001).ToString("0.00"));
			else
				return string.Format("{0}M", n / 1000000);
		}
		else
		{
			if (showFloatingPoint)
				return string.Format("{0}G", ((double)n * 0.000000001).ToString("0.00"));
			else
				return string.Format("{0}G", n / 1000000000);
		}
	}
	public static string NumberWithByteSuffix(long n)
	{
		if (n < 1024)
			return string.Format("{0}Bytes", n);
		else if (n < 1024*1024)
			return string.Format("{0}KB", n/1024);
		else if (n < 1024*1024*1024)
			return string.Format("{0}MB", n/(1024*1024));

		return string.Format("{0}GB", n/(1024*1024*1024));
	}

	public enum NumberType
	{
		K,
		M,
		B,
		T,
	}

	// KMBT표기로 출력하며 소수점 2자리 까지 반올림, 올림, 버림 없이 표시한다.
	public static string NumberWithKMBT(NumberType type, long number)
	{
		double baseNumber = 0.000001;
		string measurement = string.Empty;

		switch (type)
		{
			case NumberType.K: baseNumber = 0.001; measurement = "K"; break;
			case NumberType.M: baseNumber = 0.000001; measurement = "M"; break;
			case NumberType.B: baseNumber = 0.000000001; measurement = "B"; break;
			case NumberType.T: baseNumber = 0.000000000001; measurement = "T"; break;
		}

		double resultNumber = Math.Truncate((number * baseNumber) * 100) / 100;

		return string.Format("{0:N2}", resultNumber) + measurement;
	}

	/// <summary>
	/// key에 해당하는 번역텍스트를 얻는다.
	/// </summary>
	/// <param name="key"></param>
	/// <param name="allowKeyAsValue">로컬DB에 키가 없는 경우 키 자체를 최종값으로 사용하는 걸 허용한다('번역됨' 마커를 붙여준다).</param>
	public static string Translate(string key, TranslationOption option = TranslationOption.None)
	{
		bool allowKeyAsValue = (option & TranslationOption.AllowKeyAsValue) != 0;
		bool supressTransMaker = (option & TranslationOption.SupressTransMaker) != 0;

		// 입력키가 null인 경우
		if (string.IsNullOrEmpty(key))
			return (allowKeyAsValue && FrApplication.UseTranslatedMaker && !supressTransMaker) ? (I18N.TranslatedMarker + string.Empty + I18N.TranslatedEndMarker) : key;

		int keyHash = (int)CRC32.GetHash(key);
		LocalizeDef def = UiLocalCDB.Instance.FindDef(keyHash);

		//// UiLocalDB에 없으면 Extra LocalDB에서 시도
		//if (def == null && useExtraDBs != 0)
		//	def = _TryTranslateWithExtraDBs(keyHash, useExtraDBs);

		// 키자체가 DB에 등록되지 않은 경우엔 TransMaker를 붙이지 않는다.
		if (def == null)
		{
			if ((option & TranslationOption.ReturnEmptyIfNoVaue) != 0)
				return string.Empty;
			return (allowKeyAsValue && FrApplication.UseTranslatedMaker && !supressTransMaker) ? (I18N.TranslatedMarker + key + I18N.TranslatedEndMarker) : key;
		}
		
		// 값은 없으나 키는 있는 경우 TarnsMakerSemi를 붙여둔다.
		if (string.IsNullOrEmpty(def.Text))
		{
			if ((option & TranslationOption.ReturnEmptyIfNoVaue) != 0)
				return string.Empty;
			return (allowKeyAsValue && FrApplication.UseTranslatedMaker && !supressTransMaker) ? (I18N.TranslatedMarker + key + I18N.TranslatedEndMarker) : (I18N.SemiTranslatedMarker + key + I18N.TranslatedEndMarker);
		}

		// 값이 있는 경우
		if (FrApplication.UseTranslatedMaker && !supressTransMaker)
		{
			return I18N.TranslatedMarker + def.Text + I18N.TranslatedEndMarker; 
		}
		else
		{
			return def.Text;
		}

		//if (localizeDBInit == false)
		//{
		//	ChangeLanguage(ClientSettings.Instance._langType);
		//	localizeDBInit = true;
		//}

		//string transTotal = source;
		//var exp = new Regex(@"[ㄱ-ㅎ|가-힣]+[ㄱ-ㅎ|가-힣|a-z|A-Z|0-9|_]*");
		//var match = exp.Match(source);
		////Log.w(match.Value);
		//if (!string.IsNullOrEmpty(match.Value))
		//{
		//	LocalizeDef def = LocalizeDB.Inst.FindDef((int)CRC32.GetHash(match.Value));
		//	if (def == null || string.IsNullOrEmpty(def.text))
		//		transTotal = source.Replace('_', ' ');
		//	else
		//		transTotal = source.Replace(match.Value, def.text);
		//}
		//return transTotal;
	}
	
	/// <summary>
	/// 지정한 Local DB에서 key에 해당하는 번역텍스트를 얻는다.
	/// </summary>
	/// <param name="db">번역에 사용될 로컬라이즈DB</param>
	/// <param name="key">키 문자열</param>
	/// <param name="allowKeyAsValue">로컬DB에 키가 없는 경우 키 자체를 최종값으로 사용하는 걸 허용한다('번역됨' 마커를 붙여준다).</param>
	public static string Translate<T>(T db, string key, TranslationOption option = TranslationOption.None) where T : ICDB<LocalizeDef>
	{
		bool allowKeyAsValue = (option & TranslationOption.AllowKeyAsValue) != 0;
		bool supressTransMaker = (option & TranslationOption.SupressTransMaker) != 0;

		if (string.IsNullOrEmpty(key))
			return (allowKeyAsValue && FrApplication.UseTranslatedMaker && !supressTransMaker) ? (I18N.TranslatedMarker + string.Empty + I18N.TranslatedEndMarker) : key;

		int keyHash = CRC32.GetHash(key);
		LocalizeDef def = db.FindDef(keyHash);

		//// UiLocalDB에 없으면 옵션여부에 따라 GuideLocalDB에서도 검색 시도
		//if (def == null && useExtraDBs != 0)
		//	def = _TryTranslateWithExtraDBs(keyHash, useExtraDBs);

		// 키자체가 DB에 등록되지 않은 경우엔 TransMaker를 붙이지 않는다.
		if (def == null)
		{
			if ((option & TranslationOption.ReturnEmptyIfNoVaue) != 0)
				return string.Empty;
			return (allowKeyAsValue && FrApplication.UseTranslatedMaker && !supressTransMaker) ? (I18N.TranslatedMarker + key + I18N.TranslatedEndMarker) : key;
		}

		// 값은 없으나 키는 있는 경우 TarnsMakerSemi를 붙여둔다.
		if (string.IsNullOrEmpty(def.Text))
		{
			if ((option & TranslationOption.ReturnEmptyIfNoVaue) != 0)
				return string.Empty;
			return (allowKeyAsValue && FrApplication.UseTranslatedMaker && !supressTransMaker) ? (I18N.TranslatedMarker + key + I18N.TranslatedEndMarker) : (I18N.SemiTranslatedMarker + key + I18N.TranslatedEndMarker);
		}

		// 값이 있는 경우
		if (FrApplication.UseTranslatedMaker && !supressTransMaker)
			return I18N.TranslatedMarker + def.Text + I18N.TranslatedEndMarker;
		else
			return def.Text;
	}

	
	///// <summary>
	///// 지정한 Local DB에서 keyHash로 번역텍스트를 얻는다.
	///// </summary>
	///// <param name="db">번역에 사용될 로컬라이즈DB</param>
	//public static string Translate<T>(T db, int hashKey) where T : DBInit<LocalizeDef>
	//{
	//	LocalizeDef def = db.FindDef(hashKey);
	//	if (def == null || string.IsNullOrEmpty(def.text))
	//		return string.Format("??({0},{1})", db.GetType().ToString(), hashKey);

	//	if (FrApplication.UseTranslatedMaker)
	//		return I18N.TranslatedMarker + def.text;
	//	else
	//		return def.text;
	//}

	///// <summary>
	///// UI Local DB에서 keyHash로 번역텍스트를 얻는다.
	///// </summary>
	//public static string Translate(int hashKey)
	//{
	//	return Translate(UiLocalDB.Inst, hashKey);
	//}

	//static LocalizeDef _TryTranslateWithExtraDBs(int keyHash, ExtraLocalDBUseFlags useExtraDBs)
	//{
	//	LocalizeDef def = null;
	//	if((useExtraDBs & ExtraLocalDBUseFlags.QuestLocalDB) != 0)
	//	{
	//		def = QuestLocalDB.Inst.FindDef(keyHash);
	//		if(def != null) return def;
	//	}
	//	if((useExtraDBs & ExtraLocalDBUseFlags.StageLocalDB) != 0)
	//	{
	//		def = QuestLocalDB.Inst.FindDef(keyHash);
	//		if(def != null) return def;
	//	}
	//	if((useExtraDBs & ExtraLocalDBUseFlags.CharNameLocalDB) != 0)
	//	{
	//		def = CharNameLocalDB.Inst.FindDef(keyHash);
	//		if(def != null) return def;
	//	}
	//	if((useExtraDBs & ExtraLocalDBUseFlags.CharStoryLocalDB) != 0)
	//	{
	//		def = CharStoryLocalDB.Inst.FindDef(keyHash);
	//		if(def != null) return def;
	//	}
	//	if((useExtraDBs & ExtraLocalDBUseFlags.SkillLocalDB) != 0)
	//	{
	//		def = SkillLocalDB.Inst.FindDef(keyHash);
	//		if(def != null) return def;
	//	}
	//	if((useExtraDBs & ExtraLocalDBUseFlags.MaterialItemLocalDB) != 0)
	//	{
	//		def = MaterialItemLocalDB.Inst.FindDef(keyHash);
	//		if(def != null) return def;
	//	}
	//	if((useExtraDBs & ExtraLocalDBUseFlags.EquipItemLocalDB) != 0)
	//	{
	//		def = EquipItemLocalDB.Inst.FindDef(keyHash);
	//		if(def != null) return def;
	//	}
	//	if((useExtraDBs & ExtraLocalDBUseFlags.GuideLocalDB) != 0)
	//	{
	//		def = GuideLocalDB.Inst.FindDef(keyHash);
	//		if(def != null) return def;
	//	}
	//	if((useExtraDBs & ExtraLocalDBUseFlags.DirectionLocalDB) != 0)
	//	{
	//		def = DirectionLocalDB.Inst.FindDef(keyHash);
	//		if(def != null) return def;
	//	}
	//	return null;
	//}

	/// <summary>
	/// 주어진 keyArgs방식의 json 문자열 배열를 이용하여 로컬라이즈를 한다.
	/// keyArgsJ는 주로 퀘스트에서 쓰이며 ["레벨{a}이상의 용병{0}개 보유", "10"] 형식의 json배열이다.
	/// 여기서 스태틱 인자 {0}은 이곳에서 두번째 인자로 바로 채워지며 다이나믹 인자 {a}는 이후에 quest의 goal.cnt로 대체된다.
	/// </summary>
	public static string TranslateKeyArgs<T>(T localDB, string keyArgsJ) where T : ICDB<LocalizeDef>
	{
		string[] keyArgs = FrUtil.JsonToObj<string[]>(keyArgsJ);
		return TranslateKeyArgs(localDB, keyArgs);
	}

	/// <summary>
	/// 주어진 keyArgs방식의 json 문자열 배열를 이용하여 로컬라이즈를 한다.
	/// keyArgsJ는 주로 퀘스트에서 쓰이며 ["레벨{a}이상의 용병{0}개 보유", "10"] 형식의 json배열이다.
	/// 여기서 스태틱 인자 {0}은 이곳에서 두번째 인자로 바로 채워지며 다이나믹 인자 {a}는 이후에 quest의 goal.cnt로 대체된다.
	/// </summary>
	public static string TranslateKeyArgs<T>(T localDB, string[] keyArgs) where T : ICDB<LocalizeDef>
	{
		if (keyArgs.Length == 0)
			return @"N/A";
		else
		{
			string form = I18N.Translate(localDB, keyArgs[0]); // 포메팅 문자열은 번역
			form = form.Replace(@"{a}", @"【a】");
			string[] args = keyArgs.RemoveAt(0);
			try
			{
				return string.Format(form, args);
			}
			catch (System.Exception e)
			{
				Debug.Log("Error: " + e.Message);
				return "Error: " + FrUtil.ObjToJson(keyArgs);
			}
		}
	}

	// 사전에 들어있는 언어들
	public static LangType[] _validLangTypes = new LangType[] { LangType.ENG, LangType.KOR, LangType.ARA };

	/// <summary>
	/// LocalizeDB에 들어있는 언어인가
	/// </summary>
	public static bool CanLocalizable(LangType lang)
	{
		return _validLangTypes.Exists(lang);
	}

	public static bool ChangeLanguage(LangType lang)
	{
		if (!CanLocalizable(lang))
			return false;

		if (_currentLang != LangType.INVALID && _currentLang == lang)
			return true;

		_currentLang = lang;

		if (_currentLang == LangType.INVALID)
			LocalizeCDBs.ChangeLang(LangType.ENG);
		else
			LocalizeCDBs.ChangeLang(_currentLang);
		
		CDBList.ReloadAll();
		// 에디터 DevTool에서 즉석으로 언어를 바꾸는 편의기능에 대한 예외처리.
#if UNITY_EDITOR
		//--if (ICharacterManager_.Instance != null)
		//--	ICharacterManager_.Instance.ClearCharDefCaches();
#endif
		System.GC.Collect();

		GameEvents.onLanguageChanged();
        DeviceConfig.Save();
		
		return true;
	}

	// '완벽 번역된 문자열 앞에 붙는 마커
	public static char TranslatedMarker = '\a';

	// 'DB에 키만 등록된 번역 문자열 앞에 붙는 마커
	public static char SemiTranslatedMarker = '\f';

	// 번역된 문자열 뒤에 붙는 마커
	public static char TranslatedEndMarker = '\v';

	// 번역되지 않은 문자열 출력시 표시자 (DB키도 없음)
	public static string UntranslatedIndicator = @"??";

	// 번역되지 않았으나 키는 존재할때 표시자
	public static string SemiTranslatedIndicator = @"?";

	public static string GetCurrentFileNameSuffix()
	{
		switch (_currentLang)
		{
			case LangType.INVALID:
			case LangType.ENG:
			default:
				return @"Eng";
			case LangType.FRE:
				return @"Fre";
			case LangType.GER:
				return @"Ger";
			case LangType.ARA:
				return @"Ind";
			case LangType.JPN:
				return @"Jpn";
			case LangType.KOR:
				return @"Kor";
			case LangType.POR:
				return @"Por";
			case LangType.RUS:
				return @"Rus";
			case LangType.SCN:
				return @"Scn";
			case LangType.SPA:
				return @"Spa";
			case LangType.TCN:
				return @"Tcn";
			case LangType.THA:
				return @"Tha";
			case LangType.VIE:
				return @"Vie";
		}
	}

	public static string DisplayWithOrdinalSuffix(this int num)
	{
		if (num.ToString().EndsWith("11")) return num.ToString() + "th";
		if (num.ToString().EndsWith("12")) return num.ToString() + "th";
		if (num.ToString().EndsWith("13")) return num.ToString() + "th";
		if (num.ToString().EndsWith("1")) return num.ToString() + "st";
		if (num.ToString().EndsWith("2")) return num.ToString() + "nd";
		if (num.ToString().EndsWith("3")) return num.ToString() + "rd";
		return num.ToString() + "th";
	}
}
