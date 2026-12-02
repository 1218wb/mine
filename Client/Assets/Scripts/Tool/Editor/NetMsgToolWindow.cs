using UnityEngine;
using UnityEditor;
using System.Collections.Generic;
using System;

public class NetMsgToolWindow : EditorWindow
{
	Vector2 _scroll = Vector2.zero;

	[MenuItem("Tools/NetMsg Tool")]
	static void StaticInit()
	{
		NetMsgToolWindow wnd = (NetMsgToolWindow)EditorWindow.GetWindow(typeof(NetMsgToolWindow));
		wnd.titleContent = new GUIContent("NetMsg Tool");
		wnd.Init();
		wnd.Show();
	}

	void Init()
	{

	}

	void OnEnable()
	{
		EditorApplication.update += UpdateInEditMode;
	}

	void OnDisable()
	{
		EditorApplication.update -= UpdateInEditMode;
	}

	int frameCnt = 0;
	void UpdateInEditMode()
	{
		if ((frameCnt++ % 30) == 0)
			Repaint();
	}

	void OnGUI()
	{
		if (NetMsgRecordStorage.Instance == null)
		{
			GUILayout.Label("NetMsgRecordStorage Instance없음");
			return;
		}

		NetMsgRecordStorage storage = NetMsgRecordStorage.Instance;

		GUILayout.BeginHorizontal();
		if(GUILayout.Button("모두삭제", GUILayout.Width(100)))
		{
			storage._records.Clear();
		}
		GUILayout.FlexibleSpace();
		GUILayout.Label("최대갯수", GUILayout.Width(100));
		storage._maxRecords = Mathf.Clamp(EditorGUILayout.IntField(storage._maxRecords), 0, 1000);

		GUILayout.EndHorizontal();

		GUILayout.Space(5);

		_scroll = GUILayout.BeginScrollView(_scroll);
		GUI.changed = false; // 스크롤에 의해 modified 켜지는 걸 막음

		try
		{
			_DrawMsgList();
		}
		catch (Exception e)
		{
			GUILayout.Label("Error:" + e.Message);
		}

		
		GUILayout.EndScrollView();
	}

	static GUIStyle _customLabelStyle;
	static GUIStyle CustomLabelStyle
	{
		get
		{
			if (_customLabelStyle == null)
				_customLabelStyle = new GUIStyle(UnityEditorInternal.InternalEditorUtility.HasPro() ? EditorStyles.label : EditorStyles.whiteLabel);
			return _customLabelStyle;
		}
	}
	static GUIStyle _customButtonStyle;
	static GUIStyle CustomButtonStyle
	{
		get
		{
			if (_customButtonStyle == null)
				_customButtonStyle = new GUIStyle(EditorStyles.miniButton);
			
			return _customButtonStyle;
		}
	}

	void _DrawMsgList()
	{
		List<NetMsgRecordStorage.Record> records = NetMsgRecordStorage.Instance._records;

		//FrEditorUtil.FillRectBelow(0, 0, new Color(1, 1, 1, 1f));
		
		//FrEditorUtil.FillRect(new Rect(0, 0, Screen.width, 2), new Color(0, 0, 0, 0.2f), true);
		//FrEditorUtil.FillRect(new Rect(0, 0, Screen.width, 20), new Color(1, 1, 1, 1f), true);

		for (int i = 0; i < records.Count; i++)
		{
			//FrEditorUtil.FillRect(new Rect(0, 0, Screen.width, 2), new Color(0, 0, 0, 0.2f), true);
			FrEditorUtil.FillRect(new Rect(0, 0, Screen.width*2, 18), i%2==0 ? new Color(0.85f, 0.85f, 0.85f, 1) : new Color(0.9f, 0.9f, 0.9f, 1), false);

			NetMsgRecordStorage.Record record = records[i];
			GUILayout.BeginHorizontal();
			{
				GUI.color = record.title.EndsWith("Error") ? Color.red: record.isRequest ? new Color(0f, 0f, 0.7f):  record.reqNo==-1 ? new Color(0.5f, 0.1f, 0.1f) : new Color(0.2f, 0.2f, 1f);

				GUILayout.Label(DateUtil.FormatTime_HHMMSS(record.time), CustomLabelStyle, GUILayout.Width(60));
				bool doCopy = GUILayout.Button("복사", CustomButtonStyle, GUILayout.Width(40));
				if (doCopy)
				{
					ClipboardUtil.clipboard = Newtonsoft.Json.Linq.JValue.Parse(record.msg).ToString(Newtonsoft.Json.Formatting.Indented);
				}
				GUILayout.Space(3);

				GUILayout.Label((record.isRequest ? "<< " : " >> ") + record.title + " " + (record.msg.Length > 200 ? (record.msg.Substring(0, 200) + "..") : record.msg), CustomLabelStyle);

				GUI.color = Color.white;

				
			}
			GUILayout.EndHorizontal();

			
		}
	}
}