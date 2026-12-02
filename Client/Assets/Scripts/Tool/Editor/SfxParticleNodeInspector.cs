using UnityEditor;
using UnityEngine;
using System.Collections;

[CustomEditor(typeof(SfxParticleNode))]
public class SfxParticleNodeInspector : Editor
{
	SfxParticleNode m_particleNode;

	public override void OnInspectorGUI()
	{
		m_particleNode = target as SfxParticleNode;

		//EditorGUIUtility.LookLikeControls(100);
		EditorGUIUtility.labelWidth = 100;
		EditorGUIUtility.fieldWidth = 100;

		GUILayoutOption H = GUILayout.Height(20);
		
		Sfx ownerCont = SfxUtil.GetOwnerSfx(m_particleNode.transform);

		GUILayout.BeginVertical();

		if (ownerCont != null)
		{
			GUILayout.Space(10);
			int newIdx = SfxEditorUtil.DrawParamSlotSelectionBox("Target", ownerCont.paramSlots,
																							m_particleNode.m_paramSlotIdx, H);
			if (newIdx != m_particleNode.m_paramSlotIdx)
			{
				m_particleNode.m_paramSlotIdx = newIdx;
				SetTargetDirty();
			}

			GUILayout.Space(10);
		}
		SfxAttachType newEnum = (SfxAttachType)EditorGUILayout.EnumPopup("AttachType", m_particleNode.m_attachType);
		if (newEnum != m_particleNode.m_attachType)
		{
			m_particleNode.m_attachType = newEnum;
			SetTargetDirty();
		}
		m_particleNode._timeout = EditorGUILayout.FloatField("Timeout", m_particleNode._timeout);

		GUILayout.Space(10);


		bool newUseCustomRQ = EditorGUILayout.Toggle(new GUIContent("Use Custom RQ", "Custom RenderQueue를 사용합니다"), m_particleNode._useCustomRQ);
		if (newUseCustomRQ != m_particleNode._useCustomRQ)
		{
			m_particleNode._useCustomRQ = newUseCustomRQ;
			SetTargetDirty();
		}

		if (m_particleNode._useCustomRQ)
		{
			NGUIEditorTools.BeginContents();
			int newRenderQueue = m_particleNode._customRQ;

			GuiLayer layerType = GuiUtil.FindGuiLayerByRenderQueueNo(m_particleNode._customRQ, false);

			GuiLayer newLayerType = (GuiLayer)EditorGUILayout.EnumPopup("GuiLayer", layerType);
			if (newLayerType != layerType)
			{
				newRenderQueue = (int)newLayerType + ClientViewDefine.BaseRenderQueue;
			}

			int rangeFrom = (int)newLayerType + ClientViewDefine.BaseRenderQueue;
			int rangeTo = (int)GuiUtil.GetNextGuiLayerValue(newLayerType) + ClientViewDefine.BaseRenderQueue - 1;
			EditorGUILayout.LabelField("RenderQueue Range: " + rangeFrom + " ~ " + rangeTo);

			newRenderQueue = EditorGUILayout.IntField("RenderQueue", newRenderQueue);
			if (newRenderQueue != m_particleNode._customRQ)
			{
				m_particleNode.ForceSetRenderQueue(newRenderQueue);
				SetTargetDirty();
			}
			NGUIEditorTools.EndContents();
		}
		

		GUILayout.EndVertical();
	}

	void SetTargetDirty()
	{
		//FrUtil.SetDirty(m_particleNode.gameObject);
		//FrUtil.SetDirty(m_particleNode);
	}

}
