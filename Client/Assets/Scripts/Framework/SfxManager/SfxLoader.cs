using UnityEngine;
using System.Collections;
#if UNITY_EDITOR
using UnityEditor;
#endif

public enum SfxAttachType
{
	None,  // Attach하지 않음. Sfx 자신의 위치에 생성

	/// <summary>
	/// 타겟 위치에 생성. 타겟의 로테이션은 적용하지 않는다.
	/// 만약 AttachOffset이 있는 경우 FixedPosAndRot 타입과 같이 처리된다.
	/// </summary>
	FixedPos,

	/// <summary>
	/// 타겟 위치에 생성돼되, 타겟의 루트 오브젝트의 로테이션을 적용한다.
	/// AttachOffset이 있는 경우,
	///		posOffset와 rotOffset은 루트 오브젝트 공간에서 계산된다.
	/// </summary>
	FixedPosAndRot,

	/// <summary>
	/// FollowPos와 같다. deprecate되었다.
	/// </summary>
	_FollowPos_Unused,

	/// <summary>
	/// 아예 타겟의 자식으로 붙는다.
	///	 AttachOffset은 부모(타겟)의 공간에서 계산된다.
	/// </summary>
	AsChild,

	/// <summary>
	/// AsChild와 같으나 Scale을 따르지 않는다.
	/// </summary>
	AsChildNoScale,

	/// <summary>
	/// 타겟의 위치를 따라다닌다. 타겟의 로테이션은 적용하지 않는다.
	/// 만약 AttachOffset이 있는 경우, FollowPosAndRot를 적용받는다.
	/// </summary>
	FollowPos,

	/// <summary>
	/// 타겟의 위치를 따라다닌다. 타겟의 루트 오브젝트의 로테이션의 영향을 받는다.
	/// AttachOffset은 루트 오브젝트의 공간에서 계산된다.
	/// </summary>
	FollowPosAndRot,
}


/// <summary>
/// AnimEventHandler - SfxLoader
/// </summary>
public class SfxLoader : MonoBehaviour
{
	public string m_sfxId;

	public float m_timeout = 0;

	public bool m_hangParentSfx = true;

	public Vector3 m_posOffset;
	public Vector3 m_rotOffset;

	public bool m_playOnStart = false;
	public float m_delayTime = 0;

	string m_overridedSfxId;

	//[System.NonSerialized]
	//public SfxContainer m_caller;

	/// <summary>
	///
	/// </summary>
	[System.Serializable]
	public class ParamSlotCoupler
	{
		public int callerSlotIndex; // 호출하는 container의 resourceSlot index. 이 값이 assgin되면 'resource'멤버는 null이 된다
		public Object resource; // callerSlotIndex를 사용하지 않고 직접 resource를 지정할 때 사용. 이 값이 assgin되면 'callerSlotIndex'는 -1이 된다

		public ParamSlotCoupler()
		{
			callerSlotIndex = -1;
			resource = null;
		}
	}

	public ParamSlotCoupler[] m_paramSlotCouplers = null;

	public int[] m_gameObjectSlotCouplers = null;

	//public int m_targetBySlotIdx = -1;

	public string m_targetByActorName = null;

	public SfxAttachType m_attachType = SfxAttachType.None;
	public AttachmentSite m_attachSite = AttachmentSite.Base;

	Transform m_targetTransform = null;

	float m_localTime = 0;
	int m_executionCnt = 0;
	public void OverrideSfxId(string id)
	{
		m_overridedSfxId = id;
	}

	void Awake()
	{
		if (m_playOnStart && m_delayTime==0)
			Execute();
	}

	void Update()
	{
		m_localTime += Time.deltaTime;

		if (m_playOnStart && m_delayTime < m_localTime && m_executionCnt == 0)
			Execute();
	}

