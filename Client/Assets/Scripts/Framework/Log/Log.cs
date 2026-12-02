#define DEBUG
using UnityEngine;
using System.Collections;

/**
 * @brief 
 * @details 
 * @see 
 * @author Samuel Kang
 * @warning 
 * @todo 
 */
public class Log
{
	//private static string[] tagFilter = new string[0];
	//public static void setFilter( string filters )
	//{
	//	if ( string.IsNullOrEmpty( filters ) ) {
	//		// filter clear
	//		tagFilter = new string[0];
	//	} else {
	//		char[] separator = new char[] { ',' };
	//		string[] tokens = filters.Split( separator );
	//		tagFilter = new string[tokens.Length];
	//		for ( int i = 0; i < tokens.Length; i++ ) {
	//			tagFilter[i] = tokens[i].Trim();
	//		}
	//	}
	//}

	//[System.Diagnostics.Conditional("UNITY_EDITOR")]
	public static void d(LogTag tag, string message)
	{
#if DEBUG
		if ((LogService.LogTagMask & tag.Flag) == 0)
			LogService.Log( tag, message );
#endif
	}

	//[System.Diagnostics.Conditional("UNITY_EDITOR")]
	public static void d(string message)
	{
#if DEBUG
		LogService.Log(null, message);
#endif
	}

	//[System.Diagnostics.Conditional("UNITY_EDITOR")]
	public static void w(LogTag tag, string message)
	{
#if DEBUG
		if ((LogService.LogTagMask & tag.Flag) == 0)
			LogService.LogWarning( tag, message );
#endif
	}

	//[System.Diagnostics.Conditional("UNITY_EDITOR")]
	public static void w(string message)
	{
#if DEBUG
		LogService.LogWarning(null, message);
#endif
	}

	//[System.Diagnostics.Conditional("UNITY_EDITOR")]
	public static void e(LogTag tag, string message)
	{
		// Error는 RELEASE 및 tagFilter와 관계없이 표시되어야 한다.
		LogService.LogError( tag, message );
	}

	//[System.Diagnostics.Conditional("UNITY_EDITOR")]
	public static void e(string message)
	{
		// Error는 RELEASE 및 tagFilter와 관계없이 표시되어야 한다.
		LogService.LogError(null, message);
	}

	//private static bool isShow(LogTag tag)
	//{
	//	// tagFilter가 설정되어져 있으면 tag가 tagFilter에 포함되어진 경우만 표시한다.
	//	// 단 tagFilter의 tag가 !으로 시작하면 해당 tag는 skip되어진다.
	//	bool show = true;
	//	if ( tagFilter.Length != 0 ) {
	//		bool match = false;
	//		foreach ( string t in tagFilter ) {
	//			if ( t.Equals( tag ) ) {
	//				match = true;
	//				break;
	//			}
	//		}

	//		if ( ! match )
	//			show = false;

	//		foreach ( string t in tagFilter ) {
	//			if ( t.StartsWith( "!" ) ) {
	//				if ( t.Substring( 1 ).Equals( tag ) ) {
	//					show = false;
	//					break;
	//				}
	//			}
	//		}
	//	}

	//	return show;
	//}

}
