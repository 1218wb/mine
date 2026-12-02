#define USE_NEW_FOLLOWATTACH
#if UNITY_EDITOR
using UnityEditor;
#endif
using UnityEngine;
using System.Collections;
using System.Collections.Generic;
using Holoville.HOTween;


//[ExecuteInEditMode]
public class Sfx : MonoBehaviour
{
	//////////////////////////////////////////////////////////////////////////////////////////////////////////////////////////////////////
	// Serialized Fields

	const int CURRENT_VERSION = 100;

	[HideInInspector]
	public int m_version = CURRENT_VERSION;

	[System.Flags]
	public enum Flags
	{
		BindToTarget = (1 << 0), // target의 transform에 bind됨(gnui widget은 child를 허용하지 않기 때문에 transform을 따라다니는 수준).
		AffectByTargetScaler = (1 << 1), // target이 scaler에 의해 scaling되면 같이 scaling됨
		RandomAnimation = (1 << 2), // 연출용 애니가 여러개인 경우 랜덤하게 출력
		UseTargetsPanel = (1 << 3), // SFX내의 위젯들을 타겟이 사용하는 panel로 attach시킨다.
		DontStartAnim = (1 << 4), // SfxContainer가 활성화될때 애니메이션이 실행되지 않게 한다.
		UseUnscaledTime = (1 << 5),
	}

	[HideInInspector]
	public Flags m_flags = 0;

	[HideInInspector]
	public string m_sfxId;

	// 삭제 예정. 호환성 위해 남겨둠.
	[SerializeField][HideInInspector]
	SfxResourceSlot[] m_resourceSlots = null;

	[SerializeField]
	[HideInInspector]
	SfxParamSlot[] m_paramSlots = null;

	//[SerializeField][HideInInspector]
	//SfxGameObjectSlot[] m_gameObjectSlots = null;

	[SerializeField][HideInInspector]
	public bool m_keepAlive = false; // true이면 애니메이션이 종료되어도 gameObject를 destroy시키지 않는다

	// 0이 아닌 값으로 지정하면 애니메이션이 없더라도 이 시간 후에 Decay된다.
	[HideInInspector]
	public float m_decayTime = 0;

	// decay time후 이 시간 후 destroy된다.
	[HideInInspector]
	public float m_decayDuration = 0;

	[Tooltip("Panel이 없는 UI위젯들을 위한 GuiLayer")]
	[HideInInspector]
	public GuiLayer m_layerForWidgets = GuiLayer.Undefined;
	
	public bool m_useTeamColor = false;

	[Tooltip("decay시킬 Particle을 연결")]
	[HideInInspector]
	public ParticleSystem[] m_decayParticleSystems;

	[Tooltip("모든 Particle을 연결")]
	[HideInInspector]
	public ParticleSystem[] m_particleSystems;

	[Tooltip("모든 TrailRederer을 연결")]
	[HideInInspector]
	public TrailRenderer[] m_trailRenderers;

	[Tooltip("팀컬러를 사용할 렌더러들을 연결")]
	[HideInInspector]
	public Renderer[] m_renderersUsingTeamColor;

	//////////////////////////////////////////////////////////////////////////////////////////////////////////////////////////////////////
	// Non Serialized Fields

	[System.NonSerialized]
	public ISfxPool pool;

	[System.NonSerialized]
	public Sfx template;

	[System.NonSerialized]
	public float resumeTime = 0; // 비활성화된 SFX는 이 시간에 SFX가 활성화된다.

	[System.NonSerialized]
	public bool isFontMove = false;
	[System.NonSerialized]
	public Vector3 fontMoveWorldPos = Vector3.zero;

	//--[System.NonSerialized]
	//--public CharacterAgent _chainTarget; // chain effect target

	//--[System.NonSerialized]
	//--public CharacterAgent _attachedActor;
	float m_decayTimeBackup = 0;
	float m_localTime = 0;
	public float m_startTime { get; private set; }
	public float _playbackSpeed { get; private set; }

	bool _isCutSceneSfx = false;
	public bool _isShowingSkipBt { get; private set; }
	Color _teamColor;
	
	public delegate void OnSfxDestroy(Sfx sfx);
	public static OnSfxDestroy onSfxDestroy;

	public bool isCutSceneSfx
	{
		get { return _isCutSceneSfx; }
		set { _isCutSceneSfx = value; /*_ShowSkipButton(value);*/ }
	}

	public Color teamColor
	{
		get { return _teamColor; }
		set
		{
			_teamColor = value;
			if (m_useTeamColor)
			{
				SetRenderColor(m_renderersUsingTeamColor, _teamColor);
			}
		}
	}

	Animation m_anim = null;

	float m_animSpeed = 1.0f;

	Transform m_attachTransform = null; // SFX을 attach시킬 오브젝트
	Transform m_attachTransformRoot = null; // Bind타입의 AttachType이 아닌 경우 로테이션에 적용할 

	SfxAttachType m_attachType = SfxAttachType.None;

	static SfxParamSlot m_nullParamSlot = new SfxParamSlot();
	//static SfxGameObjectSlot m_nullGameObjectSlot = new SfxGameObjectSlot();

	List<Sfx> m_childContainers = null;
	Sfx m_parentContainer = null;
	//--SfxLoader m_loaderRef = null; // parent SfxContainer의 SfxLoader에 의해 호출이 되었으면 그 로더를 가리킴

	List<SfxParticleNode> m_particleNodes = null;
	//TODO(jhpark) : Fx Maker에서 자동으로 제거해주는 부분을 Sfx에서 이용하기 위해서 추가
	//NcAutoDestruct m_ncAitoDestruect = null;
	public SceneId _relatedScene { get; set; }

	[System.Flags]
	enum TransformFlag
	{
		Pos = 1 << 0,
		Rot = 1 << 1,
		Scale = 1 << 2,
	}
	TransformFlag m_attachOffsetFlags = 0;
	AttachOffset m_attachOffset;

	[System.NonSerialized]
	public bool runtimeCreated = false;

	[System.NonSerialized]
	public bool isChild = false;

	[System.NonSerialized]
	public string m_name;

	[System.NonSerialized]
	public bool _isDestorySceneLoading = true;

	public enum State
	{
		None,
		Initialized,
		Decayed,
		Destroyed,
		Unloaded,
	}
	State m_state = State.None;

	public State state { get { return m_state; } }

	public delegate void OnSfxDecay(bool byTimeout);

	[System.NonSerialized]
	public OnSfxDecay onSfxDecay;

	float[] _backupParticleEmitRates = null;

	bool _supressDestroying = false;

	// Decay상태이더라도 Destroy되는 걸 막는다.
	public bool supressDestroying
	{
		get
		{
			return _supressDestroying;
		}
		set
		{
			_supressDestroying = value;
			_childInactivated = true;
		}
	}

	bool _childInactivated = false;