	public void Execute()
	{
		m_executionCnt++;

		Sfx ownerSfx = SfxUtil.GetOwnerSfx(transform);
		if (!ownerSfx)
			return;

		//if (m_gameObjectSlotCouplers != null && m_sfxPrefab.GetGameObjectSlotCount() > 0)
		//{
		//    bool hasConnectedGameObjs = false;
		//    for (int i = 0; i < m_gameObjectSlotCouplers.Length; i++)
		//    {
		//        int callerSlotIdx = m_gameObjectSlotCouplers[i];
		//        if (callerSlotIdx != -1 && parentCont.GetGameObjectSlot(callerSlotIdx).gameObj)
		//            hasConnectedGameObjs = true;
		//    }

		//    //
		//    //if (!hasConnectedGameObjs)
		//    //	return;
		//}

		m_targetTransform = null;
		if (m_attachType != SfxAttachType.None)
		{
			m_targetTransform = SfxUtil.FindTargetTransform(ownerSfx, m_targetByActorName);
			if (!m_targetTransform)
				return;
		}

		string sfxId = string.IsNullOrEmpty(m_overridedSfxId) ? m_sfxId : m_overridedSfxId;

		Sfx sfx = SfxManager.Instance.LoadSfxById(sfxId);

		if(m_posOffset != Vector3.zero || m_rotOffset != Vector3.zero)
		{
			AttachOffset offset = new AttachOffset();
			offset.position = m_posOffset;
			offset.rotation = Quaternion.Euler(m_rotOffset);
			sfx.SetAttachOffset(offset);
		}
		
		if (m_targetTransform)
		{
            /*--
			CharacterModel attachModel = null;
			if(m_attachSite!=AttachmentSite.None)
			{
				attachModel = m_targetTransform.GetComponent<CharacterModel>();
				if(attachModel == null) {
					CharacterAgent agent = m_targetTransform.GetComponent<CharacterAgent>();
					attachModel = agent._model;
				}
			}
			if(attachModel==null)
				sfx.Attach(m_targetTransform, m_targetTransform, m_attachType);
			else
				sfx.Attach(attachModel.GetAttachSiteTransform(AttachmentSite.Base), attachModel.GetAttachSiteTransform(m_attachSite), m_attachType);
			--*/

		}
		sfx.isChild = true;

		//bool forUi = (sfx.gameObject.layer == Layers.UI);
		//Transform sfxRoot = SfxManager.Instance.GetSfxRoot(forUi);
		//if (sfxRoot)
		//	instance.transform.parent = sfxRoot;

		ownerSfx.AddChildContainer(sfx, this);

		//TODO: UI를 위한 attach대상의 widget센터 계산 추후 재작업 필요. 일단 주석처리
		/**
		if (m_attachType == SfxAttachType.None)
		{
			instance.transform.position = SfxUtil.GetGameObjectCenter(gameObject);
		}
		else // SfxAttachType.GameObject or SfxAttachType.FollowGameObject 인 경우
		{
			instance.transform.position = SfxUtil.GetGameObjectCenter(m_targetTransform ? m_targetTransform : gameObject);
		}

		instance.transform.localPosition = instance.transform.localPosition + new Vector3(m_xOffset, m_yOffset, m_zOffset);
		**/

		if (m_paramSlotCouplers != null)
		{
			for (int i = 0; i < m_paramSlotCouplers.Length; i++)
			{
				SfxLoader.ParamSlotCoupler c = m_paramSlotCouplers[i];
				/*if (c.resource)
					sfx.SetResourceSlot(i, c.resource);
				else*/ if (c.callerSlotIndex != -1)
				{
					SfxParamSlot h = ownerSfx.GetParamSlot(c.callerSlotIndex);
					sfx.SetParam(i, h);
				}
			}
		}

		//if (m_gameObjectSlotCouplers != null)
		//{
		//	for (int i = 0; i < m_gameObjectSlotCouplers.Length; i++)
		//	{
		//		int callerSlotIdx = m_gameObjectSlotCouplers[i];
		//		if (callerSlotIdx != -1)
		//		{
		//			SfxGameObjectSlot slotInfo = parentCont.GetGameObjectSlot(callerSlotIdx);
		//			GameObject go = slotInfo.gameObj;
		//			GameObject clonedGo = null;

		//			if ((slotInfo.flags & SfxGameObjectSlot.Flags.CloneTarget) == SfxGameObjectSlot.Flags.CloneTarget)
		//			{
		//				int depthOffset = callerSlotIdx + 1;
		//				clonedGo = CloneWidget(go, depthOffset);
		//			}

		//			if (clonedGo)
		//				sfx.SetGameObjectSlot(i, clonedGo, true);
		//			else
		//				sfx.SetGameObjectSlot(i, go);
		//		}
		//	}
		//}

		if(m_timeout != 0)
			sfx.SetDecayTime(m_timeout);
		//Destroy(gameObject);
	}

	////public int FindCoupledCallerGameObjectSlot(int calleeSlotIdx)
	////{
	////	if (m_gameObjectSlotCouplers == null
	////		|| calleeSlotIdx < 0
	////		|| calleeSlotIdx >= m_gameObjectSlotCouplers.Length)
	////		return -1;
	////	return m_gameObjectSlotCouplers[calleeSlotIdx];
	////}

	
	GameObject CloneWidget(GameObject target, int depthOffset)
	{
		//UIPanel panel = target.transform.parent.GetComponent<UIPanel>();
		//if(!panel)
		//	return null;

		GameObject parentGo = target.transform.parent.gameObject;
		GameObject newTarget = NGUITools.AddChild(parentGo, target);
		newTarget.transform.localScale = target.transform.localScale;
		newTarget.transform.position = target.transform.position;
		newTarget.transform.rotation = target.transform.rotation;
		UIWidget newUIWidget = newTarget.GetComponent<UIWidget>();
		UIWidget oldUIWidget = target.GetComponent<UIWidget>();

		newUIWidget.depth = oldUIWidget.depth + depthOffset + 1;

		newTarget.name += SfxUtil.GetOwnerSfx(transform).name + @" SfxLoader";

		return newTarget;
	}

}

