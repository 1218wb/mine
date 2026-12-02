using UnityEngine;
using System.Collections;
using System.Text;

/// <summary>
/// text에 포함된 [Tag] value [/Tag] 형식을 해석하여 컨버팅하는 기능
/// </summary>
public class FrTextSymbols
{
	enum SymbolType
	{
		/// <summary>
		/// [LocalTime]3:00[/LocalTime]의 형식. value를 서버존 로컬시각로 간주하고 이를 현지로컬시각으로 변환한다.
		/// </summary>
		LocalTime, 

		//이곳에 추가하세요

		_NumOfTypes,
		None = -1,
	}
	// [Tag], [/Tag] 문자열을 미리 빌드
	static string[] BeginTags = null;
	static string[] EndTags = null;
	
	static void _BuildSymbolTags()
	{
		BeginTags = new string[(int)SymbolType._NumOfTypes];
		EndTags = new string[(int)SymbolType._NumOfTypes];

		//string[] names = System.Enum.GetNames(typeof(SymbolType)); // Enum.GetNames가 IOS에서 문제 가능성있어서 주석.
		for (int i = 0; i < (int)SymbolType._NumOfTypes; i++)
		{
			BeginTags[i] = string.Format(@"[{0}]", ((SymbolType)i).ToString());
			EndTags[i] = string.Format(@"[/{0}]", ((SymbolType)i).ToString());
		}
	}

	public static string InterpretText(string text)
	{
		if (text == null)
			return null;

		if (BeginTags == null)
			_BuildSymbolTags();

		StringBuilder final = null; // 필요한 경우만 할당

		SymbolType currSymbol = SymbolType.None;
		int startValue = -1;
		int prevStart = 0;
		int startSymbol = 0;
		int i = 0;
		for (; i < text.Length; )
		{
			char c = text[i];
			if (c == '[')
			{
				// 심볼의 시작지점인지 체크
				if (currSymbol == SymbolType.None)
				{
					bool found = false;
					for (int s = 0; s < (int)SymbolType._NumOfTypes; s++)
					{
						if (string.Compare(text, i, BeginTags[s], 0, BeginTags[s].Length, true) == 0)
						{
							currSymbol = (SymbolType)s;
							startSymbol = i;
							i += BeginTags[s].Length;
							startValue = i;
							found = true;
							break;
						}
					}
					if (found)
						continue;
				}

				// 현재 진행중인 심볼의 종료지점인지 체크
				if (currSymbol != SymbolType.None)
				{
					string currSymbolTag = EndTags[(int)currSymbol];
					if (string.Compare(text, i, currSymbolTag, 0, currSymbolTag.Length, true) == 0)
					{
						if (final == null)
							final = new StringBuilder();
						final.Append(text.Substring(prevStart, startSymbol - prevStart));

						string value = text.Substring(startValue, i - startValue);

						// 각각의 symbol에 맞게 Value를 컨버팅
						value = _TranslateFRSymbolValue(currSymbol, value.Trim());
						
						final.Append(value);

						i += currSymbolTag.Length;
						prevStart = i;
						currSymbol = SymbolType.None;
						continue;
					}
				}
			}
			i++;
		}

		if (final != null)
		{
			final.Append(text.Substring(prevStart, i - prevStart));
			return final.ToString();
		}
		else
		{
			return text;
		}
	}

	static string _TranslateFRSymbolValue(SymbolType type, string value)
	{
		string result;
		switch (type)
		{
			case SymbolType.LocalTime:
				{
					// 서버존 로컬시각을 현지 로컬시각으로 변환
					try
					{
						// 24:00는 DateTime이 예외를 일으키므로 우회처리.
						bool fix24oclick = false;
						if (value == "24:00")
						{
							fix24oclick = true;
							value = "00:00";
						}
						System.DateTime serverLocalTime = DateUtil.ParseDateTime(value);
						System.DateTime localTime = serverLocalTime + (ClockManager.Instance==null ? new System.TimeSpan() : ClockManager.Instance.c2sOffsetTimeSpan);
						result = DateUtil.FormatTime_HHMM(localTime);

						if (fix24oclick && localTime.Hour == 0 && localTime.Minute == 0)
							result = "24:00";
					}
					catch (System.Exception e)
					{
						FrDebug.Error("FrTextSymbols._TranslateFRSymbolValue('" + value + "') Error:" + e.Message);
						result = value + "(Error)";
					}
					break;
				}
			default:
				result = value;
				break;
		}
		return result;
	}
}