	//void OnValidate()
	//{
	//	TryUpgradeVersion();
	//}
	public bool TryUpgradeVersion()
	{
		if (m_version == CURRENT_VERSION)
			return false;

		if (m_resourceSlots != null && m_resourceSlots.Length > 0)
		{
			m_paramSlots = new SfxParamSlot[m_resourceSlots.Length];
			for (int i = 0; i < m_resourceSlots.Length; i++)
			{
				m_paramSlots[i] = new SfxParamSlot();
				m_paramSlots[i].innerObj = m_resourceSlots[i].targetObj;
				m_paramSlots[i].SetOuterObj(m_resourceSlots[i].obj);
				m_paramSlots[i].name = m_resourceSlots[i].name;
			}
			SfxNode[] nodes = GetComponentsInChildren<SfxNode>(true);
			for (int i = 0; i < nodes.Length; i++)
				nodes[i].UpgradeVersion();

			m_resourceSlots = null;
		}

		FrDebug.Warning("SFX[" + name + "] 버전을 업그레이드했습니다(" + m_version + " -> " + CURRENT_VERSION + ").");
		m_version = CURRENT_VERSION;
		
		return true;
	}

	void OnCameraPathEvent(string cmdLine)
	{
		FrDebug.Log("OnCameraPathEvent:" + cmdLine);
		SfxCmdLineHandler.Execute(this, cmdLine);
	}

	void AnimEvent_EndMarker()
	{
		SfxManager.UnloadSfx(this);
	}

	void AnimEvent_CallSfxLoader(string loaderName)
	{
		Transform t = SfxUtil.FindTargetTransform(this, loaderName);
		if (!t)
		{
			FrDebug.Log(LogTags.SfxUtil, "Sfx(" + m_name + ") - AnimEvent_CallSfxLoader(" + loaderName + ") was failed.");
			return;
		}
		SfxLoader sfxLoader = t.gameObject.GetComponent<SfxLoader>();

		if (sfxLoader != null)
			sfxLoader.Execute();
	}
	void AnimEvent_LoadSfx(Sfx sfx)
	{
		Sfx c = SfxManager.Instance.LoadSfx(sfx);
		if (c)
		{
			c.isChild = true;

			bool forUi = (c.gameObject.layer == Layers.UI);
			Transform sfxRoot = SfxManager.Instance.GetSfxRoot(forUi);
			if (sfxRoot)
				c.transform.parent = sfxRoot;

			AddChildContainer(c, null);
		}
	}

	void AnimEvent_CallGameObject(string loaderName)
	{
		Transform t = SfxUtil.FindTargetTransform(this, loaderName);
		if (!t)
		{
			//RbDebug.Log("SfxContainer(" + m_name + ") - AnimEvent_CallGameObject(" + loaderName + ") was failed.", LogCat.SfxUtil);
			return;
		}
		SfxLoader sfxLoader = t.gameObject.GetComponent<SfxLoader>();
		if (sfxLoader)
		{
			sfxLoader.Execute();
			return;
		}
		SfxParticleLoader particleLoader = t.gameObject.GetComponent<SfxParticleLoader>();
		if (particleLoader)
		{
			particleLoader.Execute();
			return;
		}
	}


	void AnimEvent_PlaySound(AudioClip clip)
	{
		SoundManager.Instance.PlaySoundClip(clip);
	}

	void AnimEvent_PlayBGM(string soundId)
	{
		SoundManager.Instance.PlayBgm(soundId);
	}

	void AnimEvent_PlayVoice(AudioClip clip)
	{
		SoundManager.Instance.PlaySoundClip(clip);
	}

	void AnimEvent_PlayParticleByGameObjectName(string objectName)
	{
		Transform t = transform.Find(objectName);
		if (!t)
			return;
		ParticleSystem ps = t.GetComponent<ParticleSystem>();
		if (!ps)
			return;
		ps.Play();
	}
	
	void AnimEvent_PlayParticle(Object particle)
	{
		if (!particle)
			return;
		GameObject go = GameObject.Instantiate(particle) as GameObject;
		if (!go || !go.GetComponent<ParticleSystem>())
		{
			FrDebug.Log("no particle to play");
		}

		Transform t = go.transform;
		t.parent = gameObject.transform;
		//t.localPosition = new Vector3(0, 0, SfxUtil.Z_SFX_PARTICLE_LAYER1);
		t.localPosition = Vector3.zero;

		go.AddComponent<SfxParticleNode>();
	}

	//public void AnimEvent_SendSfxEvent_Hit(int slotIndex)
	//{
	//	SendSfxEventFromChild(SfxEventType.Hit, slotIndex);
	//	if (m_parentContainer)
	//	{
	//		if (!m_loaderRef)
	//			return;
	//		int callerSlotIndex = m_loaderRef.FindCoupledCallerGameObjectSlot(slotIndex);
	//		if (callerSlotIndex == -1)
	//			return;
	//		m_parentContainer.SendSfxEventFromChild(SfxEventType.Hit, callerSlotIndex);
	//		return;
	//	}
	//}

	public void AnimEvent_Impact(int iter)
	{
		SendEventToOwner(SfxEventType.Impact, iter);
		////if (m_parentContainer)
		////{
		////	if (!m_loaderRef)
		////		return;
		////	int callerSlotIndex = m_loaderRef.FindCoupledCallerGameObjectSlot(iter);
		////	if (callerSlotIndex == -1)
		////		return;
		////	m_parentContainer.SendSfxEventFromChild(SfxEventType.Impact, callerSlotIndex);
		////	return;
		////}
	}
	public void AnimEvent_Decay()
	{
		Decay();
	}
	//public void AnimEvent_SendSfxEvent_Decay()
	//{
	//	Decay();
	//}

	public void AnimEvent_CommandLine(string cmdLine)
	{
		SfxCmdLineHandler.Execute(this, cmdLine);
	}

	// 지정한 이름의 Animation Clip으로 재생한다.
	public void AnimEvent_PlayAnim(string clipName)
	{
		foreach (AnimationState animState in m_anim)
		{
			if (animState.clip.name == clipName)
			{
				m_anim.Play(clipName);
				animState.time = 0;
				m_anim.Sample();
				break;
			}
		}
	}
	public void AnimEvent_CallTrigger(string name)
	{
		//IScenarioSystem ss = IScenarioSystem_.Instance;
		//if (ss != null)
		//	ss.CallTrigger(name);
	}
	
	//void AnimEvent_SendSfxEvent_ReplaceKaizin()
	//{
	//	SendSfxEventFromChild(SfxEventType.ReplaceKaizin, -1);
	//}

	//void AnimEvent_PlayParticle_OnSfxNode(Object particlePrefab, GameObject target)
	//{
	//    if (!target)
	//        return;
	//    GameObject go = GameObject.Instantiate(particlePrefab) as GameObject;
	//    if (!go)
	//    {
	//        FrDebug.Log("no particle play");
	//    }
	//    Transform t = go.transform;
	//    t.parent = target.transform;
	//    //Transform xform = go.transform;
	//    //xform.localPosition = Vector3.zero;
	//    //xform.localRotation = Quaternion.identity;
	//    //xform.localScale = Vector3.one;
	//}


