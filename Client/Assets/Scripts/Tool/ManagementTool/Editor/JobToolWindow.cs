using UnityEngine;
using UnityEditor;
using System.Collections;
using System.Collections.Generic;
using System.Text;
using System.IO;
using System;

public class JobToolWindow : EditorWindow
{
	EditorPrefBool _showConfig = new EditorPrefBool("JobTool.showConfig");
	public static JobToolWindow Instance;

	[MenuItem("Tools/Job Tool")]
	static void ShowWindow()
	{
		JobToolWindow wnd = (JobToolWindow)EditorWindow.GetWindow(typeof(JobToolWindow));
		wnd.titleContent = new GUIContent("Job Tool");
		wnd.Init();
		wnd.Show();
	}
	void OnEnable()
	{
		Instance = this;
	}

	void OnDisable()
	{
		Instance = null;
	}

	public void Init()
	{

	}

	public void LazyRefresh()
	{
		Repaint();
	}

	Vector2 _scrollPos = Vector2.zero;
	//bool _sharingErrorRetry = false;

	void OnGUI()
	{
		EditorGUIUtility.labelWidth = 70;
		//EditorGUIUtility.fieldWidth = 100;

		GUILayout.BeginHorizontal();
		{
			FrEditorUtil.HelpButtonOnCurrLine("https://docs.google.com/document/d/159UPhi9g7GP5BHeLzJjcWgF8uXgdavQ2eMsbIMQ983A");

			JobToolUtil.useJobTool = GUILayout.Toggle(JobToolUtil.useJobTool, string.Empty);
			GUILayout.Label("JobTool 사용");

			if (GUILayout.Button("설정" + (_showConfig.value ? "▼" : "▲"), GUILayout.Width(50)))
				_showConfig.value = !_showConfig.value;

			GUILayout.FlexibleSpace();
		}
		GUILayout.EndHorizontal();

		if (!JobToolUtil.useJobTool)
			return;

		if (_showConfig.value)
		{
			JobToolUtil._userName.value = EditorGUILayout.TextField("UserName", JobToolUtil._userName.value);
			string newPath = EditorGUILayout.TextField("JobServer", JobToolUtil._jobServerPath.value);
			if (newPath != JobToolUtil._jobServerPath.value)
			{
				newPath = newPath.TrimEnd(new char[] { ' ', '\\', '/' }).Replace('/', '\\');
				newPath = newPath.TrimEnd(new char[] { ' ' });
				JobToolUtil._jobServerPath.value = newPath;
			}
		}

		if (GUILayout.Button("내 작업 모두 해제", GUILayout.Width(120)))
		{
			if (FrEditorUtil.ConfirmMsgBox("내 작업을 모두 해제하시겠습니까?"))
				JobToolUtil.DeleteAllMyJobs();
		}
		NGUIEditorTools.DrawSeparator();
		_DrawJobList();
	}


	bool _DrawJobList()
	{
		bool noError = true;

		_scrollPos = GUILayout.BeginScrollView(_scrollPos);

		List<JobToolUtil.Job> jobListClone = new List<JobToolUtil.Job>(JobToolUtil._jobList);

		Color oldColor = GUI.color;
		GUI.color = Color.yellow;
		_DrawJobListPartial(jobListClone, true);
		GUI.color = new Color(1, 0.7f, 1);
		_DrawJobListPartial(jobListClone, false);
		GUI.color = oldColor;

		GUI.EndScrollView();
		return noError;
	}

	void _DrawJobListPartial(List<JobToolUtil.Job> jobListClone, bool isMine)
	{
		foreach (JobToolUtil.Job job in jobListClone)
		{
			if (isMine && job.owner != JobToolUtil._userName.value)
				continue;
			if (!isMine && job.owner == JobToolUtil._userName.value)
				continue;
			GUILayout.BeginHorizontal();

			int lastSlash = job.name.LastIndexOf('/');
			string fileName = (lastSlash == -1) ? job.name : job.name.Substring(lastSlash + 1);
			if (GUILayout.Button(fileName, EditorStyles.label, GUILayout.Width(Screen.width - 150)))
			{
				Selection.activeObject = AssetDatabase.LoadAssetAtPath("Assets/" + job.name, typeof(UnityEngine.Object));
				EditorGUIUtility.PingObject(Selection.activeObject);
			}
			GUILayout.Label(job.owner == string.Empty ? "------" : job.owner, GUILayout.Width(50));


			if (GUILayout.Button("소유", GUILayout.Width(40)))
			{
				if (job.owner == "" || FrEditorUtil.ConfirmMsgBox("현재 '" + job.owner + "'님이 사용중입니다. '본인'으로 강제로 바꾸시겠습니까?"))
					JobToolUtil.DoOwnJob(job.name);
			}

			if (GUILayout.Button("해제", GUILayout.Width(40)))
			{
				string msg = "[" + job.name + "] 작업을 해제하시겠습니까?";
				if (job.owner != JobToolUtil._userName.value)
					msg = "현재 '" + job.owner + "'님이 사용중입니다. \n\n" + msg;
				if (FrEditorUtil.ConfirmMsgBox(msg))
					JobToolUtil.DeleteJob(job.name);
			}
			GUILayout.EndHorizontal();
		}
	}

	//void RenameJob(string oldName, string newName)
	//{
	//	System.IO.File.Move(JobNameToPath(oldName), JobNameToPath(newName));
	//	_renameTarget = null;
	//	_newFileName = string.Empty;
	//	Repaint();
	//}




}
