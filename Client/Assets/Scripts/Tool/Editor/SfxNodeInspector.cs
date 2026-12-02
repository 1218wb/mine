using UnityEditor;
using UnityEngine;
using System.Collections;
using System.Collections.Generic;

[CustomEditor(typeof(SfxNode), true)]
public class SfxNodeInspector : Editor
{
	SfxNode m_node;

	bool m_needApplyPrefab = false;

	void OnDisable()
	{
		// 실행모드 직전 apply prefab을 해야 값을 잃어버리지 않는다
		if (m_needApplyPrefab && !Application.isPlaying)
			SfxEditorUtil.ApplyPrefab(m_node.gameObject);
		m_needApplyPrefab = false;
	}

	public override void OnInspectorGUI()
	{
		m_node = target as SfxNode;

		if (!m_node)
			return;


		serializedObject.Update();
		NGUIEditorTools.DrawProperty("FirstFrameHide", serializedObject, "_firstFrameHideOption");
		NGUIEditorTools.DrawProperty("WidgetWidth", serializedObject, "_widgetWidth");
		NGUIEditorTools.DrawProperty("WidgetHeight", serializedObject, "_widgetHeight");
		serializedObject.ApplyModifiedProperties();


		Sfx sfxCont = NGUITools.FindInParents<Sfx>(m_node.gameObject);
		if (!sfxCont)
			return;

		GUILayout.BeginVertical();

		GUILayout.Space(10);
		SfxEditorUtil.DrawCaptionSeparator("Param Slots");

		SfxParamSlot[] slotList = sfxCont.paramSlots;
		int slotListLength = slotList==null ? 0 : slotList.Length;
		string[] slotNames = new string[slotListLength + 1];
		slotNames[0] = "none";
		for (int i = 0; i < slotListLength; ++i)
		{
			string name = slotList[i].name;
			slotNames[i + 1] = string.IsNullOrEmpty(name) ? string.Format("no name{0}", i) : name;
		}
		int index = (0 <= m_node._paramSlotIdx && m_node._paramSlotIdx < slotListLength) ? m_node._paramSlotIdx + 1 : 0;
		int newIndex = EditorGUILayout.Popup("Use ParamSlot:", index, slotNames);
		if (newIndex != index)
		{
			if (newIndex == 0)
				m_node._paramSlotIdx = -1;
			else
				m_node._paramSlotIdx = newIndex - 1;
			SetTargetDirty();
			//node.TryReplaceResource();
		}
		bool newNeedTranslate = EditorGUILayout.Toggle("번역시행", m_node._needTranslate);
		if (newNeedTranslate != m_node._needTranslate)
		{
			m_node._needTranslate = newNeedTranslate;
			SetTargetDirty();
		}
		GUILayout.Space(10);

		//OnInspectorGUI_ChangeWidgetType();
		
		

		GUILayout.EndVertical();
	}

	//void OnInspectorGUI_ChangeWidgetType()
	//{
	//	SfxEditorUtil.DrawCaptionSeparator("Change Widget Type");

	//	string[] textureTypes = new string[5];
	//	textureTypes[0] = "None";
	//	textureTypes[1] = typeof(UITexture).ToString();
	//	textureTypes[2] = typeof(UIUVAnimTexture).ToString();
	//	textureTypes[3] = typeof(UISprite).ToString();
	//	textureTypes[4] = typeof(UISpriteAnimation).ToString();

	//	int typeIndex = 0;
	//	if (m_node.GetComponent<UITexture>())
	//		typeIndex = 1;
	//	if (m_node.GetComponent<UIUVAnimTexture>())
	//		typeIndex = 2;
	//	if (m_node.GetComponent<UISprite>())
	//		typeIndex = 3;
	//	if (m_node.GetComponent<UISpriteAnimation>())
	//		typeIndex = 4;
	//	bool wasTexture = (typeIndex == 1 || typeIndex == 2);

	//	int newTypeIndex = EditorGUILayout.Popup("Change widget type:", typeIndex, textureTypes);
	//	if (newTypeIndex != typeIndex && SfxEditorUtil.MsgBox_OkCancel("Want to change to '" + textureTypes[newTypeIndex] + "' ?"))
	//	{
	//		//Material mtrl = (typeIndex != 0) ? m_node.GetComponent<UIWidget>().material : null;
	//		if (typeIndex == 1)
	//			Object.DestroyImmediate(m_node.GetComponent<UITexture>());
	//		else if (typeIndex == 2)
	//			Object.DestroyImmediate(m_node.GetComponent<UIUVAnimTexture>());
	//		else if (typeIndex == 3 && (newTypeIndex==1||newTypeIndex==2))
	//			Object.DestroyImmediate(m_node.GetComponent<UISprite>());
	//		else if (typeIndex == 4)
	//			Object.DestroyImmediate(m_node.GetComponent<UISpriteAnimation>());

	//		if (newTypeIndex == 1)
	//			m_node.gameObject.AddComponent<UITexture>();
	//		else if (newTypeIndex == 2)
	//			m_node.gameObject.AddComponent<UIUVAnimTexture>();
	//		else if (newTypeIndex == 3 && wasTexture)
	//			m_node.gameObject.AddComponent<UISprite>();
	//		else if (newTypeIndex == 4)
	//			m_node.gameObject.AddComponent<UISpriteAnimation>();

	//		//if (newTypeIndex != 0)
	//		//	m_node.gameObject.GetComponent<UIWidget>().material = mtrl;

	//	}
	//}

	static public int SfxVariantField(SfxNode node, int index, string field, params GUILayoutOption[] options)
	{
		Sfx cont = NGUITools.FindInParents<Sfx>(node.gameObject);
		if (!cont)
			return -1;

		SfxParamSlot[] slots = cont.paramSlots;
		return DrawSfxVariantList(field, slots, index, options);
	}

	static public int DrawSfxVariantList(string field, SfxParamSlot[] list, int index, params GUILayoutOption[] options)
	{
		if (list == null || list.Length == 0)
			return -1;

		if (index == -1)
			index = 0;

		if (index >= list.Length)
			return -1;

		string[] slotNames = new string[list.Length];
		for (int i = 0; i < list.Length; ++i)
			slotNames[i] = list[i].name;

		index = string.IsNullOrEmpty(field) ?
			EditorGUILayout.Popup(index, slotNames, options) :
			EditorGUILayout.Popup(field, index, slotNames, options);

		return index;
	}

	void SetTargetDirty()
	{
		FrUtil.SetDirty(m_node.gameObject);
		m_needApplyPrefab = true;
	}

}