	public void SetDecayTime(float t)
	{
		m_decayTime = t;
	}

	public SfxParamSlot[] paramSlots
	{
		get { return m_paramSlots; }
		set { m_paramSlots = value; }
	}

	//public SfxGameObjectSlot[] gameObjectSlots
	//{
	//	get { return m_gameObjectSlots; }
	//	set { m_gameObjectSlots = value; }
	//}

	public SfxParamSlot GetParamSlot(int index)
	{
		if (m_paramSlots != null && m_paramSlots.Length <= index)
			return m_nullParamSlot;

		return m_paramSlots[index];
	}

	public SfxParamSlot FindParamSlotByName(string name)
	{
		for (int i = 0; i < m_paramSlots.Length; i++)
			if (m_paramSlots[i].name == name)
				return m_paramSlots[i];
		return null;
	}
	public int FindParamSlotIdxByName(string name)
	{
		for (int i = 0; i < m_paramSlots.Length; i++)
			if (m_paramSlots[i].name == name)
				return i;
		return -1;
	}

	////public int GetGameObjectSlotCount()
	////{
	////	return m_gameObjectSlots == null ? 0 : m_gameObjectSlots.Length;
	////}
	////public SfxGameObjectSlot GetGameObjectSlot(int index)
	////{
	////	if (m_gameObjectSlots.Length <= index)
	////		return m_nullGameObjectSlot;

	////	return m_gameObjectSlots[index];
	////}
	////public SfxGameObjectSlot GetGameObjectSlot(string name)
	////{
	////	for (int i = 0; i < m_gameObjectSlots.Length; i++)
	////		if (m_gameObjectSlots[i].name == name)
	////			return m_gameObjectSlots[i];
	////	return null;
	////}

	//public void SetAsEditingObject()
	//{
	//	//m_bIsEditing = true;
	//}
	//--static ParticleSystem.Particle[] _tempParticles = new ParticleSystem.Particle[1000];

	public void Decay()
	{
		if (m_state == State.Unloaded)
			return;

		if (!isActiveAndEnabled)
		{
			// 이 시점에 deactive상태면 Update()에 의한 TryDestroy()가 영원히 호출되지 않을 것이므로 
			// 바로 Destroy시도한다.
			Unload();
			return;
		}
		if(resumeTime > 0)
		{
			Unload();
			return;
		}
		_Decay(false);
	}

	void _Decay(bool byTimeout)
	{
		if (m_state < State.Decayed)
		{
			SendEventToOwner(SfxEventType.Decay, -1);
			m_state = State.Decayed;
			if (onSfxDecay != null)
				onSfxDecay(byTimeout);

			_playbackSpeed = 1;

			m_decayTime = (m_localTime == 0) ? 0.0001f : m_localTime;

			if (m_particleNodes != null)
			{
				for (int i = 0; i < m_particleNodes.Count; i++)
					m_particleNodes[i].Decay();
			}
			if (m_decayParticleSystems != null)
			{
				for (int i = 0; i < m_decayParticleSystems.Length; i++)
				{
					ParticleSystem ps = m_decayParticleSystems[i];
					if (ps != null)
					{
						ObsoleteUtil.ParticleSystemSetEmitRate(ps, 0);
						/*
						if(ps.startLifetime > m_decayDuration)
						{
							if(_tempParticles.Length < ps.maxParticles)
								_tempParticles = new ParticleSystem.Particle[ps.maxParticles];
							int numParticles = ps.GetParticles(_tempParticles);
							for (int p = 0; p < numParticles; p++)
								_tempParticles[p].lifetime = Mathf.Min(_tempParticles[p].lifetime, m_decayDuration);
						}*/
					}
				}
			}
		}
	}
	public void SetPosition(float x, float y)
	{
		transform.position = new Vector3(x, y, transform.position.z);
	}

	public void SetAnimSpeed(float speed, int unused = 0)
	{
		m_animSpeed = speed;
	}

	public void SetAttachOffset(AttachOffset offset)
	{
		m_attachOffsetFlags = 0;
		if(offset.position != Vector3.zero)
			m_attachOffsetFlags |= TransformFlag.Pos;
		if(offset.rotation != Quaternion.identity)
			m_attachOffsetFlags |= TransformFlag.Rot;
		if(offset.scale != Vector3.one)
			m_attachOffsetFlags |= TransformFlag.Scale;
		m_attachOffset = offset;
	}

	/// <summary>
	/// Attach(attachNow = false)로 호출되는 경우, 이후 UpdateAttachment()를 호출할 때까지 Attach동작은 지연된다.
	/// </summary>
	public void UpdateAttachment()
	{
		if(m_attachType != SfxAttachType.None)
			Attach(m_attachTransformRoot, m_attachTransform, m_attachType);
	}

	/// <summary>
	/// Sfx를 특정 Transform에 attach시킨다.
	/// </summary>
	/// <param name="baseTargetT">Sfx의 로테이션이 이 transform에 의해 결정된다. 또한 Bind타입의 AttachType을 제외하고 AttachOffset값도 이 transform의 공간에서 계산된다.</param>
	/// <param name="targetT">Attach시킬 대상</param>
	/// <param name="attachType"></param>
	/// <param name="attachNow">false인 경우 attach동작을 지금하지 않고 지연시킨다. 이후 UpdateAttachment()를 호출하여 attach할 수 있다.</param>
	public void Attach(Transform baseTargetT, Transform targetT, SfxAttachType attachType = SfxAttachType.FixedPos, bool attachNow = true)
	{
		m_attachTransformRoot = baseTargetT;
		if (m_attachTransformRoot == null)
			FrDebug.Assert(false, "attach transform root is null.");

		m_attachTransform = targetT;
		if (m_attachTransform == null)
			return;

		m_attachType = attachType;


		// 'UseTargetsPanel' 옵션.
		/*		if ((m_flags & Flags.UseTargetsPanel) != 0 && target != null)
				{
					UIPanel newPanel = SfxUtil.FindOwnerPanel(target);
					if (newPanel != null)
					{
						transform.parent = newPanel.transform;
						//Vector3 offset = target.transform.position - newPanel.transform.position;
						transform.localPosition = target.transform.localPosition;
					}
					return;
				}
		*/
		if (m_attachTransform != null || m_attachType != SfxAttachType.None)
			_FollowAttachTarget(true);

	}

	//TODO(jhpakr2) : Fx Maker 용으로만 사용가능
	//public void SetMoveTarget(GameObject start, GameObject target)
	//{
	//	if(m_ncAitoDestruect != null)
	//	{
	//		transform.position = start.transform.position;

