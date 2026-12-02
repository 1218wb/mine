//#define SEPERATE_NAME_AND_CHAT

using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;

namespace Framework.Utils
{

	public enum BannedWordsCheckResult
	{
		OK = 0,
		BannedWordsFound, // 금칙어를 포함하고 있음
		WrongCharactersFound, // 특수문자등이 포함
		WrongWordsFound, // 완성되지 않는 단어 포함
	}

	public enum BannedWordsType
	{
		Name = 0,
		Chat = 1,
		_NumofTypes = 2
	}

	enum BannedWordsCheckType
	{
		Match = 0,
		Like = 1,
	}

	class BannedWordsDef
	{
		public int language;
		public BannedWordsType type;

		public BannedWordsCheckType checkType;
		public HashSet<string> bannedWords;
		public List<string> frontWildBannedWords; // 앞에 와일드카드 문자가 있는 금칙어들
		public List<string> rearWildBannedWords; // 뒤에 와일드카드 문자가 있는 금칙어들
		public List<string> bothSideWildBannedWords; // 앞뒤에
	}

	public class BannedWordsUtil
	{
		static private Dictionary<LangType, BannedWordsDef[]> bannedWords
		{
			get
			{
				if (_bannedWords == null)
				{
					_bannedWords = new Dictionary<LangType, BannedWordsDef[]>();
					initBannedWords();
				}
				return _bannedWords;
			}
		}

		static private Dictionary<LangType, BannedWordsDef[]> _bannedWords;

		public static void initBannedWords()
		{
			LoadFromAsset();
		}

		private static bool LoadFromAsset()
		{
			/*
			public enum LangType
			{
				Eng = 0, // 영어
				Kor = 1, // 한국어
				Jpn = 2, // 일본어
				Scn = 3, // 간체
				Tcn = 4, // 번체
				Spa = 5, // 스페인어
				Ger = 6, // 독일어
				Fre = 7, // 프랑스어
				Rus = 8, // 러시아어
				Por = 9, // 포르투칼어
				Vie = 10, // 베트남어
				Tha = 11, // 태국어
				Ind = 12, // 인도네시아어
				Invalid = -1
			}
			 */

			bannedWords[LangType.ENG] = _LoadFromAsset(LangType.ENG, BannedWordsCheckType.Match, BannedWordsCheckType.Match);
			bannedWords[LangType.KOR] = _LoadFromAsset(LangType.KOR, BannedWordsCheckType.Like, BannedWordsCheckType.Like);
			bannedWords[LangType.ARA] = _LoadFromAsset(LangType.ARA, BannedWordsCheckType.Like, BannedWordsCheckType.Like);
			
			// 다른 언어는 언어 확장될 때 주석 수정 필요.
			bannedWords[LangType.JPN] = bannedWords[LangType.ENG];// _LoadFromAsset(LangType.JPN, BannedWordsCheckType.Like, BannedWordsCheckType.Like);
			bannedWords[LangType.SCN] = bannedWords[LangType.ENG];// _LoadFromAsset(LangType.SCN, BannedWordsCheckType.Like, BannedWordsCheckType.Like);
			bannedWords[LangType.TCN] = bannedWords[LangType.ENG];// _LoadFromAsset(LangType.TCN, BannedWordsCheckType.Like, BannedWordsCheckType.Like);
			bannedWords[LangType.SPA] = bannedWords[LangType.ENG];//_LoadFromAsset(LangType.SPA, BannedWordsCheckType.Match, BannedWordsCheckType.Match);
			bannedWords[LangType.GER] = bannedWords[LangType.ENG];//_LoadFromAsset(LangType.GER, BannedWordsCheckType.Match, BannedWordsCheckType.Match);
			bannedWords[LangType.FRE] = bannedWords[LangType.ENG];//_LoadFromAsset(LangType.FRE, BannedWordsCheckType.Match, BannedWordsCheckType.Match);
			bannedWords[LangType.RUS] = bannedWords[LangType.ENG];//_LoadFromAsset(LangType.RUS, BannedWordsCheckType.Match, BannedWordsCheckType.Match);
			bannedWords[LangType.POR] = bannedWords[LangType.ENG];//_LoadFromAsset(LangType.POR, BannedWordsCheckType.Match, BannedWordsCheckType.Match);
			bannedWords[LangType.VIE] = bannedWords[LangType.ENG];//_LoadFromAsset(LangType.VIE, BannedWordsCheckType.Like, BannedWordsCheckType.Like);
			bannedWords[LangType.THA] = bannedWords[LangType.ENG];// _LoadFromAsset(LangType.THA, BannedWordsCheckType.Like, BannedWordsCheckType.Like);
			

			return true;
		}

