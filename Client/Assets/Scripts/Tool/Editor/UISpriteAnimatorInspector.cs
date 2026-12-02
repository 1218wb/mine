using UnityEngine;
using UnityEditor;

/// <summary>
/// UISpriteAnimator inspector.
/// </summary>

[CustomEditor(typeof(UISpriteAnimator))]
public class UISpriteAnimatorInspector : UISpriteAnimationInspector
{
	public override void OnInspectorGUI()
	{
		NGUIEditorTools.DrawSeparator();
		EditorGUIUtility.labelWidth = 80f;
		UISpriteAnimator anim = target as UISpriteAnimator;

		float fps = EditorGUILayout.FloatField("Frame Rate", anim.framesPerSecond);
		fps = Mathf.Clamp(fps, 1f, 60f);

		if (anim.framesPerSecond != fps)
		{
			NGUIEditorTools.RegisterUndo("Sprite Animation Change", anim);
			anim.framesPerSecond = fps;
			FrUtil.SetDirty(anim);
		}

		string namePrefix = EditorGUILayout.TextField("Name Prefix", (anim.namePrefix != null) ? anim.namePrefix : "");

		if (anim.namePrefix != namePrefix)
		{
			NGUIEditorTools.RegisterUndo("Sprite Animation Change", anim);
			anim.namePrefix = namePrefix;
			FrUtil.SetDirty(anim);
		}
	}
}