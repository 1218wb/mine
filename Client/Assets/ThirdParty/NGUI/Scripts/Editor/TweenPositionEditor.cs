//-------------------------------------------------
//            NGUI: Next-Gen UI kit
// Copyright © 2011-2019 Tasharen Entertainment Inc
//-------------------------------------------------

using UnityEngine;
using UnityEditor;

[CustomEditor(typeof(TweenPosition))]
public class TweenPositionEditor : UITweenerEditor
{
	public override void OnInspectorGUI ()
	{
		GUILayout.Space(6f);
		NGUIEditorTools.SetLabelWidth(120f);

		TweenPosition tw = target as TweenPosition;
		GUI.changed = false;

		Vector3 from = EditorGUILayout.Vector3Field("From", tw.from);
		Vector3 to = EditorGUILayout.Vector3Field("To", tw.to);
		bool onlyXPos = EditorGUILayout.Toggle("Only X Pos", tw.onlyXPos);
		bool onlyYPos = EditorGUILayout.Toggle("Only Y Pos", tw.onlyYPos);
		if (GUI.changed)
		{
			NGUIEditorTools.RegisterUndo("Tween Change", tw);
			tw.from = from;
			tw.to = to;
			tw.onlyXPos = onlyXPos;
			tw.onlyYPos = onlyYPos;
			NGUITools.SetDirty(tw);
		}

		DrawCommonProperties();
	}
}