		private static BannedWordsDef[] _LoadFromAsset(LangType lang, BannedWordsCheckType checkTypeName, BannedWordsCheckType checkTypeChat)
		{
			//string dbDir = ResourcesPath.GetPath("DB/BannedWords/");
			string dbDir = @"BannedWords/";

			string[] words;

			BannedWordsDef[] defInfo = new BannedWordsDef[(int)BannedWordsType._NumofTypes] { new BannedWordsDef(), new BannedWordsDef() };
			BannedWordsDef targetDef = defInfo[(int)BannedWordsType.Name];
			targetDef.language = (int)lang;
			targetDef.type = BannedWordsType.Name;
			targetDef.checkType = checkTypeName;

			words = FrUtil.LoadTextFile(dbDir + lang.ToString() + @"_Character").Split('\n');

			char[] delim = "\r\t".ToCharArray();
			for (int i = 0; i < words.Length; ++i)
			{
				string word = words[i];
				word = word.Trim(delim).ToLower();
				words[i] = word;

				// 엔터측에서 준 영어 금칙어엔 와일드카드 문자가 있다. 별도로 보관해 둔다.
				if (lang != LangType.KOR && word.Length > 0)
				{
					bool preWild = word[0] == '*';
					bool postWild = word[word.Length - 1] == '*';
					if (preWild && postWild) // 예) *fuck*
					{
						if (targetDef.bothSideWildBannedWords == null)
							targetDef.bothSideWildBannedWords = new List<string>();
						targetDef.bothSideWildBannedWords.Add(word.Substring(1, word.Length - 2));
					}
					else if (preWild) // 예) *fuck
					{
						if (targetDef.frontWildBannedWords == null)
							targetDef.frontWildBannedWords = new List<string>();
						targetDef.frontWildBannedWords.Add(word.Substring(1, word.Length - 1));
					}
					else if (postWild) // 예) fuck*
					{
						if (targetDef.rearWildBannedWords == null)
							targetDef.rearWildBannedWords = new List<string>();
						targetDef.rearWildBannedWords.Add(word.Substring(0, word.Length - 1));
					}
				}
			}
			targetDef.bannedWords = new HashSet<string>(words);
			targetDef.bannedWords.Remove(@"");

#if SEPERATE_NAME_AND_CHAT
		defInfo[(int)BannedWordsType.Chat].language = (int)lang;
		defInfo[(int)BannedWordsType.Chat].type = BannedWordsType.Chat;
		defInfo[(int)BannedWordsType.Chat].checkType = checkTypeChat;
		words = FrUtil.LoadTextFile(dbDir + lang.ToString() + @"_Chat").Split('\n');
		for (int i = 0; i < words.Length; ++i)
		{
			words[i] = words[i].TrimStart("\r\t".ToCharArray());
			words[i] = words[i].TrimEnd("\r\t".ToCharArray()).ToLower();
		}
		defInfo[(int)BannedWordsType.Chat].bannedWords = new HashSet<string>(words);
		defInfo[(int)BannedWordsType.Chat].bannedWords.Remove(@"");
#else
			// share하여 사용한다.
			defInfo[(int)BannedWordsType.Chat] = defInfo[(int)BannedWordsType.Name];
#endif
			return defInfo;
		}

