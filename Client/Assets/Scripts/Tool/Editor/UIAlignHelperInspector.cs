using UnityEngine;
using System.Collections;
using UnityEditor;

[CustomEditor(typeof(UIAlignHelper))]
public class UIAlignHelperInspector : Editor {

	UIAlignHelper _target;

	public override void OnInspectorGUI()
	{
		_target = target as UIAlignHelper;

		EditorGUIUtility.labelWidth = 70;
		//int newColumns = EditorGUILayout.IntField("Columns", _target._columns);
		//if (newColumns != _target._columns)
		//{
		//	_target._columns = newColumns;
		//	_ReArrange();
		//}

		_target._columns = EditorGUILayout.IntField("Columns", _target._columns);
		GUILayout.Space(5);
		_target._widgetWidth = EditorGUILayout.IntField("Widget Width", _target._widgetWidth);
		_target._widgetHeight = EditorGUILayout.IntField("Widget Height", _target._widgetHeight);
		GUILayout.Space(5);
		_target._XInterval = EditorGUILayout.FloatField("X Interval", _target._XInterval);
		_target._YInterval = EditorGUILayout.FloatField("Y Interval", _target._YInterval);

		GUILayout.Space(10);

		// 
		Object dummy = EditorGUILayout.ObjectField("Auto Fill Helper", null, typeof(GameObject), true);
		if (dummy != null)
		{
			_target._objects = new Transform[Selection.gameObjects.Length];
			for (int i = 0; i < Selection.gameObjects.Length; i++)
				_target._objects[i] = Selection.gameObjects[i].transform;
			_target._objects.Sort(delegate(Transform a, Transform b) { return a.name.CompareTo(b.name); });
		}

		int oldObjCnt = _target._objects == null ? 0 : _target._objects.Length;
		int newObjCnt = Mathf.Clamp(EditorGUILayout.IntField("Object Cnt", oldObjCnt), 0, 1000);
		if (newObjCnt != oldObjCnt)
			_target._objects = _target._objects.Resize(newObjCnt);

		for (int i = 0; i < newObjCnt; i++)
			_target._objects[i] = EditorGUILayout.ObjectField("Obj" + i, _target._objects[i], typeof(Transform), true) as Transform;

		GUILayout.Button("Refresh", GUILayout.Width(200));
		
		if (GUI.changed) {
			_target.ReArrange();
			FrUtil.SetDirty(_target);
		}

		UIAlignHelper._autoArrange = EditorGUILayout.Toggle("Auto Refresh", UIAlignHelper._autoArrange);
	}


	
}
