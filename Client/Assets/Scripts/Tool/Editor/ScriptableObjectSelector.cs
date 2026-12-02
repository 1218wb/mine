using UnityEditor;
using UnityEngine;
using System.Collections.Generic;

/// <summary>
/// ComponentSelector와 유사하게 인스펙터 상에서 ScriptableObject를 선택하는 용도로 쓰임
/// </summary>

public class ScriptableObjectSelector : ScriptableWizard
{
	public delegate void OnSelectionCallback(ScriptableObject obj);

	System.Type mType;
	OnSelectionCallback mCallback;
	ScriptableObject[] mObjects;

	static public void Draw<T>(string buttonName, T obj, OnSelectionCallback cb, params GUILayoutOption[] options) where T : ScriptableObject
	{
		GUILayout.BeginHorizontal();
		bool show = GUILayout.Button(buttonName, GUILayout.Width(76f));
#if !UNITY_3_4
		GUILayout.BeginVertical();
		GUILayout.Space(5f);
#endif
		T o = EditorGUILayout.ObjectField(obj, typeof(T), false, options) as T;
#if !UNITY_3_4
		GUILayout.EndVertical();
#endif
		GUILayout.EndHorizontal();


		if (show)
			Show<T>(cb);
		else if (o != obj)
			cb(o);

	}

	static public void Draw<T>(T obj, OnSelectionCallback cb, params GUILayoutOption[] options) where T : ScriptableObject
	{
		Draw<T>(typeof(T).ToString(), obj, cb, options);
	}

	static void Show<T>(OnSelectionCallback cb) where T : ScriptableObject
	{
		System.Type type = typeof(T);
		ScriptableObjectSelector selector = ScriptableWizard.DisplayWizard<ScriptableObjectSelector>("Select " + type.ToString());
		selector.mType = type;
		selector.mCallback = cb;
		selector.mObjects = Resources.FindObjectsOfTypeAll(type) as ScriptableObject[];
	}

	void OnGUI()
	{
		EditorGUIUtility.labelWidth = 80f;

		if (mObjects.Length == 0)
		{
			GUILayout.Label("No recently used " + mType.ToString() + " components found.\nTry drag & dropping one instead.");
		}
		else
		{
			GUILayout.Label("List of recently used components:");
			//NGUIEditorTools.DrawSeparator();

			ScriptableObject sel = null;

			foreach (ScriptableObject o in mObjects)
			{
				if (DrawObject(o))
				{
					sel = o;
				}
			}

			if (sel != null)
			{
				mCallback(sel);
				Close();
			}
		}
	}

	bool DrawObject(ScriptableObject so)
	{
		bool retVal = false;

		GUILayout.BeginHorizontal();
		{
			if (EditorUtility.IsPersistent(so))
			{
				GUILayout.Label("Asset", GUILayout.Width(80f));
			}
			else
			{
				GUI.color = Color.grey;
				GUILayout.Label("Object", GUILayout.Width(80f));
			}

			GUILayout.Label(so.name);
			GUI.color = Color.white;
			retVal = GUILayout.Button("Select", GUILayout.Width(60f));
		}
		GUILayout.EndHorizontal();
		return retVal;
	}
}
