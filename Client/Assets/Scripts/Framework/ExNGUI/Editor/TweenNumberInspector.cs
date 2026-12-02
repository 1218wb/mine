//----------------------------------------------
//            NGUI: Next-Gen UI kit
// Copyright © 2011-2016 Tasharen Entertainment
//----------------------------------------------

using UnityEngine;
using UnityEditor;

[CustomEditor(typeof(TweenNumber))]
public class TweenNumberInspector : UITweenerEditor
{
	public override void OnInspectorGUI()
	{
		GUILayout.Space(6f);
		NGUIEditorTools.SetLabelWidth(120f);

		TweenNumber tw = target as TweenNumber;
		GUI.changed = false;

		long from = EditorGUILayout.LongField("From", tw.from);
		long to = EditorGUILayout.LongField("To", tw.to);
		UILabel label = EditorGUILayout.ObjectField("UILabel", tw.label, typeof(UILabel), true) as UILabel;
		//bool localize = EditorGUILayout.Toggle("Localize", tw.localize);

		if (from < 0f) from = 0;
		if (to < 0f) to = 0;

		
		if (GUI.changed)
		{
			NGUIEditorTools.RegisterUndo("Tween Change", tw);
			tw.from = from;
			tw.to = to;
			tw.label = label;
			//tw.localize = localize;
			NGUITools.SetDirty(tw);
		}

		DrawCommonProperties();
	}
}