	//		HOTween.To(transform, m_ncAitoDestruect.m_fLifeTime, "position",
	//			new Vector3(target.gameObject.transform.position.x, target.gameObject.transform.position.y, transform.position.z)).easeType = EaseType.Linear;
	//	}
	//}

	//public static void InternalSetResourceSlot(SfxParamSlot slot)
	//{
	//	if (slot.innerObj != null)
	//	{
	//		_ReplaceResource(slot.innerObj, outerObj);
	//	}
	//	else
	//	{
	//		slot.outerObj = outerObj;
	//		if (obj == null)
	//			slot.outerObj = SfxNullObject.instance;
	//		else if (obj is string)
	//			slot.text = (string)obj;
	//		else if (obj is Vector3)
	//			slot.pos = (Vector3)obj;
	//		else
	//			slot.obj = obj;
	//	}
	//}

	/////// <summary>
	/////// Sfx내부의 obj을 externalObj으로 교체한다.
	/////// </summary>
	////public static void _ReplaceResource(GameObject innerObj, System.Object outerObj)
	////{
	////	if (outerObj.GetType() == typeof(SfxParamSlotCallback))
	////	{
	////		((SfxParamSlotCallback)outerObj)(innerObj);
	////	}
	////}

	public void SetParam(int slotIdx, SfxParamSlot srcSlot)
	{
		if (slotIdx >= 0 && m_paramSlots != null && slotIdx < m_paramSlots.Length)
		{
			SfxParamSlot slot = m_paramSlots[slotIdx];
			slot.SetOuterObj(srcSlot.GetOuterObj(true));
			slot.callback = srcSlot.callback;

			_OnParamSlotAssigned(slotIdx, slot);
		}
	}

	public void SetParam(int slotIdx, System.Object outerObj)
	{
		if (slotIdx >= 0 && m_paramSlots != null && slotIdx < m_paramSlots.Length)
		{
			SfxParamSlot slot = m_paramSlots[slotIdx];
			slot.SetOuterObj(outerObj);

			_OnParamSlotAssigned(slotIdx, slot);
		}
	}

	public void SetParam(int slotIdx, SfxParamSlotCallback cb)
	{
		if (slotIdx >= 0 && m_paramSlots != null && slotIdx < m_paramSlots.Length)
		{
			SfxParamSlot slot = m_paramSlots[slotIdx];
			slot.callback = cb;
			if (slot.innerObj != null)
				cb(slot.innerObj);

			_OnParamSlotAssigned(slotIdx, slot);
		}
	}

	public void SetParam(string slotName, SfxParamSlotCallback cb)
	{
		int slotIdx = FindParamSlotIdxByName(slotName);
		if (slotIdx != -1)
		{
			SfxParamSlot slot = m_paramSlots[slotIdx];
			slot.callback = cb;
			if (slot.innerObj != null)
				cb(slot.innerObj);

			_OnParamSlotAssigned(slotIdx, slot);
		}
		////SetResourceSlot(slotName, (System.Object)cb);
	}

	public void SetParam(string slotName, System.Object outerObj)
	{
		int slotIdx = FindParamSlotIdxByName(slotName);
		if (slotIdx != -1)
		{
			SfxParamSlot slot = m_paramSlots[slotIdx];
			slot.SetOuterObj(outerObj);
			_OnParamSlotAssigned(slotIdx, slot);
		}
	}

	/////// <summary>
	/////// ResourceSlot에 리소스를 지정한다. 
	///////
	/////// obj로 입력 가능한 타입:
	///////   Texture, SfxLabelProperty, SfxSpriteObject, string, Vector3
	///////   'obj'이 null이면 해당 슬롯에 이미 들어있는 리소스의 '명시적인 제거'를 의미한다.
	/////// </summary>
	////public void SetResourceSlot(int slotIdx, System.Object obj)
	////{
	////	if (slotIdx >= 0 && m_paramSlots != null && slotIdx < m_paramSlots.Length)
	////	{
	////		m_paramSlots[slotIdx].outerObj = obj;
	////		InternalSetResourceSlot(m_paramSlots[slotIdx]);
	////	}
	////}

	/////// <summary>
	/////// ResourceSlot에 리소스를 지정한다. 
	///////
	/////// obj로 입력 가능한 타입:
	///////   Texture, SfxLabelProperty, SfxSpriteObject, string, Vector3
	///////   'obj'이 null이면 해당 슬롯에 이미 들어있는 리소스의 '명시적인 제거'를 의미한다.
	/////// </summary>
	////public void SetResourceSlot(string slotName, System.Object obj)
	////{
	////	if (m_paramSlots == null)
	////		return;
	////	SfxParamSlot slot = System.Array.Find(m_paramSlots, h => h.name.Equals(slotName));
	////	if (slot != null)
	////		InternalSetResourceSlot(slot, obj);
	////}

	

	////public void SetGameObjectSlot(int slotIdx, GameObject go, bool isClone)
	////{
	////	if (m_gameObjectSlots == null)
	////		return;
	////	if (slotIdx >= 0 && slotIdx < m_gameObjectSlots.Length)
	////	{
	////		m_gameObjectSlots[slotIdx].gameObj = go;
	////		m_gameObjectSlots[slotIdx].isGameObjClone = isClone;
	////		_OnSetGameObjectSlot(slotIdx, go);
	////	}
	////}
	////public void SetGameObjectSlot(int slotIdx, GameObject go)
	////{
	////	if (m_gameObjectSlots == null)
	////		return;
	////	if (slotIdx >= 0 && slotIdx < m_gameObjectSlots.Length)
	////	{
	////		m_gameObjectSlots[slotIdx].gameObj = go;
	////		m_gameObjectSlots[slotIdx].isGameObjClone = false;
	////		_OnSetGameObjectSlot(slotIdx, go);
	////	}
	////}

	////public void SetGameObjectSlot(string slotName, GameObject go)
	////{
	////	if (m_gameObjectSlots == null)
	////		return;
	////	for (int i = 0; i < m_gameObjectSlots.Length; i++)
	////	{
	////		SfxGameObjectSlot slot = m_gameObjectSlots[i];
	////		if (slot.name.Equals(slotName))
	////		{
	////			slot.gameObj = go;
	////			_OnSetGameObjectSlot(i, go);
	////			break;
	////		}
	////	}
	////}

	////void _OnSetGameObjectSlot(int iSlot, GameObject go)
	////{
	////	if (iSlot == -1 || go == null)
	////		return;

	////	SfxProxyController[] proxies = gameObject.GetComponentsInChildren<SfxProxyController>(true);

	////	for (int i = 0; i < proxies.Length; i++)
	////	{
	////		SfxProxyController proxy = proxies[i];
	////		if (proxy.m_variantGameObjectIndex != -1 && proxy.m_variantGameObjectIndex == iSlot)
	////			proxy.TryConnect();
	////	}
	////}

