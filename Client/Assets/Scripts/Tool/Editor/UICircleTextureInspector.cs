using UnityEngine;
using UnityEditor;

/// <summary>
/// UIGradientTexture inspector.
/// </summary>

[CustomEditor(typeof(UICircleTexture))]

public class UICircleTextureInspector : UITextureInspector
{
	protected override void DrawCustomProperties()
	{
		NGUIEditorTools.DrawProperty("Division 8X", serializedObject, "_division8x", GUILayout.MinWidth(20f));
		GUILayout.Space(4f);
		base.DrawCustomProperties();
	}
}