		// 이름에 대한 금칙어 포함 여부를 결정한다(유저 닉네임, 길드 이름 등)
		public static BannedWordsCheckResult IsContained_BannedWord_All(BannedWordsType type, string source, out string bannedWord)
		{
			/*
			foreach (var langType in bannedWords.Keys)
			{
				if (IsContained_BannedWord(langType, type, source))
					return true;
			}
			 */
			BannedWordsCheckResult result = IsContained_BannedWord(LangType.ENG, type, source, out bannedWord);
			if (result != BannedWordsCheckResult.OK)
				return result;
			if (DeviceConfig.Instance.Lang != LangType.INVALID)
			{
				result = IsContained_BannedWord(DeviceConfig.Instance.Lang, type, source, out bannedWord);
				if (result != BannedWordsCheckResult.OK)
					return result;
			}
			return BannedWordsCheckResult.OK;
		}

		public static string MakeFilteredText_All(BannedWordsType type, string source)
		{
			string result = source;
			/*
			foreach( var langType in bannedWords.Keys)
			{
				result = MakeFilteredText(langType, type, result);
			}
			 */
			result = MakeFilteredText(LangType.ENG, type, source);
			if (DeviceConfig.Instance.Lang != LangType.INVALID)
			{
				result = MakeFilteredText(DeviceConfig.Instance.Lang, type, source);
			}
			return result;
		}

		private static BannedWordsCheckResult IsContained_SpecialWord(string source)
		{
			int len = (int)source.Length;
			for (int i = 0; i < len; i++)
			{
				char c = source[i];
				// 영숫자
				if (UnicodeRangeUtil.Contains(UnicodeRangeFilterType.NumEng, c))
					continue;

				// 한국 완성형 - 자모 글자는 불가. 
				if (UnicodeRangeUtil.Contains(UnicodeRangeFilterType.KorAllowed, c))
					continue;

				// 일본어 + 중국어
				if (UnicodeRangeUtil.Contains(UnicodeRangeFilterType.KorJpnChiAllowed, c))
					continue;

				// 라틴
				if (UnicodeRangeUtil.Contains(UnicodeRangeFilterType.LatinAllowed, c))
					continue;

				// 러시아어
				if (UnicodeRangeUtil.Contains(UnicodeRangeFilterType.CyrillicAllowed, c))
					continue;

				// 태국어
				if (UnicodeRangeUtil.Contains(UnicodeRangeFilterType.ThaiAllowed, c))
					continue;

				// 현재는 숫자,영어,한글자로 완성된 한글만을 검색한다. ㅎㅎㅎ 같은것도 안됨.
				// 한글 자모      1100 ~ 11FF
				// 한글 호환 자모 3130 ~ 318F
				// ㅎㅎ 이나 ㅋㅋㅋㅋ 같은 단어도 막을려면.. 
				// 한글 자모 나 호환 자모로 사용하려면 따로 처리해야 한다.

				if (UnicodeRangeUtil.Contains(UnicodeRangeFilterType.KorBanned, c))
					return BannedWordsCheckResult.WrongWordsFound;

				return BannedWordsCheckResult.WrongCharactersFound;
			}
			return BannedWordsCheckResult.OK;
		}

