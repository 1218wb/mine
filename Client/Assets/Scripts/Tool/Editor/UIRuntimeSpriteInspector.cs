using UnityEngine;
using UnityEditor;

/// <summary>
/// UIGradientTexture inspector.
/// </summary>

[CustomEditor(typeof(UIRuntimeSprite))]

public class UIRuntimeSpriteInspector : UITextureInspector
{
	protected override bool ShouldDrawProperties()
	{
		return true;
	}

	protected override void DrawCustomProperties()
	{
		NGUIEditorTools.DrawProperty("RuntimeAtlas", serializedObject, "_atlas", GUILayout.MinWidth(20f));
		GUILayout.Space(4f);
		//base.DrawCustomProperties();
		DrawInspectorProperties(serializedObject, mWidget, true);
	}
}
