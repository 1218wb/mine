using UnityEngine;
using System.Collections;
using System.Collections.Generic;
using System.Reflection;
using System.Diagnostics;
using System;
using System.Text;
using System.IO;


/// <summary>
/// LogFilter class
/// </summary>
public class FileLogger : ILogger
{
	//private static LogFilter filter = new LogFilter();

	StreamWriter _writer;
	bool _hasError;

	const int SizeForAutoFlush = 4 * 1024 * 1024;
	const long CapacityForLogFileStorage = 100L * 1024 * 1024;
	int _accumSize = 0;
	float _lastFlushTime = 0;
	float _localTime = 0;
	string _currFileTitleName;
	int _reopenCnt = 0;

	public static List<FileLogger> list = new List<FileLogger>();

	static string _logRootDir = FrApplication.safeDataPath + "/ClientLog";

	public FileLogger()
	{
		list.Add(this);

		Directory.CreateDirectory(_logRootDir);

		_DeleteOldLogFiles();

		DateTime currTime = DateTime.Now;
		string date = string.Format("{0}{1:00}{2:00}_{3:00}{4:00}{5:00}", currTime.Year, currTime.Month, currTime.Day, currTime.Hour, currTime.Minute, currTime.Second);
		_currFileTitleName = _logRootDir + "/log_" + date;

		try
		{
			_writer = File.CreateText(_currFileTitleName + ".txt");
			_writer.AutoFlush = false;
		}
		catch (Exception e)
		{
			FrDebug.Error(e.Message);
		}
	}

	public void Close()
	{
		if (_writer != null)
			_writer.Close();
		_writer = null;
	}

	public void OnUpdate(float deltaTime)
	{
		if(Application.isEditor)
			_localTime += Mathf.Min(0.1f, deltaTime);
		else
			_localTime += deltaTime;

		if (_lastFlushTime + 3f < _localTime)
			Flush();
	}

	public void Flush()
	{
		if (_writer != null)
			_writer.Flush();
		_accumSize = 0;
		_lastFlushTime = _localTime;
	}

	public static void FlushAllFileLoggers()
	{
		for (int i = 0; i < list.Count; i++)
		{
			if (list[i] != null)
				list[i].Flush();
		}
	}

	public static void CloseAllFileLoggers()
	{
		for (int i = 0; i < list.Count; i++)
		{
			if (list[i] != null)
				list[i].Close();
		}
	}

	public static void UpdateAllFileLoggers(float deltaTime)
	{
		for (int i = 0; i < list.Count; i++)
		{
			if (list[i] != null)
				list[i].OnUpdate(deltaTime);
		}
	}

	//public void AddFilter(LogType[] types, string[] tags)
	//{
	//	filter.AddFilter(types, tags);
	//}

	//public void RemoveFilter(LogType[] types, string[] tags)
	//{
	//	filter.RemoveFilter(types, tags);
	//}

	public void Log(LogType type, LogTag tag, string logString, int colorTag = -1)
	{
		if (_hasError)
			return;

		if ((tag == null && (LogService.LogTagMask & LogTags.Default.Flag) == 0)
			|| (tag != null && (LogService.LogTagMask & tag.Flag) == 0)
			|| logString == null)
			return;

		char logTypeC = (type == LogType.Log) ? 'I' : (type == LogType.Warning || type == LogType.Assert) ? 'W' : 'E';
		DateTime currTime = DateTime.Now;
		if (tag != null)
			logString = string.Format("{0:00}:{1:00}:{2:00} {3} [{4}] {5}\r\n", currTime.Hour, currTime.Minute, currTime.Second, logTypeC, tag.Name, logString);
		else
			logString = string.Format("{0:00}:{1:00}:{2:00} {3} {4}\r\n", currTime.Hour, currTime.Minute, currTime.Second, logTypeC, logString);

		if (_writer != null && _WriteText(logString))
			return;
		
		// 쓰기 실패시 파일을 재오픈한다.
		//
		if (_writer != null)
			_writer.Dispose();
		_writer = null;
		try
		{
			// 기존이름으로 다시 열기 시도
			_writer = new StreamWriter(_currFileTitleName + (_reopenCnt == 0 ? string.Empty : "_" + _reopenCnt) + ".txt", true);
		}
		catch (Exception e2)
		{
			FrDebug.Error(e2.Message);
		}
		// 기존이름으로 못열었으면 _reopenCnt를 증가시켜 새파일로 연다.
		if (_writer == null)
		{
			_reopenCnt++;
			try
			{
				_writer = File.CreateText(_currFileTitleName + (_reopenCnt == 0 ? string.Empty : "_" + _reopenCnt) + ".txt");
				_writer.AutoFlush = false;
			}
			catch (Exception e3)
			{
				FrDebug.Error(e3.Message);
			}
		}
		// 열렸으면 다시 텍스트 기록
		if (_writer != null)
		{
			_WriteText(logString);
		}

		if(_writer == null)
			_hasError = true;
	}

	bool _WriteText(string text)
	{
		try
		{
			_writer.Write(text);

			_accumSize += text.Length;
			if (_accumSize > SizeForAutoFlush)
			{
				_accumSize = 0;
				_writer.Flush();
			}
		}
		catch (Exception e)
		{
			FrDebug.Error(e.Message);
			return false;
		}
		return true;
	}

	void _DeleteOldLogFiles()
	{
		// 지정용량 이상 차지하면 이전것부터 삭제
		DirectoryInfo dirInfo = new DirectoryInfo(_logRootDir);
		List<FileInfo> files = new List<FileInfo>(dirInfo.GetFiles());
		files.Sort((a, b) => { return a.CreationTime.CompareTo(b.CreationTime); });
		long totalSize = 0;
		for (int i = files.Count - 1; i >= 0; i--)
		{
			totalSize += files[i].Length;
			if (totalSize > CapacityForLogFileStorage)
				File.Delete(files[i].FullName);
		}
	}
}