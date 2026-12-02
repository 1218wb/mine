using UnityEditor;
using UnityEngine;
using System.Collections;
using System.Collections.Generic;

[CustomEditor(typeof(SfxShaderChange))]
public class SfxShaderChangeInspector : Editor
{
	SfxShaderChange m_change;

	bool m_needApplyPrefab = false;

	void OnDisable()
	{
		// 실행모드 직전 apply prefab을 해야 값을 잃어버리지 않는다
		if (m_needApplyPrefab && !Application.isPlaying)
			SfxEditorUtil.ApplyPrefab(m_change.gameObject);
		m_needApplyPrefab = false;
	}

	public override void OnInspectorGUI()
	{
		m_change = target as SfxShaderChange;

		if (!m_change)
			return;


		GUILayout.BeginVertical();

		int newIndex = Mathf.Max(0, EditorGUILayout.IntField("Curr Shader Index", m_change.altShaderIndex));
		if (newIndex != m_change.altShaderIndex)
		{
			m_change.altShaderIndex = newIndex;
			SetTargetDirty();
		}

		DrawAlternativeShaders();


		GUILayout.EndVertical();
	}

	void DrawAlternativeShaders()
	{
		GUILayout.Space(10);
		SfxEditorUtil.DrawCaptionSeparator("Alternative Shaders");

		Shader[] shaders = m_change.altShaders;
		int oldLength = shaders == null ? 0 : shaders.Length;
		GUILayout.BeginHorizontal();

		GUILayout.Label("Shader count");

		bool changed = false;

		int newCount = Mathf.Clamp(EditorGUILayout.IntField(oldLength, GUILayout.Width(100)), 0, 100);

		GUILayout.FlexibleSpace();
		GUILayout.EndHorizontal();

		if (newCount != oldLength)
		{
			if (newCount < oldLength)
			{
				if (shaders != null)
					SfxEditorUtil.RemoveRange(ref shaders, newCount, shaders.Length - newCount);
			}
			else
			{
				if (shaders == null)
					shaders = new Shader[newCount];
				else
					for (int i = oldLength; i < newCount; ++i)
						ArrayUtility.Add(ref shaders, null);
			}
			changed = true;
		}

		for (int i = 0; i < newCount; ++i)
		{
			Shader shader = shaders[i];
			GUILayout.BeginHorizontal();
			GUILayout.Label(string.Format("{0}", i), GUILayout.Width(15));
			GUI.color = shader ? Color.green : Color.red;
			Shader obj = EditorGUILayout.ObjectField(shader, typeof(Shader), true, GUILayout.Height(20)) as Shader;
			GUI.color = Color.white;
			if (obj != shader)
			{
				shaders[i] = obj;
				changed = true;
			}
			GUI.color = Color.white;
			GUILayout.EndHorizontal();
		}

		if (changed)
		{
			m_change.altShaders = shaders;
			SetTargetDirty();
		}
	}

	static public int SfxVariantField(SfxNode node, int index, string field, params GUILayoutOption[] options)
	{
		Sfx sfx = NGUITools.FindInParents<Sfx>(node.gameObject);
		if (!sfx)
			return -1;

		SfxParamSlot[] slots = sfx.paramSlots;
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
		FrUtil.SetDirty(m_change.gameObject);
		m_needApplyPrefab = true;
	}

}
