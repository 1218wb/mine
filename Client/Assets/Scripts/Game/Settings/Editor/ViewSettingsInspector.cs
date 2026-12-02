using UnityEngine;
using UnityEditor;
using System.Collections.Generic;
using System.IO;

[CustomEditor(typeof(ViewSettings))]
public class ViewSettingsInspector : Editor
{
	//--ViewSettings _target;
	public override void OnInspectorGUI()
	{
		//--_target = target as ViewSettings;

		base.DrawDefaultInspector();

		GUILayout.Space(10);
		if (NGUIEditorTools.DrawHeader("도구", true))
		{
			NGUIEditorTools.BeginContents();

			NGUIEditorTools.EndContents();
		}
	}
	
}