#pragma warning disable 0618 // obsolete feature
using UnityEngine;
using System.Collections;
#if UNITY_EDITOR
using UnityEditor;
#endif

/// <summary>
/// AnimEventHandler - ParticleLoader
/// </summary>
public class SfxParticleLoader : MonoBehaviour
{
	public ParticleSystem m_particleSystem;

	public GuiLayer m_layer = GuiLayer.Undefined;

	public SfxAttachType m_attachType = SfxAttachType.None;

	public int m_paramSlotIdx = -1;

	public float m_timeout = 0;

	public float m_xOffset = 0;
	public float m_yOffset = 0;
	public float m_zOffset = 0;

	// renderQueue 옵셋. 해당 파티클의 renderQueue는 디폴트로 상위 패널의 renderQueue + offset의 값으로 지정된다.
	public int renderQueueOffset = 1;

	GameObject m_targetGameObject = null;
	ParticleSystem m_particleSystemInstance = null;

	public void Execute()
	{
		if (!m_particleSystem)
			return;
#if UNITY_EDITOR
		if (PrefabUtility.GetPrefabType(m_particleSystem) != PrefabType.Prefab)
			return;
#endif

		m_targetGameObject = null;
		if (m_attachType != SfxAttachType.None)
		{
			m_targetGameObject = FindTargetGameObject();
			if (!m_targetGameObject)
				return;
		}

		m_particleSystemInstance = Instantiate(m_particleSystem) as ParticleSystem;
		if (!m_particleSystemInstance)
		{
			FrDebug.Log("AEHParticleLoader - failed to create");
			return;
		}
		SfxParticleNode particleNode = m_particleSystemInstance.GetComponent<SfxParticleNode>();
		if (particleNode == null)
			particleNode = m_particleSystemInstance.gameObject.AddComponent<SfxParticleNode>();

		particleNode._timeout = m_timeout;
		particleNode.SetRenderQueueOffset(renderQueueOffset);

		if (m_attachType != SfxAttachType.None)
			particleNode.AttachTarget(m_targetGameObject, m_attachType);

		if (m_attachType != SfxAttachType.AsChild && m_attachType != SfxAttachType.AsChildNoScale)
		{
			bool forUi = (m_particleSystemInstance.gameObject.layer == Layers.UI);
			Transform sfxRoot = SfxManager.Instance.GetSfxRoot(forUi);
			if (sfxRoot)
				m_particleSystemInstance.transform.parent = sfxRoot;
		}

		//bool forUi = (m_particleSystemInstance.gameObject.layer == Layers.UI);
		//Transform sfxRoot = SfxManager.Instance.GetSfxRoot(forUi);
		//if(sfxRoot)
		//	m_particleSystemInstance.transform.parent = sfxRoot;
		//else
		//	FrDebug.Log("no root");

		//// ParticleSystem의 첫 위치 결정
		//if(m_attachType==SfxAttachType.None)
		//{
		//	m_particleSystemInstance.transform.position = SfxUtil.GetGameObjectCenter(gameObject);
		//	m_particleSystemInstance.transform.localRotation = m_particleSystemInstance.transform.localRotation * gameObject.transform.localRotation;
		//}
		//else // SfxAttachType.GameObject or SfxAttachType.FollowGameObject 인 경우
		//{
		//	GameObject go = m_targetGameObject ? m_targetGameObject : gameObject;
		//	m_particleSystemInstance.transform.position = SfxUtil.GetGameObjectCenter(go);
		//	m_particleSystemInstance.transform.localRotation = m_particleSystemInstance.transform.localRotation * go.transform.localRotation;
		//}

		//float zValue = SfxUtil.Z_SFX_PARTICLE_LAYER1;

		//switch (m_layer)
		//{
		//    case SfxLayerType.Sprite0: 
		//        zValue = SfxUtil.Z_SFX_SPRITE_LAYER0;
		//        break;
		//    case SfxLayerType.Particle0:
		//        zValue = SfxUtil.Z_SFX_PARTICLE_LAYER0;
		//        break;
		//    case SfxLayerType.ScreenFader0:
		//        zValue = SfxUtil.Z_SFX_FADER_LAYER0;
		//        break;
		//    case SfxLayerType.Sprite1:
		//        zValue = SfxUtil.Z_SFX_SPRITE_LAYER1;
		//        break;
		//    case SfxLayerType.Particle1:
		//        zValue = SfxUtil.Z_SFX_PARTICLE_LAYER1;
		//        break;
		//    case SfxLayerType.ScreenFader1:
		//        zValue = SfxUtil.Z_SFX_FADER_LAYER1;
		//        break;
		//    case SfxLayerType.Sprite2:
		//        zValue = SfxUtil.Z_SFX_SPRITE_LAYER2;
		//        break;
		//    case SfxLayerType.Particle2:
		//        zValue = SfxUtil.Z_SFX_PARTICLE_LAYER2;
		//        break;
		//    case SfxLayerType.ScreenFader2:
		//        zValue = SfxUtil.Z_SFX_FADER_LAYER2;
		//        break;
		//}

		//zValue += m_zOffset;

		Vector3 oldPos = m_particleSystemInstance.transform.position;
		m_particleSystemInstance.transform.position = new Vector3(oldPos.x + m_xOffset, oldPos.y + m_yOffset, oldPos.z + m_zOffset);

	}

	void Update()
	{

	}

	GameObject FindTargetGameObject()
	{
		Sfx ownerSfx = SfxUtil.GetOwnerSfx(transform);
		if (m_paramSlotIdx != -1 && ownerSfx)
		{
			return ownerSfx.GetParamSlot(m_paramSlotIdx).GetOuterObj(ownerSfx) as GameObject;
		}
		return null;
	}

}