	float getAnimCurrTime()
	{
		foreach (AnimationState state in GetComponent<Animation>())
			return state.time;
		return 0;
	}
	void Awake()
	{
		m_startTime = Time.time;
		m_decayTimeBackup = m_decayTime;

		_playbackSpeed = 1;
		m_anim = gameObject.GetComponent<Animation>();

		if (_backupParticleEmitRates == null && !m_decayParticleSystems.IsNullOrEmpty ())
		{
			_backupParticleEmitRates = new float[m_decayParticleSystems.Length];
			for (int i = 0; i < m_decayParticleSystems.Length; i++)
				_backupParticleEmitRates [i] = ObsoleteUtil.ParticleSystemGetEmitRate (m_decayParticleSystems[i]);
		}
		//m_ncAitoDestruect = gameObject.GetComponent<NcAutoDestruct>();

		//FrDebug.Log("AnimCurrTime(" + m_name + ": " + getAnimCurrTime());

		if (m_anim && GetComponent<Animation>().playAutomatically)
		{
			GetComponent<Animation>().playAutomatically = false;
			GetComponent<Animation>().Stop();

		}

		//if (Application.isPlaying)
		//	SfxManager.RegisterSfx(this);
	}

	void OnEnable()
	{
		//FrDebug.Log("SFX OnEnable");
		//#if UNITY_EDITOR
		//        SfxManager sm = SfxManager.instance;
		//        sm.RegisterEditingSfx(this);
		//#endif
		if (_playbackSpeed != 1)
		{
			_SetAllParticlesPlaybackSpeed(_playbackSpeed);
		}
	}

	void OnDisable()
	{
		//FrDebug.Log("SFX OnDisable");
		//#if UNITY_EDITOR
		//        SfxManager sm = SfxManager.instance;
		//        sm.UnregisterEditingSfx(this);
		//#endif
	}

	void Start()
	{
		if (m_state == State.None && Application.isPlaying)
			Initialize();

		if ((m_flags & Flags.UseUnscaledTime) != 0)
		{
			
		}
		//FrDebug.Log("SfxContainer Start() : playmode: " + Application.isPlaying);
	}

	public void Initialize(bool byPool = false)
	{
		m_localTime = 0;
		m_attachOffsetFlags = 0;
		supressDestroying = false;

		if (byPool)
		{
			m_startTime = Time.time;
			m_decayTime = m_decayTimeBackup;
			resumeTime = 0;

			if (_childInactivated)
			{
				foreach (Transform child in transform)
					child.gameObject.SetActive(true);
				_childInactivated = false;
			}

			for (int i = 0; i < m_particleSystems.Length; i++)
			{
				ParticleSystem ps = m_particleSystems[i];
				if (ps != null)
					ps.time = 0;
			}
			if (_backupParticleEmitRates != null) {
				for (int i = 0; i < m_decayParticleSystems.Length; i++) {
					ParticleSystem ps = m_decayParticleSystems [i];
					if (ps != null)
						ObsoleteUtil.ParticleSystemSetEmitRate (ps, _backupParticleEmitRates [i]);
				}
				for (int i = 0; i < m_particleSystems.Length; i++) {
					ParticleSystem ps = m_particleSystems[i];
					if (ps != null)
					{
						ps.Stop();
						//TrailRenderer trail = ps.GetComponent<TrailRenderer>();
						//if (trail != null)
						//{
						//	trail.enabled = false;
						//}
						ps.Play();

					}
				}
			}
		}

		if (pool != null && m_anim != null)
		{
			AnimationState state = AnimUtil.GetFirstAnimState(m_anim);
			state.time = 0;
		}

		if (m_anim != null && (m_flags & Flags.DontStartAnim) == 0)
			StartAnimation();

		
		m_state = State.Initialized;

		if (Application.isPlaying)
			SfxManager.RegisterSfx(this);
	}

	public void Unload()
	{
        //--if (_attachedActor != null)
        //--	_attachedActor._attachedSfxes.Remove(this);

        if (pool != null)
		{
			if (m_state == State.Unloaded) // Pool에 들어있는 Sfx임.
				return;
			
			_Finalize();

			if (_isShowingSkipBt)
				ShowSkipButton(false);

			m_state = State.Unloaded;

			if (this.isCutSceneSfx)
				pool.DestroyObj(this);
			else
			{
				pool.ReleaseObj(this);
			}
		}
		else
		{
			if (_isShowingSkipBt)
				ShowSkipButton(false);

			if (m_state == State.Unloaded) // Pool에 들어있는 Sfx임.
				return;
			
			Destroy(gameObject);
		}
	}

	void StartAnimation()
	{
		bool animPlayed = false;

		if ((m_flags & Flags.RandomAnimation) != 0)
		{
			int numAnims = m_anim.GetClipCount();
			if (numAnims > 1)
			{
				int sel = Random.Range(0, numAnims);
				int cnt = 0;
				foreach (AnimationState s in m_anim)
				{
					if (cnt++ == sel)
					{
						//FrDebug.Log(s.clip.name);
						m_anim.Play(s.clip.name);
						m_anim.Sample();
						animPlayed = true;
						break;
					}
				}
			}
		}

		if (!animPlayed && m_anim != null)
		{
			m_anim.Play();
			m_anim.Sample();
		}

		// FIXME: m_animSpeed == 1로 복귀했을 때 호출되지 않는다. 수정필요 /ukyang
		if (m_animSpeed != 1f)
		{
			foreach (AnimationState state in GetComponent<Animation>())
				state.speed = m_animSpeed;
		}
	}

	void OnDestroy()
	{
		if (pool != null)
		{
            //--if(pool.GetType() == typeof(SkillVisualSfxPool) && !MainFrame.isApplicationQuiting) 
            //--	Debug.LogWarning("Error: Pool based sfx is destoying: " + name);
        }

        _Finalize();
	}

	void _Finalize()
	{
		if (m_state == State.Unloaded)
			return;

		if (onSfxDestroy != null)
			onSfxDestroy(this);

		m_attachTransform = null;
		m_attachTransformRoot = null;
		m_attachType = SfxAttachType.None;
		m_animSpeed = 1f;
		if (m_childContainers != null)
		{
			for (int i = 0; i < m_childContainers.Count; i++)
			{
				Sfx c = m_childContainers[i];
				if (c)
					GameObject.Destroy(c.gameObject);
			}
			m_childContainers = null;
		}

		//{{ 일단 안쓰므로 주석처리함. 이후 쓸려면 child 검색보다 멤버로 추가하는 구현을 할 것.
		//SfxProxyController[] proxies = gameObject.GetComponentsInChildren<SfxProxyController>(true);
		//for (int i = 0; i < proxies.Length; i++)
		//{
		//	SfxProxyController proxy = proxies[i];
		//	proxy.gameObject.SetActive(false);
		//	//proxy.TryDisconnect();
		//}
		//}}

		// 'Decay' Anim Event가 호출되지 않았다면 'Destroy'직전 Decay상태로 강제로 변함
		//
		if (m_state < State.Decayed)
		{
			m_state = State.Decayed;
			if (onSfxDecay != null)
				onSfxDecay(false);

			if (eventCallback != null)
				eventCallback(this, SfxEventType.Decay, string.Empty);
		}

		m_state = State.Destroyed;
		if (eventCallback != null)
			eventCallback(this, SfxEventType.Destroy, string.Empty);

		if (_isShowingSkipBt)
			ShowSkipButton(false);
			
		////// 복제된 GameObject가 달려 있으면 삭제한다.
		//////
		////if (m_gameObjectSlots != null)
		////{
		////	for (int i = 0; i < m_gameObjectSlots.Length; i++)
		////	{
		////		SfxGameObjectSlot slot = m_gameObjectSlots[i];
		////		if (slot != null && slot.gameObj && (slot.isGameObjClone))
		////		{
		////			if (Application.isPlaying)
		////				DestroyObject(slot.gameObj);
		////			else
		////				DestroyImmediate(slot.gameObj);
		////		}
		////	}
		////}

		try
		{
			SfxManager.UnregisterSfx(this);
		}
		catch (System.Exception)
		{
			// SfxManager의 owner(UIRoot GameObject)가 먼저 Destroy된 경우이다
		}
	}

