using UnityEngine;
using UnityEditor;

[CustomEditor(typeof(UILightSweepTextureUVTween))]
public class UILightSweepTextureUVTweenEditor : UITweenerEditor
{
	public override void OnInspectorGUI ()
	{
		GUILayout.Space(6f);
		NGUIEditorTools.SetLabelWidth(120f);

		UILightSweepTextureUVTween tw = target as UILightSweepTextureUVTween;
		GUI.changed = false;

		float from = EditorGUILayout.FloatField("From", tw.from);
		float to = EditorGUILayout.FloatField("To", tw.to);
		float secondChannelDelay = EditorGUILayout.FloatField("2nd Ch. DelayTime", tw.secondChannelDelayTime);

		if (GUI.changed)
		{
			NGUIEditorTools.RegisterUndo("Tween Change", tw);
			tw.from = from;
			tw.to = to;
			tw.secondChannelDelayTime = secondChannelDelay;
			NGUITools.SetDirty(tw);
		}

		DrawCommonProperties();
	}
}
