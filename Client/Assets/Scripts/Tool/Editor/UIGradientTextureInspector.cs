using UnityEngine;
using UnityEditor;

/// <summary>
/// UIGradientTexture inspector.
/// </summary>

[CustomEditor(typeof(UIGradientTexture))]

public class UIGradientTextureInspector : UITextureInspector
{
	protected override void DrawCustomProperties()
	{
		NGUIEditorTools.DrawProperty("MidHeight", serializedObject, "_midHeight", GUILayout.MinWidth(20f));
		NGUIEditorTools.DrawProperty("BottomAlpha", serializedObject, "_bottomAlpha", GUILayout.MinWidth(20f));
		GUILayout.Space(4f);
		base.DrawCustomProperties();
	}
}
