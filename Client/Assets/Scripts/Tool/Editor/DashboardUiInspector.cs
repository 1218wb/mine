using System;
using System.Linq;
using UnityEngine;
using UnityEditor;
using System.Collections;

[CustomEditor(typeof(DashboardUi))]
public class DashboardUiCtrlInspector : Editor
{
	DashboardUi _target;
	public override void OnInspectorGUI()
	{
		base.OnInspectorGUI();

		_target = target as DashboardUi;

		GUILayout.BeginHorizontal();
		DashboardLayoutType newType = (DashboardLayoutType)EditorGUILayout.EnumPopup("레이아웃 타입", _target._layoutType);
		if (newType != _target._layoutType)
			_target.ShowWithLayout(newType);
		if(GUILayout.Button("갱신", GUILayout.Width(50)))
			_target.ShowWithLayout(newType);
		GUILayout.EndHorizontal();
		
	}
}