	void Update()
	{
		if ((m_flags & Flags.UseUnscaledTime) != 0)
		{
			m_localTime += Time.unscaledDeltaTime * _playbackSpeed;

			if (Time.timeScale == 0)
			{
				float unscaledDeltaTime = Time.unscaledDeltaTime * _playbackSpeed;

				if (m_anim != null)
				{
					foreach (AnimationState state in m_anim)
						state.time += unscaledDeltaTime;
				}

				for (int i = 0; i < m_particleSystems.Length; i++)
				{
					ParticleSystem ps = m_particleSystems[i];
					if(ps != null)
						ps.Simulate(unscaledDeltaTime, true, false);
				}

			}
			else
			{
				if (m_anim != null)
				{
					foreach (AnimationState state in m_anim)
						state.speed = (m_animSpeed * _playbackSpeed) / Time.timeScale;
				}

				for (int i = 0; i < m_particleSystems.Length; i++)
				{
					ParticleSystem ps = m_particleSystems[i];
					if (ps != null)
					{ var main = ps.main; main.simulationSpeed = _playbackSpeed / Time.timeScale; }
					//particleSystems[i].Simulate(Time.deltaTime, true, false);
				}
			}

			
		}
		else
		{
			m_localTime += Time.deltaTime * _playbackSpeed;
		}

		//if (!m_anim)
		//	return;

		bool followTarget = (m_attachType == SfxAttachType._FollowPos_Unused || m_attachType == SfxAttachType.FollowPos || m_attachType == SfxAttachType.FollowPosAndRot);
		if (followTarget && Application.isPlaying && m_attachTransform)
			_FollowAttachTarget(false);

		//if (m_keepAlive)
		//	return;

		if (m_decayTime != 0 && m_decayTime <= m_localTime)
		{
			if (m_state < State.Decayed)
				_Decay(true);
		}
		
		//if (m_state == State.Decayed && m_decayDuration > 0)
		//{
		//	float stateTime = Mathf.Clamp((m_localTime - m_decayTime) / m_decayDuration, 0f, 1f);
			
		//	if (m_decayParticleSystems != null)
		//	{
				
		//			//Renderer renderer = ps.GetComponent<Renderer>();
		//			//if(renderer == null)
		//			//	continue;
		//			//Color c = renderer.material.color;
		//			//c.a = 1f - stateTime;
		//			//renderer.material.color = c;
		//		}
		//	}
		//}

		// decayTime이 지정되어 있으면 이 시간후 종료된다.
		bool isTimeout = (m_decayTime != 0 && m_localTime >= m_decayTime + m_decayDuration);
		if (isTimeout)
		{
			if (Application.isPlaying)
			{
				if (supressDestroying)
				{
					foreach (Transform child in transform)
						child.gameObject.SetActive(false);
				}
				else
				{
					TryDestroy();
				}
			}
			return;
		}

		if (Application.isPlaying && m_anim != null)
		{
			bool animPlaying = false;
			if (m_anim.clip && m_anim.IsPlaying(m_anim.clip.name))
				animPlaying = true;

			if (!m_keepAlive && !animPlaying)
				TryDestroy();
		}
	}

	public void TryDestroy()
	{
		// play중이지 않아도 child container들이 모두 destroy가 되길 기다린다
		if (ChildContainersAllDestroyed())
		{
			Unload();
		}
	}

