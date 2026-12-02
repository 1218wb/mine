using UnityEngine;
using UnityEditor;
using System.Collections;
using System.Collections.Generic;
using System.Text;

public class TimeToolWindow : EditorWindow
{
	[MenuItem("Tools/Time Tool")]
	static void StaticInit()
	{
		TimeToolWindow wnd = (TimeToolWindow)EditorWindow.GetWindow(typeof(TimeToolWindow));
		wnd.titleContent = new GUIContent("Time Tool");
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
		if((frameCnt++ % 10) == 0)
			Repaint();
	}

	string[] factors = new string[] { "0.1", "0.2", "0.5", "1", "2", "5", "10", "50" };

	void OnGUI()
	{
		EditorGUIUtility.labelWidth = 120;

		TimeSystem timeSystem = TimeSystem.Instance;
		if (timeSystem == null)
		{
			EditorGUILayout.LabelField("실행모드가 아닙니다");
			return;
		}

		timeSystem._globalTimeScale = EditorGUILayout.Slider("Global Time Scale", timeSystem._globalTimeScale, 0, 10);
		//float[] factors = new float[] { 0.1f, 0.2f, 0.5f, 1f, 2f, 5f, 10f, 50f };
		
		int select = GUILayout.SelectionGrid(-1, factors, 5);
		if (select >= 0)
		{
			float mag = float.Parse(factors[select]);
			timeSystem._globalTimeScale = mag;
		}

		EditorGUILayout.LabelField("Instant Time Scale : " + timeSystem._instantTimeScale);
		EditorGUILayout.LabelField("Time.Time Scale : " + Time.timeScale);

		if (GUI.changed)
		{
			PlayerPrefs.SetFloat("TimeTool.timeScale", timeSystem._globalTimeScale);
		}
		
	}

}
