using UnityEngine;
using UnityEditor;

/// <summary>
/// UIGradientTexture inspector.
/// </summary>

[CustomEditor(typeof(UILineTexture))]

public class UILineTextureInspector : UITextureInspector
{
	public override void OnSceneGUI()
	{
		//UnityEditor.Tools.hidden = true;

		_hideHandlesInstant = true;
		base.OnSceneGUI();
		_hideHandlesInstant = false;
		//NGUIEditorTools.HideMoveTool(true);
	}

	protected override void DrawCustomProperties()
	{
		//UILineSprite myTarget = target as UILineSprite;

		//GUI.changed = false;

		NGUIEditorTools.DrawProperty("Width", serializedObject, "_width");
		//NGUIEditorTools.DrawProperty("Subdivision", serializedObject, "_subdivision");
		NGUIEditorTools.DrawProperty("WrapSize", serializedObject, "_wrapSize");
		NGUIEditorTools.DrawProperty("TexcoordHorz", serializedObject, "_texcoordHorz");
		NGUIEditorTools.DrawProperty("Speed", serializedObject, "_speed");
		GUILayout.Space(5);
		FrEditorUtil.DrawListProperty(serializedObject, "_points");
		
		GUILayout.Space(4f);
		base.DrawCustomProperties();

		////{{ base.DrawCustomProperties() 에서 컬러만 추려낸 것
		//// 이 widget이 붙어있는 panel을 출력
		//if (mWidget.panel != null)
		//	EditorGUILayout.LabelField("Attached Panel: " + mWidget.panel.name);

		//if (NGUISettings.unifiedTransform)
		//{
		//	DrawColor(serializedObject, mWidget);
		//}
		//else DrawInspectorProperties(serializedObject, mWidget, true);
		////}}
	}


	//protected override bool ShouldDrawProperties()
	//{
	//	GUILayout.BeginHorizontal();
	//	if (NGUIEditorTools.DrawPrefixButton("Atlas"))
	//		ComponentSelector.Show<UIAtlas>(OnSelectAtlas);
	//	SerializedProperty atlas = NGUIEditorTools.DrawProperty("", serializedObject, "mAtlas", GUILayout.MinWidth(20f));

	//	if (GUILayout.Button("Edit", GUILayout.Width(40f)))
	//	{
	//		if (atlas != null)
	//		{
	//			UIAtlas atl = atlas.objectReferenceValue as UIAtlas;
	//			NGUISettings.atlas = atl;
	//			NGUIEditorTools.Select(atl.gameObject);
	//		}
	//	}

	//	if (GUILayout.Button("기본", GUILayout.Width(40f)))
	//	{
	//		string path = "Assets/GUI/Atlas/UiAtlas/UiAtlas.prefab";
	//		Object commonAtlas = AssetDatabase.LoadAssetAtPath(path, typeof(GameObject));
	//		if (commonAtlas != null)
	//			OnSelectAtlas(commonAtlas);
	//	}

	//	GUILayout.EndHorizontal();

	//	SerializedProperty sp = serializedObject.FindProperty("mSpriteName");
	//	NGUIEditorTools.DrawAdvancedSpriteField(atlas.objectReferenceValue as UIAtlas, sp.stringValue, SelectSprite, false);
	//	return true;
	//}

	

}
