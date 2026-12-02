using UnityEditor;
using UnityEngine;
using System.Collections.Generic;

/// <summary>
/// 수평 스큐 기능을 가진 UISprite
/// </summary>

[CanEditMultipleObjects]
[CustomEditor(typeof(UISpriteSkew), true)]
public class UISpriteSkewInspector : UISpriteInspector
{
	protected override void DrawCustomProperties()
	{
		NGUIEditorTools.DrawProperty("Horz Skew", serializedObject, "mHorzSkew");
		base.DrawCustomProperties();
	}
}
