using System;
using System.Collections.Generic;
using System.IO;
using UnityEngine;

public class FrDebug
{
	//[System.Diagnostics.Conditional("UNITY_EDITOR")]
	public static void Assert(bool comparison, string msg = null, int colorTag = -1)
	{
		// Assert는 예외를 던지면 안되므로 UUnitAssert를 사용하지 않게 함.
		//UUnitAssert.True(comparison, msg);
		if (!comparison)
		{
			LogService.LogError(null, msg, colorTag);
		}
	}

	//[System.Diagnostics.Conditional("UNITY_EDITOR")]
	public static void Error(string msg, int colorTag = -1)
	{
		LogService.LogError(null, msg, colorTag);
	}

	//[System.Diagnostics.Conditional("UNITY_EDITOR")]
	public static void Error(LogTag tag, string msg, int colorTag = -1)
	{
		LogService.LogError(tag, msg, colorTag);
	}

	//[System.Diagnostics.Conditional("UNITY_EDITOR")]
	public static void Warning(string msg, int colorTag = -1)
	{
		LogService.LogWarning(null, msg, colorTag);
	}

	//[System.Diagnostics.Conditional("UNITY_EDITOR")]
	public static void Warning(LogTag tag, string msg, int colorTag = -1)
	{
		LogService.LogWarning(tag, msg);
	}

	//[System.Diagnostics.Conditional("UNITY_EDITOR")]
	public static void Log(string msg, int colorTag = -1)
	{
		LogService.Log(null, msg, colorTag);
	}

	//[System.Diagnostics.Conditional("UNITY_EDITOR")]
	public static void Log(LogTag tag, string msg, int colorTag = -1)
	{
		LogService.Log(tag, msg, colorTag);
	}

}