		private static BannedWordsCheckResult IsContained_BannedWord(LangType language, BannedWordsType type, string source, out string retBannedWord)
		{
			retBannedWord = string.Empty;

			if (source == null)
				return BannedWordsCheckResult.OK;

			BannedWordsCheckResult result = IsContained_SpecialWord(source);
			if (result != BannedWordsCheckResult.OK)
				return result;

			//if(language == LangType.Eng)
			{
				source = source.ToLower();
			}

			var targetBannedWords = bannedWords[language][(int)type];

			bool useWordMatching = (targetBannedWords.checkType == BannedWordsCheckType.Match);

			// 라틴계열 언어 닉네임에 대한 금칙어 검출은 단어 매칭으로 한다. 
			if (type == BannedWordsType.Name && (language == LangType.ENG || language == LangType.SPA || language == LangType.GER || language == LangType.FRE || language == LangType.RUS || language == LangType.ARA))
				useWordMatching = true;

			if (useWordMatching)
			{
				//--StringBuilder sb = new StringBuilder();
				string[] splitText = source.Split(' ');
				foreach (string word in splitText)
				{
					if (targetBannedWords.bannedWords.Contains(word))
					{
						retBannedWord = word;
						return BannedWordsCheckResult.BannedWordsFound;
					}
					if (_ContainsBannedWordWithWildcardCheck(targetBannedWords, word, out retBannedWord))
					{
						return BannedWordsCheckResult.BannedWordsFound;
					}
				}

			}
			else
			{
				//--string[] test = targetBannedWords.bannedWords.ToArray();

				foreach (string bannedWord in targetBannedWords.bannedWords)
				{
					if (source.IndexOf(bannedWord) != -1)
					{
						retBannedWord = bannedWord;
						return BannedWordsCheckResult.BannedWordsFound;
					}
				}
			}
			return BannedWordsCheckResult.OK;
		}

		private static string MakeFilteredText(LangType language, BannedWordsType type, string source)
		{
			if (source == null)
				return null;

			var targetBannedWords = bannedWords[language][(int)type];
			if (targetBannedWords.checkType == BannedWordsCheckType.Match)
			{
				StringBuilder sb = new StringBuilder();

				string[] splitText = source.Split(' ');
				foreach (string word in splitText)
				{
					string lowerWord = word.ToLower();
					string retBannedWord;
					if (targetBannedWords.bannedWords.Contains(lowerWord) || _ContainsBannedWordWithWildcardCheck(targetBannedWords, lowerWord, out retBannedWord))
					{
						sb.Append('*', word.Length);
						sb.Append(' ');
					}
					else
					{
						sb.Append(word);
						sb.Append(' ');
					}
				}
				return sb.ToString().Trim();
			}
			else
			{
				//--Dictionary<int, string> substitute = new Dictionary<int, string>();

				string dest = source.ToLower();
				foreach (string bannedWord in targetBannedWords.bannedWords)
				{
					StringBuilder sb = new StringBuilder();
					sb.Append('*', bannedWord.Length);
					dest = dest.Replace(bannedWord, sb.ToString());
					if (dest != source.ToLower())
					{
#pragma warning disable 0219 // unused variable
						int k = 0;  // 테스트
#pragma warning restore 0219
					}
				}
				char[] temp = dest.ToCharArray();
				for (int i = 0; i < dest.Length; ++i)
				{
					if (dest[i] != '*')
						temp[i] = source[i];
				}
				return new string(temp);
			}
		}

		static bool _ContainsBannedWordWithWildcardCheck(BannedWordsDef def, string word, out string retBannedWord)
		{
			retBannedWord = string.Empty;
			if (def.bothSideWildBannedWords != null)
			{
				foreach (string wildWord in def.bothSideWildBannedWords)
					if (word.Contains(wildWord))
					{
						retBannedWord = @"*" + wildWord + @"*";
						return true;
					}
			}
			if (def.frontWildBannedWords != null)
			{
				foreach (string wildWord in def.frontWildBannedWords)
					if (word.EndsWith(wildWord))
					{
						retBannedWord = @"*" + wildWord;
						return true;
					}
			}
			if (def.rearWildBannedWords != null)
			{
				foreach (string wildWord in def.rearWildBannedWords)
					if (word.StartsWith(wildWord))
					{
						retBannedWord = wildWord + @"*";
						return true;
					}
			}
			return false;
		}
	

	}
}