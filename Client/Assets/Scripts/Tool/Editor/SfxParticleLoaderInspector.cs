using UnityEditor;
using UnityEngine;
using System.Collections;

[CustomEditor(typeof(SfxParticleLoader))]
public class ParticleLoaderInspector : Editor
{
	SfxParticleLoader m_particleLoader;

	public override void OnInspectorGUI()
	{
		m_particleLoader = target as SfxParticleLoader;

		EditorGUIUtility.labelWidth = 100;
		GUILayoutOption H = GUILayout.Height(20);

		GUILayout.BeginVertical();

		GUI.color = m_particleLoader.m_particleSystem ? Color.green : Color.red;
		ParticleSystem ps = EditorGUILayout.ObjectField("Prefab", m_particleLoader.m_particleSystem,
																		typeof(ParticleSystem), false, H) as ParticleSystem;
		GUI.color = Color.white;

		if (ps != m_particleLoader.m_particleSystem)
		{
			m_particleLoader.m_particleSystem = ps;
			SetTargetDirty();
		}

		Sfx ownerCont = SfxUtil.GetOwnerSfx(m_particleLoader.transform);
		if (!ownerCont)
			return;

		GUILayout.Space(10);
		int newIdx = SfxEditorUtil.DrawParamSlotSelectionBox("Target", ownerCont.paramSlots,
																						m_particleLoader.m_paramSlotIdx, H);
		if (newIdx != m_particleLoader.m_paramSlotIdx)
		{
			m_particleLoader.m_paramSlotIdx = newIdx;
			SetTargetDirty();
		}

		GUILayout.Space(10);
		SfxAttachType newEnum = (SfxAttachType)EditorGUILayout.EnumPopup("AttachType", m_particleLoader.m_attachType);
		if (newEnum != m_particleLoader.m_attachType)
		{
			m_particleLoader.m_attachType = newEnum;
			SetTargetDirty();
		}

		GUILayout.Space(10);
		if (m_particleLoader.m_particleSystem && m_particleLoader.m_particleSystem.main.loop && m_particleLoader.m_timeout == 0)
		{
			GUI.color = Color.red;
			GUILayout.TextArea("loop particle system need a timeout value!");
			GUI.color = Color.white;
		}
		m_particleLoader.m_timeout = EditorGUILayout.FloatField("Timeout", m_particleLoader.m_timeout);

		GUILayout.Space(10);
		m_particleLoader.m_xOffset = EditorGUILayout.FloatField("X Offset", m_particleLoader.m_xOffset);
		m_particleLoader.m_yOffset = EditorGUILayout.FloatField("Y Offset", m_particleLoader.m_yOffset);
		m_particleLoader.m_zOffset = EditorGUILayout.FloatField("Z Offset", m_particleLoader.m_zOffset);
		GUILayout.Space(10);
		m_particleLoader.renderQueueOffset = EditorGUILayout.IntField("RenderQueue Offset", m_particleLoader.renderQueueOffset);
		

		GUILayout.EndVertical();
	}

	void SetTargetDirty()
	{
		FrUtil.SetDirty(m_particleLoader.gameObject);
	}

}
