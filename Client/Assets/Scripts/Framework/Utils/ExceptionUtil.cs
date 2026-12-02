#define NO_CHECK_LOCALIZE // localize helper툴의 '로컬라이즈 안된 텍스트가 검색'에서 제외시킨다.
using UnityEngine;
using System.Collections;
using System;
using System.Text;
using System.Collections.Generic;

public class ExceptionUtil
{
	public static void Throw(bool comparison, string form, params object[] parms)
	{
		if (comparison == false)
		{
			Throw(form, parms);
		}
	}

	public static void Throw(string form, params object[] parms)
	{
		string msg = string.Format(form, parms);
		//Log.w(msg);

		throw new Exception(msg);
	}

	public static int _frameCntExceptionOccur = int.MinValue;

	// '다시 같은 오류를 띄우지 않음'을 체크시 저장되는 오류메시지 해쉬값.
	static HashSet<int> _supressedErrors = new HashSet<int>();

	public static void SupressErrorMsg(string msg)
	{
		int hash = CRC32.GetHash(msg);
		_supressedErrors.Add(hash);
	}

	public static void HandleExceptionLog(string msg, string stackTrace, LogType type)
	{
		// '에러'와 '예외'로 구분한다. 예외는 항상 메시지 박스를 띄우지만 '에러'는 개발 단계에서만 띄운다.

		if(type == LogType.Error && !FrApplication.IsDevMode)// Live,QA모드에서는 ErrorLog는 메시지 박스를 출력하지 않는다.
				return;

		if (type == LogType.Error || type == LogType.Exception)
		{
			// 시간포멧이 들어있는 로그면 떼어버린다.
			if (msg.Length >= 10 && ((msg[1] == ':' && msg[4] == ':' && msg[7]==' ') || msg[2] == ':' && msg[5] == ':' && msg[8]==' '))
			{
				msg = msg.Substring(msg.IndexOf(' ') + 1);
			}

			if(type == LogType.Error)
			{
				int errMsgHash = CRC32.GetHash(msg);
				if (_supressedErrors.Contains(errMsgHash))
					return;
				if (msg.Contains(@"Request error (error):")) // 유니티에서 
					return;
				if (msg.Contains(@"ExposablePopupMenu")) // 유니티 null에러.
					return;
			}
			if (type == LogType.Exception)
			{
				if (msg.Contains(@"LayoutGroup.Repaint")) // NGUI예외 ArgumentException: GUILayout: Mismatched LayoutGroup.Repaint
					return;
				if (msg.Contains(@"Internal TLS error")) // Websocket 통신 에러
					return;
				if (msg.Contains(@"ExposablePopupMenu")) // 유니티 null에러.
					return;
				if (stackTrace.Contains("GUISkin.cs"))
					return;
			}
			
			_frameCntExceptionOccur = Time.frameCount;
			if (GuiManager.Instance != null)
			{
				StringBuilder sb = new StringBuilder();
				
				int beginPos = 0;
				while (beginPos != -1)
				{
					int endPos = stackTrace.IndexOf('\n', beginPos);
					string line = endPos == -1 ? stackTrace.Substring(beginPos) : stackTrace.Substring(beginPos, endPos - beginPos);

					// 필요없는 라인 제거.
					if (line.StartsWith("ExceptionUtil") || line.StartsWith("ConsoleLogger") || line.StartsWith("LogService"))
					{
						if(endPos==-1)
							break;
						beginPos = endPos + 1;
						continue;
					}

					// 만약 파일위치가 표시된다면 길이를 줄이기 위해 풀패스대신 Assets/앞을 잘라버린다.
					int cutBeginPos = line.IndexOf(" (at ");
					if (cutBeginPos != -1)
					{
						cutBeginPos += 5;
						int cutEndPos = line.IndexOf("Assets/", cutBeginPos);
						if (cutEndPos != -1)
						{
							cutEndPos += 7;
							line = line.Substring(0, cutBeginPos) + line.Substring(cutEndPos);
						}
					}

					sb.Append(line + "\n");
					if (endPos == -1)
						break;
					beginPos = endPos + 1;
				}
				string stack = sb.ToString();
				LogService.Log(null, type.ToString() + "\n" + msg + "\n" + stack);
				GuiManager.Instance.ShowExceptionMsgBox(type, msg, stack);
			}
		}
	}
}
