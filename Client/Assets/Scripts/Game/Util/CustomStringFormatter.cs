#define NO_CHECK_LOCALIZE // localize helper툴의 '로컬라이즈 안된 텍스트가 검색'에서 제외시킨다.
using UnityEngine;
using System.Collections;
using System.Text;

/// <summary>
/// 문자열 포멧팅시 커스텀 인자를 해석할 수 있는 유틸리티.
/// </summary>
public static class CustomStringFormatter
{
	const int MAX_TOKENS = 10;
	public struct Token
	{
		public int pos;
		public int length;
	}
	static Token[] _tokenBuffer = new Token[MAX_TOKENS];


	public delegate string FormatCallback(string source, Token[] tokenBuffer, int tokenCount);

	/// <summary>
	/// 커스텀한 인자 형식을 인식하여 포메팅한다. 단 표준 인자 문자열은 변경되지 않는다( '{0}' 등등).
	/// (스킬효과 문자열 예) "공격력 {+,atk,1234}% {0}" 변환 후 => "공격력 80% {0}"
	/// </summary>
	/// <param name="text">커스텀 인자형식을 포함한 문자열</param>
	/// <param name="onParseArg">인자 포메팅을 해줄 콜백함수</param>
	/// <returns>커스텀 인자가 변환된 문자열</returns>
	public static string DoFormat(string text, FormatCallback formatCallback)
	{
		if (text == null)
			return null;

		StringBuilder final = null; // 필요한 경우만 할당
		bool isInArgument = false;
		int startValue = -1;
		int prevStart = 0;
		int startSymbol = 0;
		int i = 0;
		for (; i < text.Length; )
		{
			char c = text[i];
			if (!isInArgument && c == '{')
			{
				startSymbol = i;
				i += 1;
				startValue = i;
				isInArgument = true;
				continue;
			}
			if (isInArgument && c == '}')
			{
				if (final == null)
					final = new StringBuilder();
				final.Append(text.Substring(prevStart, startSymbol - prevStart));

				// 인자를 커스텀 포메팅 시도
				string value = _FormatArgument(text, startValue, i - startValue, formatCallback);

				final.Append(value);

				i += 1;
				prevStart = i;
				isInArgument = false;
				continue;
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


	enum State
	{
		None, // 공백문자 등으로 인해 아직 토큰문자열을 만나지 못함
		InToken, // 토큰문자열을 지나는 중
		End, // 토큰문자열이 종료됨
	}

	/// <summary>
	/// 하나의 인자 (중괄호 안의 문자열)에 대해서 다시 쉼표 구분으로 파싱 시도 후 포메팅 결과를 리턴한다. 만약 시도가 실패하면 원본 인자 문자열을 그대로 리턴한다.
	/// </summary>
	/// <param name="source">원본 문자열</param>
	/// <param name="argPos">인자 문자열 시작 위치</param>
	/// <param name="argLength">인자 문자열 길이</param>
	/// <param name="formatCallback">포메팅을 해줄 콜백 함수</param>
	/// <returns>인자를 포메팅한 결과</returns>
	static string _FormatArgument(string source, int argPos, int argLength, FormatCallback formatCallback)
	{
		// [ ][1][0][0][ ][,][a][t][k][M][u][l][ ] 처럼 각 토큰의 앞뒤로 공백문자도 있을 수 있음을 가정한다.

		int tokenCnt = 0;
		State state = State.None;
		int startPos = 0;
		int length = 0;
		for (int i = argPos; i < argPos + argLength; i++)
		{
			char c = source[i];
			if (c == ' ')
			{
				if (state == State.InToken)
					state = State.End;
				continue;
			}

			// 오류: token이 종료되었는데 공백아닌 문자를 만난 경우. 원본문자열을 그냥 리턴
			if (state == State.End && c != ',')
				return source.Substring(argPos, argLength);

			if (state == State.None)
			{
				state = State.InToken;
				startPos = i;
			}

			if (c == ',')
			{
				_tokenBuffer[tokenCnt].pos = startPos;
				_tokenBuffer[tokenCnt].length = length;
				tokenCnt++;
				if (tokenCnt >= MAX_TOKENS)
					break;
				state = State.None;
				length = 0;
				continue;
			}

			if (state == State.InToken)
				length++;
		}

		// 마지막 완료안된 토큰
		if (state != State.None && tokenCnt < MAX_TOKENS)
		{
			_tokenBuffer[tokenCnt].pos = startPos;
			_tokenBuffer[tokenCnt].length = length;
			tokenCnt++;
		}

		return formatCallback(source, _tokenBuffer, tokenCnt);
	}

}
