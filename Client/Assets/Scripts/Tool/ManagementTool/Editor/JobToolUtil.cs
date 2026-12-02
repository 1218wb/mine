using UnityEngine;
using System.Collections;
using UnityEditor;
using System.Collections.Generic;
using System.IO;
using System;

/// <summary>
/// 작업자들이 UI들을 동시에 편집하는 일을 최대한 방지하기 위한 작업 관리 툴.
/// 유저 도움말 참고:  https://docs.google.com/document/d/1PNlSV96dPgow4ERR85KsFlY2fcKk_aCF59Mg0wZyw9Y
/// </summary>
public static class JobToolUtil
{
	static EditorPrefBool _useJobTool = new EditorPrefBool("JobTool.use");
	public static EditorPrefString _userName = null;
	public static EditorPrefString _jobServerPath = null;
	public static float _nextRefreshTime = float.MaxValue;
	static bool _initialized = false;

	public struct Job
	{
		public string name;
		public string owner;
	}
	public static List<Job> _jobList;
	public static List<Job> _tempList;

	static JobToolUtil()
	{
		if (_useJobTool.value)
			_Init();
	}

	public static bool useJobTool
	{
		get
		{
			return _useJobTool.value;
		}
		set
		{
			_useJobTool.value = value;

			if (_useJobTool.value)
				_Init();
		}
	}

	static void _Init()
	{
		if (_initialized)
			return;
		_initialized = true;
		_nextRefreshTime = 0;
		EditorApplication.update += _OnEditorUpdate;
		_userName = new EditorPrefString("JobTool.userName", "길동");
		_jobServerPath = new EditorPrefString("JobTool.jobServerPath", "\\\\blue-pc\\자료실\\JobServer");
		_jobList = new List<Job>();
		_tempList = new List<Job>();
	}

	/// <summary>
	/// 해당 에셋의 작업의 소유자를 검색한다. 없으면 null, 있으면 소유자 이름을 리턴
	/// </summary>
	public static string FindJobOwner(string assetPath)
	{
		if (!assetPath.StartsWith("Assets/"))
			return null;
		try
		{
			for (int i = 0; i < _jobList.Count; i++)
			{
				string jobName = _jobList[i].name;
				if (string.Compare(assetPath, 7, jobName, 0, jobName.Length) == 0) // 'Assets/'떼고 비교
					return _jobList[i].owner;
			}
		}
		catch (Exception e)
		{
			Debug.LogWarning(e.Message);
		}
		return null;
	}

	/// <summary>
	/// Job목록을 읽어들이고 화면을 갱신한다.
	/// </summary>
	public static void DoUpdate()
	{
		if (_ReadJobList())
		{
			if (JobToolWindow.Instance != null)
				JobToolWindow.Instance.LazyRefresh();

			EditorApplication.RepaintProjectWindow();
		}
	}

	/// <summary>
	/// 작업을 해제한다.
	/// </summary>
	public static void DeleteJob(string jobName)
	{
		string path = _JobNameToPath(jobName);
		File.Delete(path);
		DoUpdate();
	}

	/// <summary>
	/// 모든 내 작업을 해제한다. 
	/// </summary>
	public static void DeleteAllMyJobs()
	{
		foreach (Job job in _jobList)
		{
			if (job.owner == _userName.value)
				File.Delete(_JobNameToPath(job.name));
		}
		DoUpdate();
	}

	/// <summary>
	/// 작업을 내소유로 바꾼다.
	/// </summary>
	public static void DoOwnJob(string jobName)
	{
		if (!FrEditorUtil.CheckIfLastestRevisionOrMsgBox("Assets/" + jobName))
			return;

		File.WriteAllText(_JobNameToPath(jobName), _userName.value);
		DoUpdate();
	}

	/// <summary>
	/// Job을 등록하거나 삭제한다.
	/// </summary>
	public static void RegisterJob(string jobName, bool state)
	{
		if (state)
			AddNewJob(jobName);
		else
			DeleteJob(jobName);
	}

	static bool _ReadJobList()
	{
		_tempList.Clear();

		if (_jobServerPath.value == string.Empty || _userName.value == string.Empty || !Directory.Exists(_jobServerPath.value))
		{
			_jobList.Clear();
			return false;
		}
		bool match = true;
		string[] filePaths = Directory.GetFiles(_jobServerPath.value, "*.txt", SearchOption.TopDirectoryOnly);
		foreach (string path in filePaths)
		{
			string jobName;
			string ownerName;
			try
			{
				int frontRemoveLen = _jobServerPath.value.Length + "\\Assets\\".Length;
				jobName = path.Substring(frontRemoveLen, path.Length - frontRemoveLen - 4); // JobServerPath및 확장자 제거.
				ownerName = File.ReadAllText(path);
			}
			catch (ArgumentOutOfRangeException)
			{
				Debug.Log("JobTool - 잘못된 파일이 JobServer 폴더에 들어있습니다.");
				_nextRefreshTime = (float)EditorApplication.timeSinceStartup + 5f;
				break;
			}
			catch (IOException e)
			{
				Debug.Log("JobTool IO Error.. " + e.Message);
				_nextRefreshTime = (float)EditorApplication.timeSinceStartup + 1f;
				break;
			}
			jobName = jobName.Replace('!', '/');
			Job job = new Job() { name = jobName, owner = ownerName };
			_tempList.Add(job);

			if (_jobList.Count < _tempList.Count || _jobList[_tempList.Count - 1].name != job.name || _jobList[_tempList.Count - 1].owner != job.owner)
				match = false;
		}

		if (_tempList.Count != _jobList.Count || !match)
		{
			_jobList.Clear();
			_jobList.AddRange(_tempList);
			return true;
		}
		return false;
	}

	static void _OnEditorUpdate()
	{
		if (EditorApplication.timeSinceStartup > _nextRefreshTime)
		{
			_nextRefreshTime = (float)EditorApplication.timeSinceStartup + 10f;
			DoUpdate();

		}
	}


	//public static void ReleaseJob(string name)
	//{
	//	File.WriteAllText(JobNameToPath(name), "");
	//	Repaint();
	//}

	public static void AddNewJob(string name)
	{
		name = name.Trim();
		if (name == string.Empty)
			return;
		string path = _JobNameToPath(name);
		if (File.Exists(path))
		{
			string ownerName = File.ReadAllText(path);
			if (!FrEditorUtil.ConfirmMsgBox("소유가 [" + ownerName + "]님에서 본인으로 바뀌게 됩니다. 계속 진행할까요?"))
				return;
			File.WriteAllText(path, _userName.value);
			return;
		}
		File.WriteAllText(path, _userName.value);

		DoUpdate();
	}

	// 러프하게 에셋이름으로만 사용하여 존재여부를 테스트.
	public static bool ExistingTestWithAssetName(string assetName)
	{
		for (int i = 0; i < _jobList.Count; i++)
			if (_jobList[i].name.Contains(assetName))
				return true;
		return false;
	}

	//public static string FindJobOwnerForAssetPath(string assetPath)
	//{
	//	for (int i = 0; i < _jobList.Count; i++)
	//		if (assetPath.Contains(_jobList[i].name))
	//			return _jobList[i].owner;
	//	return null;
	//}

	static string _JobNameToPath(string name)
	{
		if (!name.StartsWith("Assets"))
			name = "Assets/" + name;
		name = name.Replace('/', '!');
		string path = _jobServerPath.value + "\\" + name + ".txt";
		return path;
	}
}
