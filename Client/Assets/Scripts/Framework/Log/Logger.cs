using UnityEngine;
using System.Collections;
using System.Collections.Generic;
using System.Reflection;
using System.Diagnostics;
using System;
using System.Text;
using System.IO;

/// <summary>
/// ILogger interface
/// </summary>
public interface ILogger
{
	// 로그를 필터링할 수 있다.
	// 필터링되어진 것들은 표시되지 않는다.
	// 필터의 종류는 두 가지이다.
	// 1. 로그타입(Info, Warning, Error, ...)
	// 2. 태그
	//void AddFilter(LogType[] types, string[] tags);
	//void RemoveFilter(LogType[] types, string[] tags);

	// 로그를 표시하는 핵심 메서드
	void Log(LogType type, LogTag tag, string logString, int colorTag = -1);

	void OnUpdate(float deltaTime);
}

public class LogTag
{
	public int Flag;
	public string Name;
	//public string NameWithBracket;
	public LogTag(int flag, string name)
	{
		this.Flag = flag;
		this.Name = name;
		//this.NameWithBracket = string.Format(@"[{0}]", Name);
	}
}

///// <summary>
///// LogFilter class
///// </summary>
//public class LogFilter
//{
//	private List<LogType> typeFilters = new List<LogType>();
//	private List<string> tagFilters = new List<string>();

//	public void AddFilter(LogType[] types, string[] tags)
//	{
//		// Linq의 Union 구현한다.
//		// 왜냐하면 Linq는 .net 3.5 이상 지원하기 때문에 사용할 수 없다.
//		if (types != null)
//		{
//			foreach (var type in types)
//			{
//				if (typeFilters.Contains(type))
//					continue;
//				typeFilters.Add(type);
//			}
//		}

//		if (tags != null)
//		{
//			foreach (var tag in tags)
//			{
//				if (tagFilters.Contains(tag))
//					continue;
//				tagFilters.Add(tag);
//			}
//		}
//	}

//	public void RemoveFilter(LogType[] types, string[] tags)
//	{
//		if (types != null)
//		{
//			foreach (var type in types)
//			{
//				if (!typeFilters.Contains(type))
//					continue;
//				typeFilters.Remove(type);
//			}
//		}

//		if (tags != null)
//		{
//			foreach (var tag in tags)
//			{
//				if (!tagFilters.Contains(tag))
//					continue;
//				tagFilters.Remove(tag);
//			}
//		}
//	}

//	public bool IsLogable(LogType type, string tag)
//	{
//		if (typeFilters.Contains(type))
//			return false;

//		if (tagFilters.Contains(tag))
//			return false;

//		return true;
//	}
//}
