using UnityEngine;
using UnityEditor;

/// <summary>
/// UIGradientSprite inspector.
/// </summary>

[CustomEditor(typeof(UIGradientSprite))]

public class UIGradientSpriteInspector : UISpriteInspector
{
	protected override void DrawCustomProperties()
	{
		NGUIEditorTools.DrawProperty("MidHeight", serializedObject, "_midHeight", GUILayout.MinWidth(20f));
		NGUIEditorTools.DrawProperty("BottomAlpha", serializedObject, "_bottomAlpha", GUILayout.MinWidth(20f));
		GUILayout.Space(4f);
		base.DrawCustomProperties();
	}


	//public override void OnInspectorGUI()
	//{
	//	NGUIEditorTools.DrawSeparator();
	//	EditorGUIUtility.labelWidth = 80f;
	//	UIBattleCardSprite sprite = target as UIBattleCardSprite;

	//	float newMidHeight = EditorGUILayout.FloatField("MidHeight", sprite._midHeight);
	//	if (newMidHeight != sprite._midHeight)
	//	{
	//		sprite._midHeight = newMidHeight;
	//		FrUtil.SetDirty(sprite);
	//	}
	//}
}
