//----------------------------------------------
//            NGUI: Next-Gen UI kit
// Copyright © 2011-2016 Tasharen Entertainment
//----------------------------------------------

using UnityEngine;
using UnityEditor;

[CustomEditor(typeof(TweenRepeater))]
public class TweenDelayInspector : UITweenerEditor
{
	public override void OnInspectorGUI()
	{
		GUILayout.Space(6f);
		NGUIEditorTools.SetLabelWidth(120f);

		TweenRepeater tw = target as TweenRepeater;

		NGUIEditorTools.BeginContents();
		NGUIEditorTools.SetLabelWidth(110f);

		GUI.changed = false;
		
		GUILayout.BeginHorizontal();
		float dur = EditorGUILayout.FloatField("Duration", tw.duration, GUILayout.Width(170f));
		GUILayout.Label("seconds");
		GUILayout.EndHorizontal();

		GUILayout.BeginHorizontal();
		float del = EditorGUILayout.FloatField("Start Delay", tw.delay, GUILayout.Width(170f));
		GUILayout.Label("seconds");
		GUILayout.EndHorizontal();

		//int tg = EditorGUILayout.IntField("Tween Group", tw.tweenGroup, GUILayout.Width(170f));
		bool ts = EditorGUILayout.Toggle("Ignore TimeScale", tw.ignoreTimeScale);

#if NGUI_CUSTOM_013
			bool resetOnEnable = EditorGUILayout.Toggle(new GUIContent("Reset On Enable", "재활성화시 첫 프레임으로 복귀한다"), tw.resetOnEnable);
#endif

		if (GUI.changed)
		{
			NGUIEditorTools.RegisterUndo("Tween Change", tw);
			//tw.method = method;
			tw.ignoreTimeScale = ts;
			//tw.tweenGroup = tg;
			tw.duration = dur;
			tw.delay = del;

#if NGUI_CUSTOM_013
				tw.resetOnEnable = resetOnEnable;
#endif
			NGUITools.SetDirty(tw);
		}
		NGUIEditorTools.EndContents();

		NGUIEditorTools.SetLabelWidth(80f);
		NGUIEditorTools.DrawEvents("On Finished", tw, tw.onFinished);
	}
}
