using UnityEngine;
using System.Collections;
using System.Collections.Generic;
using System.Reflection;
using System.Diagnostics;
using System;
using System.Text;
using System.IO;

/// <summary>
/// ConsoleLogger class
/// stacktrace출력없는 에러 로그를 write할 수 있는 코드.
/// 제한적으로나마 이 코드를 이용하여 디버그 콘솔에서 로그메시지 클릭시, 현재 스택 대신 상위 스택 지점의 소스코드라인으로 이동할 수 있다. /ukyang
/// 
/// * 에디터 모드에서만 사용 가능.
/// * Error타입 로그이기 때문에 출력시 플레이가 Pause됨.
/// 
/// 발췌 사이트: http://answers.unity3d.com/questions/238229/debugconsole-console-clicking.html
/// </summary>
public class ConsoleLogger : ILogger
{
	public static bool useTLog = false;

	private static MethodBase mUnityLog;

	//private static LogFilter filter = new LogFilter();

	static ConsoleLogger()
	{
		mUnityLog = typeof(UnityEngine.Debug).GetMethod("LogPlayerBuildError", BindingFlags.NonPublic | BindingFlags.Static);
	}

	//public void AddFilter(LogType[] types, string[] tags)
	//{
	//	filter.AddFilter(types, tags);
	//}

	//public void RemoveFilter(LogType[] types, string[] tags)
	//{
	//	filter.RemoveFilter(types, tags);
	//}

	public void OnUpdate(float deltaTime)
	{
	}