	bool ChildContainersAllDestroyed()
	{
		if (m_childContainers == null)
			return true;

		for (int i = 0; i < m_childContainers.Count; i++)
		{
			Sfx c = m_childContainers[i];
			if (c)
				return false;
		}
		return true;
	}

#if !USE_NEW_FOLLOWATTACH
	void _FollowAttachTarget(bool isFirst)
	{
		Transform tAttach = m_attachTransform;

		switch (m_attachType)
		{
			case SfxAttachType._FollowPos_Unused:
			case SfxAttachType.FollowPos:
			case SfxAttachType.FixedPos:
				{
					//bool follow = (m_attachType==SfxAttachType.FollowTargetPos_Unused||m_attachType==SfxAttachType.FollowPosOnly)
					//FIXME: widgetCenter계산은 sfx의 flag에 넣어 조건절을 효율적으로 개선하자. /ukyang
					UIWidget w = tAttach.GetComponent<UIWidget>();
					if (w)
						transform.position = SfxUtil.GetWidgetCenter(w);
					else
						//transform.position = m_useAttachOffset ? (m_attachOffset.position + tAttach.position) : tAttach.position;
						transform.position = tAttach.position;

					if (m_attachOffsetFlags != 0)
						transform.localPosition += tAttach.rotation * m_attachOffset.position;

					//if (follow||isFirst)
					transform.localRotation = (m_attachOffsetFlags != 0) ? m_attachOffset.rotation : Quaternion.identity;

					if (m_attachOffsetFlags != 0)
					{
						//Vector3 newScale = tParent.lossyScale;
						transform.localScale = m_attachOffset.scale;
					}
					else
					{
						//transform.localScale = tParent.lossyScale;
					}

					break;
				}
			case SfxAttachType.FixedPosAndRot:
			case SfxAttachType.FollowPosAndRot:
				{
					//bool follow = (m_attachType==SfxAttachType.FollowPosAndRot)l;

					UIWidget w = tAttach.GetComponent<UIWidget>();
					if (w)
						transform.position = SfxUtil.GetWidgetCenter(w);
					else
					{
						//transform.position = m_useAttachOffset ? (m_attachOffset.position + tAttach.position) : tAttach.position;
						transform.position = tAttach.position;
						if (m_attachOffsetFlags != 0)
							transform.localPosition += tAttach.rotation * m_attachOffset.position;
					}

					//if (follow||isFirst)
					transform.localRotation = (m_attachOffsetFlags != 0) ? (m_attachOffset.rotation * tAttach.rotation) : (tAttach.rotation);// Quaternion.identity;

					if (m_attachOffsetFlags != 0)
					{
						//Vector3 newScale = tAttach.lossyScale;
						//newScale.x *= m_attachOffset.scale.x;
						//newScale.y *= m_attachOffset.scale.y;
						//newScale.z *= m_attachOffset.scale.z;
						transform.localScale = m_attachOffset.scale;
					}
					else
					{
						//transform.localScale = tAttach.lossyScale;
					}

					break;
				}
			case SfxAttachType.AsChild:
				{
					transform.parent = tAttach;
					if (m_attachOffsetFlags != 0)
					{
						transform.localPosition = m_attachOffset.position;
						transform.localRotation = m_attachOffset.rotation;
						transform.localScale = m_attachOffset.scale;
					}
					else
					{
						transform.localPosition = Vector3.zero;
						transform.localRotation = Quaternion.identity;
						transform.localScale = Vector3.one;
					}
					break;
				}
			case SfxAttachType.AsChildNoScale:
				{
					transform.parent = tAttach;
					if (m_attachOffsetFlags != 0)
					{
						transform.localPosition = m_attachOffset.position;
						transform.localRotation = m_attachOffset.rotation;
						transform.localScale = m_attachOffset.scale;

						Vector3 beforeScale = m_attachOffset.scale;
						Vector3 parentScale = tAttach.lossyScale;
						transform.localScale = new Vector3(beforeScale.x / parentScale.x, beforeScale.y / parentScale.y, beforeScale.z / parentScale.z);
					}
					else
					{
						transform.localPosition = Vector3.zero;
						transform.localRotation = Quaternion.identity;
						transform.localScale = Vector3.one;

						Vector3 parentScale = tAttach.lossyScale;
						transform.localScale = new Vector3(1f / parentScale.x, 1f / parentScale.y, 1f / parentScale.z);
					}
					break;
				}
		}



		/**
		if ((m_flags & Flags.AffectByTargetScaler) == Flags.AffectByTargetScaler)
			transform.localScale = SfxProxy.GetModifiedScale(m_target.gameObject);
		 **/
	}
#else
	void _FollowAttachTarget(bool isFirst)
	{
		switch (m_attachType)
		{
			case SfxAttachType.FixedPos:
			case SfxAttachType._FollowPos_Unused:
			case SfxAttachType.FollowPos:
			{
				if(m_attachOffsetFlags == 0)
					_FollowAttachTargetByAttachPos();
				else
					_FollowAttachTargetByAttachPosAndRot(false);
				break;
			}
			case SfxAttachType.FixedPosAndRot:
			case SfxAttachType.FollowPosAndRot:
			{
				_FollowAttachTargetByAttachPosAndRot(true);
				break;
			}
			case SfxAttachType.AsChild:
			{
				_FollowAttachTargetAsChild(false);
				break;
			}
			case SfxAttachType.AsChildNoScale:
			{
				_FollowAttachTargetAsChild(true);
				break;
			}
		}
	}
#endif

	void _FollowAttachTargetByAttachPos()
	{
		transform.position = m_attachTransform.position;
	}

	void _FollowAttachTargetByAttachPosAndRot(bool attachTypeUseRotation)
	{
		// TODO: UIWidget을 대상으로 하는 SFX의 경우 추후 정리하자 /ukyang
		//UIWidget w = tAttach.GetComponent<UIWidget>();
		//if (w)
		//	transform.position = SfxUtil.GetWidgetCenter(w); // Widget의 Center를 이용해야 정확하다

		transform.position = m_attachTransform.position;
		if ((m_attachOffsetFlags & TransformFlag.Pos) != 0)
		{
			if (attachTypeUseRotation)
				transform.position += m_attachTransformRoot.rotation * m_attachOffset.position;
			else
				transform.position += m_attachOffset.position;
		}

		if ((m_attachOffsetFlags & TransformFlag.Rot) != 0)
		{
			if (attachTypeUseRotation)
				transform.rotation = m_attachTransformRoot.rotation * m_attachOffset.rotation;
			else
				transform.rotation = m_attachOffset.rotation;
		}
		else
		{
			if (attachTypeUseRotation)
				transform.rotation = m_attachTransformRoot.rotation;
		}

		if ((m_attachOffsetFlags & TransformFlag.Scale) != 0)
		{
			transform.localScale = m_attachOffset.scale;
		}
	}

	void _FollowAttachTargetAsChild(bool noScale)
	{
		transform.parent = m_attachTransform;
		if (m_attachOffsetFlags != 0)
		{
			transform.localPosition = m_attachOffset.position;
			transform.localRotation = m_attachOffset.rotation;
			if (noScale)
			{
				Vector3 beforeScale = m_attachOffset.scale;
				Vector3 parentScale = m_attachTransform.lossyScale;
				transform.localScale = new Vector3(beforeScale.x / Mathf.Max(Mathf.Epsilon, parentScale.x), beforeScale.y / Mathf.Max(Mathf.Epsilon, parentScale.y), beforeScale.z / Mathf.Max(Mathf.Epsilon, parentScale.z));
			}
			else
			{
				transform.localScale = m_attachOffset.scale;
			}
		}
		else
		{
			transform.localPosition = Vector3.zero;
			transform.localRotation = Quaternion.identity;
			if (noScale)
			{
				Vector3 parentScale = m_attachTransform.lossyScale;
				transform.localScale = new Vector3(1f / parentScale.x, 1f / parentScale.y, 1f / parentScale.z);
			}
			else
			{
				transform.localScale = Vector3.one;
			}
		}
	}

	public SfxParticleExtension GetDefaultParticleExtension()
	{
		return transform.GetComponentInChildren<SfxParticleExtension>();
	}

	//public T GetSfxProperty<T>(string name)
	//{
	//    System.Object value = null;
	//    if (m_propertyMap == null)
	//        return default(T);
	//    if (m_propertyMap.TryGetValue(name, out value))
	//        return (T)value;
	//    return default(T);
	//}

	//public void SetSfxProperty(string name, System.Object value)
	//{
	//    if (m_propertyMap == null)
	//        m_propertyMap = new Dictionary<string, System.Object>();

	//    m_propertyMap.Add(name, value);
	//}

	public void SetParticlePositionFromTo(Vector3 from, Vector3 to)
	{
		SetParticlePositionFromTo(from.x, from.y, to.x, to.y);
	}

	public void SetParticlePositionFromTo(float xFrom, float yFrom, float xTo, float yTo)
	{
		//		if (ClientViewConst._setupData==null || ClientViewConst._setupData._sfxOn)
		//		{
		SfxParticleExtension extension = transform.GetComponentInChildren<SfxParticleExtension>();
		if (extension)
		{
			SetPosition(xFrom, yFrom);
			extension.m_tractionPos = new Vector2(xTo, yTo);
		}
		//		}
	}

