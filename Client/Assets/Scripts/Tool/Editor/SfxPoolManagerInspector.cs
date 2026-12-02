using UnityEngine;
using UnityEditor;
using System.Collections.Generic;
using System.Text;
using System.Collections;

[CustomEditor(typeof(SfxPoolManager), true)]
public class SfxPoolManagerInspector : Editor
{
	SfxPoolManager _target;

	void OnEnable()
	{
		EditorApplication.update += OnUpdate;
	}
	void OnDisable()
	{
		EditorApplication.update -= OnUpdate;
	}

	void OnUpdate()
	{
		Repaint();
	}

	public override void OnInspectorGUI()
	{
		_target = target as SfxPoolManager;

		if (GUILayout.Button("test", GUILayout.Width(100)))
		{
			Test();
		}
		foreach (KeyValuePair<string, ISfxPool> entry in _target._poolDic)
		{
			if (NGUIEditorTools.DrawHeader(entry.Key, true))
			{
				NGUIEditorTools.BeginContents();
				ISfxPool pool = entry.Value;
				GUILayout.Label(string.Format("Total:{0} preload:{1} maxActives:{2}", pool.idleList.Count + pool.activeList.Count, pool.preloadCnt, pool.maxActiveCnt));
				GUILayout.Label(string.Format("Idles:{0} Actives:{1}", pool.idleList.Count, pool.activeList.Count));
				GUILayout.Label("■Idle List");
				for (int i = 0; i < pool.idleList.Count; i++)
				{
					GUILayout.BeginHorizontal();
					EditorGUILayout.ObjectField(pool.idleList[i], typeof(Sfx), true);
					GUILayout.EndHorizontal();
				}
				GUILayout.Space(5);
				GUILayout.Label("■Active List");
				for (int i = 0; i < pool.activeList.Count; i++)
				{
					GUILayout.BeginHorizontal();
					EditorGUILayout.ObjectField(pool.activeList[i], typeof(Sfx), true);
					GUILayout.EndHorizontal();
				}
				NGUIEditorTools.EndContents();
			}
		}
	}

	void Test()
	{
		
		
	}

}