	/// <summary>
	/// 너무 긴 로그 텍스트에 대해서 컬러를 잃어버리지 않게 추가 처리.
	/// </summary>
	/// <param name="tag"></param>
	/// <param name="colorTag"></param>
	/// <param name="msg"></param>
	/// <param name="logCb"></param>
	void _WriteUnityLogWithColor(string tag, string colorTag, string msg, System.Action<string> logCb)
	{
		// 짧은 텍스트
		const int SafeLength = 1000; // 첫줄에 다 표현될만큼의 적은 싸이즈
		if (msg.Length <= SafeLength)
		{
			if (colorTag == null)
				logCb((tag == null) ? msg : (tag + msg));
			else
			{
				if(tag == null)
					logCb(string.Format("<color={0}>{1}</color>", colorTag, msg));
				else
					logCb(string.Format("{0}<color={1}>{2}</color>", tag, colorTag, msg));
			}
			return;
		}

		//// 긴 텍스트는 위쪽 콘솔에서 color를 잃어버리므로 적절히 자른 요약본을 컬러로 표시. 또 본문을 이어서 표시.

		int pos = SafeLength;
		while (pos < msg.Length && !(msg[pos] == ',' || msg[pos] == '\"')) // 시퀀스문자에서 끊으면 출력오류나므로 스페이스문자에서 끊는다.
			pos++;
		// 요약 텍스트를 출력
		if (colorTag == null)
			logCb((tag == null) ? msg : (tag + msg.Substring(0, pos) + " ..."));
		else
		{
			if (tag == null)
				logCb(string.Format("<color={0}>{1} ...</color>\n", colorTag, msg.Substring(0, SafeLength)));
			else
				logCb(string.Format("{0}<color={1}>{2} ...</color>\n", tag, colorTag, msg.Substring(0, SafeLength)));
		}
		
		// longMsg 출력
		const int MaxIter = 100;
		const int SegmentSize = 15000;
		int prevPos = 0;
		pos = 0;

		for (int i = 0; i < MaxIter && prevPos < msg.Length; i++)
		{
			pos += Mathf.Min(msg.Length - pos, SegmentSize);

			while (pos < msg.Length && !(msg[pos] == ',' || msg[pos] == '\"')) // 시퀀스문자에서 끊으면 출력오류나므로 스페이스문자에서 끊는다.
				pos++;

			string fullMsgMent = string.Format("(전체텍스트 #{0}) ", i);

			// 메시지 출력
			string msgPartial = msg.Substring(prevPos, pos - prevPos);

			if (colorTag == null)
				logCb(fullMsgMent + ((tag != null && i == 0) ? (tag + msgPartial) : msgPartial));
			else
			{
				if (tag != null && i == 0)
					logCb(string.Format("{0}{1}<color={2}>{3}</color>", fullMsgMent, tag, colorTag, msgPartial));
				else
					logCb(string.Format("{0}<color={1}>{2}</color>", fullMsgMent, colorTag, msgPartial));
			}
			prevPos = pos;
		}
	}
	//
	//-----------------------------------------------------------------------------------------
	public void Log(LogType type, LogTag tag, string logString, int colorTagIdx = -1)
	{
		if ((tag == null && (LogService.LogTagMask & LogTags.Default.Flag) == 0)
			|| (tag != null && (LogService.LogTagMask & tag.Flag) == 0)
			|| logString == null)
			return;

		//if (!string.IsNullOrEmpty(tag))
		//	logString = string.Format("[{0}] {1}", tag, logString);

		DateTime currTime = DateTime.Now;

		string tagForm = (tag == null)
			? string.Format("{0:00}:{1:00}:{2:00} ", currTime.Hour, currTime.Minute, currTime.Second)
			: string.Format("{0:00}:{1:00}:{2:00} [{3}] ", currTime.Hour, currTime.Minute, currTime.Second, tag.Name);
			
		string colorTag = (colorTagIdx == -1) ? null : LogColorTagText.values[colorTagIdx];

		if (mUnityLog == null || useTLog == false)
		{
			//this happens outside of the editor mode
			//log the normal way and ignore everything that isn't an error
			// 디폴트 동작은 콘솔에 출력하는 것이다.
			switch (type)
			{
				case LogType.Log:
					_WriteUnityLogWithColor(tagForm, colorTag, logString, delegate(string msg) { UnityEngine.Debug.Log(msg); });
					break;
				case LogType.Warning:
					_WriteUnityLogWithColor(tagForm, colorTag, logString, delegate(string msg) { UnityEngine.Debug.LogWarning(msg); });
					break;
				case LogType.Error:
				case LogType.Exception:
				case LogType.Assert:
					_WriteUnityLogWithColor(tagForm, colorTag, logString, delegate(string msg) { UnityEngine.Debug.LogError(msg); });
					break;
			}
			return;
		}

		StringBuilder message = new StringBuilder();
		switch (type)
		{
			case LogType.Log:
				message.Append(LogUtil.Style(logString, Color.white));
				break;
			case LogType.Warning:
				message.Append(LogUtil.Style(logString, Color.yellow));
				break;
			case LogType.Error:
			case LogType.Exception:
			case LogType.Assert:
				message.Append(LogUtil.Style(logString, Color.red));
				break;
		}
		message.Append("\n");

		StackTrace stackTrace = new StackTrace(true);
		StackFrame[] stackFrames = stackTrace.GetFrames();
		string file = "";
		int line = 0;
		int col = 0;

		bool foundStart = false;
		//look for the first method call in the stack that isn't from this class.
		//save the first one to jump into it later and add all further lines to the log
		for (int i = 0; i < stackFrames.Length; i++)
		{
			MethodBase mb = stackFrames[i].GetMethod();
			if (foundStart == false
				&& mb.DeclaringType != typeof(Log)
				&& mb.DeclaringType != typeof(LogService)
				&& mb.DeclaringType != typeof(ConsoleLogger)
				//&& mb.DeclaringType != typeof(UUnitAssert)
				//&& mb.DeclaringType != typeof(UUnitAssertException)
				&& mb.DeclaringType != typeof(FrDebug)
				&& mb.DeclaringType != typeof(ExceptionUtil))
			{
				file = FormatFileName(stackFrames[i].GetFileName());
				line = stackFrames[i].GetFileLineNumber();
				col = stackFrames[i].GetFileColumnNumber();
				foundStart = true;
			}

			if (foundStart)
			{
				message.Append(mb.DeclaringType.FullName);
				message.Append(":");
				message.Append(mb.Name);
				message.Append("(");

				bool showParameters = true;
				if (showParameters)
				{
					ParameterInfo[] paramters = mb.GetParameters();
					for (int k = 0; k < paramters.Length; k++)
					{
						message.Append(paramters[k].ParameterType.Name);
						if (k + 1 < paramters.Length)
							message.Append(", ");
					}
				}

				message.Append(")");

				message.Append(" (at ");
				//the first stack message is found now we add the other stack frames to the log
				message.Append(FormatFileName(stackFrames[i].GetFileName()));
				message.Append(":");
				message.Append(stackFrames[i].GetFileLineNumber());
				message.Append(")");
				message.Append("\n");
			}
		}
		mUnityLog.Invoke(null, new object[] { message.ToString(), file, line, col });
	}

	private static string FormatFileName(String file)
	{
		if (string.IsNullOrEmpty(file))
			return string.Empty;
		//remove everything of the absolute path that is before the Assetfolder
		//using the destination of the Assetfolder to get the right length (not ideal)
		return file.Remove(0, Application.dataPath.Length - "Assets".Length);
	}
}