	public void SetDigitBoardValues(int xPos, int yPos, int num)
	{
		SetPosition(xPos, yPos);
		SfxDigitBoard board = transform.GetComponentInChildren<SfxDigitBoard>();
		if (board)
			board.number = num;
	}

	public List<Sfx> GetChildContainers() { return m_childContainers; }

	public void AddChildContainer(Sfx c, SfxLoader byLoader)
	{
		if (m_childContainers == null)
			m_childContainers = new List<Sfx>();
		m_childContainers.Add(c);
		c.SetParentContainer(this, byLoader);
	}

	public void SetParentContainer(Sfx c, SfxLoader byLoader)
	{
		m_parentContainer = c;
		//--m_loaderRef = byLoader;
	}

	public Sfx GetTopOwnerSfx()
	{
		if (m_parentContainer == null)
			return this;
		return m_parentContainer.GetTopOwnerSfx();
	}

	public bool IsInfiniteSfx()
	{
		//if (!m_anim.isPlaying)
		//	return false;

		bool isInfinite = (m_anim.clip.wrapMode == WrapMode.Default || m_anim.clip.wrapMode == WrapMode.Once) ? false : true;
		if (isInfinite && m_decayTime != 0)
			isInfinite = false;

		if (!isInfinite && m_childContainers != null)
		{
			for (int i = 0; i < m_childContainers.Count; i++)
			{
				Sfx c = m_childContainers[i];
				if (c && c.IsInfiniteSfx())
				{
					isInfinite = true;
					break;
				}
			}
		}
		return isInfinite;
	}

	public float GetLocalTime()
	{
		return m_localTime;
	}

	AnimationState GetFirstAnimState()
	{
		IEnumerator i = m_anim.GetEnumerator();
		i.MoveNext();
		return (AnimationState)i.Current;
	}

	public void PlayAnimForward(float speed = 1, bool rewind = true)
	{
		AnimationState state = GetFirstAnimState();
		if (rewind)
			state.time = 0;
		state.speed = speed;
		m_anim.Play();
	}

	public void PlayAnimBackward(float speed = 1, bool rewind = true)
	{
		AnimationState state = GetFirstAnimState();
		if (rewind)
			state.time = state.length;
		state.speed = -1f * speed;
		m_anim.Play();
	}

	public void SetAnimPosToEnd()
	{
		AnimationState state = GetFirstAnimState();
		m_anim.Play();
		state.time = state.length;
		m_anim.Sample();
		m_anim.Stop();
	}

	public void SetAnimPosToBegin()
	{
		AnimationState state = GetFirstAnimState();
		m_anim.Play();
		state.time = 0;
		m_anim.Sample();
		m_anim.Stop();
	}

	public void SendEventToOwner(SfxEventType type, int param)
	{
		if(m_parentContainer != null)
			m_parentContainer.SendEventToOwner(type, param);

		//if (m_parentContainer)
		//{
		//	if (!m_loaderRef)
		//		return;
		//	int callerSlotIndex = m_loaderRef.FindCoupledCallerGameObjectSlot(slotIndex);
		//	if (callerSlotIndex == -1)
		//		return;
		//	m_parentContainer.SendEventToOwner(type, callerSlotIndex);
		//	return;
		//}

		if (!isChild && eventCallback != null)
			eventCallback(this, type, param.ToString());
	}

	// srcGo를 destGo의 위치로 즉시 이동한다.
	

	
	public void AddParticleNode(SfxParticleNode node)
	{
		if (m_particleNodes == null)
			m_particleNodes = new List<SfxParticleNode>();
		m_particleNodes.Add(node);
	}

	public Transform attachTransform
	{
		get { return m_attachTransform; }
		set { m_attachTransform = value; }
	}
	//public SfxAttachType attachType
	//{
	//	get { return m_attachType; }
	//	set { m_attachType = value; }
	//}

	////public void ApplyParamSlots()
	////{
	////	SfxNode[] nodes = gameObject.GetComponentsInChildren<SfxNode>(true);
	////	for (int i = 0; i < nodes.Length; i++)
	////	{
	////		nodes[i].TryReplaceResource();
	////	}
	////}

	public void SetVisible(bool visible)
	{
		Renderer[] renderers = GetComponentsInChildren<Renderer>();

		for (int i = 0; i < renderers.Length; i++)
		{
			renderers[i].enabled = visible;
		}
	}

	[System.NonSerialized] public bool resumed = false;

	public void SetPlaybackSpeed(float speed)
	{
		if (m_state < State.Decayed)
		{
			_playbackSpeed = speed;
			_SetAllParticlesPlaybackSpeed(speed);
		}
	}
	void _SetAllParticlesPlaybackSpeed(float speed)
	{
		if ((m_flags & Flags.UseUnscaledTime) == 0)
		{
			for (int i = 0; i < m_particleSystems.Length; i++)
			{
				ParticleSystem ps = m_particleSystems[i];
				if (ps != null)
				{ var main = ps.main; main.simulationSpeed = _playbackSpeed; }

				//particleSystems[i].Simulate(Time.deltaTime, true, false);
			}
		}
	}

	List<SfxParamSlotListener> m_paramSlotListeners;

	public void AddParamSlotListener(SfxParamSlotListener listener, int noExposeAnimEvent=0)
	{
		if (m_paramSlotListeners == null)
			m_paramSlotListeners = new List<SfxParamSlotListener>();
		if (m_paramSlotListeners.IndexOf(listener) == -1)
			m_paramSlotListeners.Add(listener);
	}

	public void SetRenderColor(Renderer[] renderers, Color color)
	{
		if (Application.isPlaying && renderers != null)
		{
			for (int i = 0; i < renderers.Length; i++)
			{
				Renderer r = renderers[i];
				if (r != null)
					r.material.SetColor(@"_TintColor", color);
			}
		}
	}

	void _OnParamSlotAssigned(int slotIdx, SfxParamSlot slot)
	{
		if (m_paramSlotListeners == null)
			return;
		for (int i = 0; i < m_paramSlotListeners.Count; i++)
			m_paramSlotListeners[i].OnSfxParamSlotAssigned(slotIdx, slot);
	}

	public void OnCutsceneStarted()
	{
		if(eventCallback != null)
			eventCallback(this, SfxEventType.CutsceneStart, string.Empty);
	}

	public void ShowSkipButton(bool show)
	{
        /*--
		if (show && !_isShowingSkipBt)
		{
			_isShowingSkipBt = true;

			SkipButtonUi.Show(delegate()
			{
				SfxManager.UnloadSfx(this);				
			});
		}

		if (!show && _isShowingSkipBt)
		{
			_isShowingSkipBt = false;
			SkipButtonUi.Hide();
		}
        --*/
	}

	[System.NonSerialized]
	public SfxEventCallback eventCallback;

	[System.NonSerialized]
	public SfxAnimEventCallback animEventCallback;
}
