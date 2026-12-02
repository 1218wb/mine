#define NGUI_CUSTOM_001 // 편의기능
//-------------------------------------------------
//            NGUI: Next-Gen UI kit
// Copyright © 2011-2019 Tasharen Entertainment Inc
//-------------------------------------------------

using UnityEditor;
using UnityEngine;

/// <summary>
/// Inspector class used to edit UISprites.
/// </summary>

[CanEditMultipleObjects]
[CustomEditor(typeof(UISprite), true)]
public class UISpriteInspector : UIBasicSpriteEditor
{
	/// <summary>
	/// Atlas selection callback.
	/// </summary>

	public /*public: UILineSpriteInspacter에서 사용*/ void OnSelectAtlas(Object obj)
	{
		// Legacy atlas support
		if (obj != null && obj is GameObject) obj = (obj as GameObject).GetComponent<UIAtlas>();

		serializedObject.Update();

		var oldAtlas = serializedObject.FindProperty("mAtlas");
		if (oldAtlas != null) oldAtlas.objectReferenceValue = obj;

		serializedObject.ApplyModifiedProperties();
		NGUITools.SetDirty(serializedObject.targetObject);
		NGUISettings.atlas = obj as INGUIAtlas;
	}

	/// <summary>
	/// Sprite selection callback function.
	/// </summary>
	public /*public: UILineSpriteInspacter에서 사용*/ void SelectSprite (string spriteName)
	{
		serializedObject.Update();
		SerializedProperty sp = serializedObject.FindProperty("mSpriteName");
		sp.stringValue = spriteName;
		serializedObject.ApplyModifiedProperties();
		NGUITools.SetDirty(serializedObject.targetObject);
		NGUISettings.selectedSprite = spriteName;
	}

	/// <summary>
	/// Draw the atlas and sprite selection fields.
	/// </summary>

	protected override bool ShouldDrawProperties ()
	{
		var atlasProp = serializedObject.FindProperty("mAtlas");
		var obj = atlasProp.objectReferenceValue;
		var atlas = obj as INGUIAtlas;

		GUILayout.BeginHorizontal();

		if (NGUIEditorTools.DrawPrefixButton("Atlas")) ComponentSelector.Show(atlas, OnSelectAtlas);


#if NGUI_CUSTOM_001
		UISprite thisTarget = target as UISprite;
		bool isChildOfCoreUi = (thisTarget != null) && FrUtil.IsChildOfAPKCoreUi(thisTarget.transform);

		//CHECK
		NGUIAtlas nguiAtlas = atlas as NGUIAtlas;
		bool isWrongUseAtlas = nguiAtlas != null && nguiAtlas.name != "CoreUiAtlas";
#endif

#if NGUI_CUSTOM_001
		//CHECK
		//if (isChildOfCoreUi || uiAtlas != null && uiAtlas.name == "CoreUiAtlas")
		//	GUI.color = new Color(1, 0.8f, 0.4f);
		//if (isWrongUseAtlas)
		//	GUI.color = Color.red;
#endif

		atlasProp = NGUIEditorTools.DrawProperty("", serializedObject, "mAtlas", GUILayout.MinWidth(20f));

#if NGUI_CUSTOM_001
			GUI.color = Color.white;
#endif

		if (GUILayout.Button("Edit", GUILayout.Width(40f)) && atlas != null)
		{
			NGUISettings.atlas = atlas;
			NGUIEditorTools.Select(atlas as Object);
		}

#if NGUI_CUSTOM_001
		if (GUILayout.Button("기본", GUILayout.Width(40f)))
		{
			string path = isChildOfCoreUi ? "Assets/GUI/Atlas/CoreUiAtlas/CoreUiAtlas.asset" : "Assets/GUI/Atlas/UiAtlas/UiAtlas.asset";
			Object commonAtlas = AssetDatabase.LoadAssetAtPath(path, typeof(Object));
			if (commonAtlas != null)
				OnSelectAtlas(commonAtlas);
		}
#endif

		// Legacy atlas support
		if (atlasProp.objectReferenceValue != null && atlasProp.objectReferenceValue is GameObject)
			atlasProp.objectReferenceValue = (atlasProp.objectReferenceValue as GameObject).GetComponent<UIAtlas>();

		GUILayout.EndHorizontal();
		var sp = serializedObject.FindProperty("mSpriteName");
		NGUIEditorTools.DrawAdvancedSpriteField(atlas, sp.stringValue, SelectSprite, false);
		NGUIEditorTools.DrawProperty("Material", serializedObject, "mMat");

		SerializedProperty fa = serializedObject.FindProperty("mFixedAspect");
		bool before = fa.boolValue;
		NGUIEditorTools.DrawProperty("Fixed Aspect", fa);
		if (fa.boolValue != before) (target as UIWidget).drawRegion = new Vector4(0f, 0f, 1f, 1f);

		if (fa.boolValue)
		{
			EditorGUILayout.HelpBox("Note that Fixed Aspect mode is not compatible with Draw Region modifications done by sliders and progress bars.", MessageType.Info);
		}

		return true;
	}

	/// <summary>
	/// All widgets have a preview.
	/// </summary>

	public override bool HasPreviewGUI ()
	{
		return (Selection.activeGameObject == null || Selection.gameObjects.Length == 1);
	}

	/// <summary>
	/// Draw the sprite preview.
	/// </summary>

	public override void OnPreviewGUI (Rect rect, GUIStyle background)
	{
		var sprite = target as UISprite;
		if (sprite == null || !sprite.isValid) return;

		var tex = sprite.mainTexture as Texture2D;
		if (tex == null) return;

		var sd = sprite.GetSprite(sprite.spriteName);
		NGUIEditorTools.DrawSprite(tex, rect, sd, sprite.color);
	}
}
