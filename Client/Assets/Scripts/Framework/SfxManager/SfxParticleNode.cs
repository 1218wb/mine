using UnityEngine;
using System.Collections;

//[ExecuteInEditMode]
public class SfxParticleNode : MonoBehaviour
{
	public float _timeout = 0;
	public int m_paramSlotIdx = -1;
	public SfxAttachType m_attachType = SfxAttachType.None;
	public bool _useCustomRQ = false;
	public int _customRQ = 5000;

	ParticleSystem _ps;
	GameObject _attachTargetGo = null;
	float _localTime = 0;

	Sfx _sfx;

	//int _renderQueueOffset = 1;

	bool _started = false;
	// RenderQueue 조정을 위한 mtrl.
	Material _mtrl;

	public void ForceSetRenderQueue(int val)
	{
		_customRQ = val;
		// edit모드에서 일단 금지
		_SetRenderQueue(val);
	}


	void Start()
	{
		_started = true;
		_ps = GetComponent<ParticleSystem>();

		_sfx = SfxUtil.GetOwnerSfx(gameObject);
		_sfx.AddParticleNode(this);

		if (m_attachType != SfxAttachType.None)
		{
			_attachTargetGo = FindTargetGameObject();
		}

		if (m_attachType == SfxAttachType.FixedPos)
		{
			transform.position = SfxUtil.GetGameObjectCenter(_attachTargetGo);
		}
		else // SfxAttachType.GameObject or SfxAttachType.FollowGameObject 인 경우
		{
			transform.position = SfxUtil.GetGameObjectCenter(_attachTargetGo ? _attachTargetGo : gameObject);
		}
		if(_useCustomRQ)
			_SetRenderQueue();
	}

	/// <summary>
	/// ParticleSystem의 RenderQueue 번호를 상위 panel의 renderQueue + offset으로 지정한다.
	/// 단, forceRQ가 -1이 아니면 faceRQ 값으로 강제 지정된다.
	/// </summary>

	void _SetRenderQueue(int forceRQ = -1)
	{
		// 편집모드에서는 renderer의 material을 변경하지 않는다.
		if (!Application.isPlaying)
			return;

		Renderer ren = GetComponent<Renderer>();

		if (ren == null)
		{
			ParticleSystem sys = GetComponent<ParticleSystem>();
			if (sys != null)
				ren = sys.GetComponent<Renderer>();
		}

		if (ren != null)
		{
			if (forceRQ != -1)
				_customRQ = forceRQ;

			if (_mtrl == null)
			{
				if (ren.sharedMaterial == null)
				{
					FrDebug.Assert(false, "renderer.sharedMaterial is null - SFX[" + _sfx.gameObject + "]");
				}
				else
				{
					_mtrl = new Material(ren.sharedMaterial);
					ren.material = _mtrl;
				}
			}

			if(_mtrl != null)
				_mtrl.renderQueue = _customRQ;
		}
	}


	public void SetRenderQueueOffset(int offset)
	{
		//_renderQueueOffset = offset;
		if (_started && _useCustomRQ)
			_SetRenderQueue();
	}

	public void AttachTarget(GameObject target, SfxAttachType attachType)
	{
		_attachTargetGo = target;
		m_attachType = attachType;
	}

	GameObject FindTargetGameObject()
	{
		Sfx ownerSfx = SfxUtil.GetOwnerSfx(transform);
		if (m_paramSlotIdx != -1 && ownerSfx)
		{
			return ownerSfx.GetParamSlot(m_paramSlotIdx).GetOuterObj(ownerSfx.runtimeCreated) as GameObject;
		}
		return null;
	}

	void Update()
	{
		if (_ps != null)
		{
			if(_sfx._playbackSpeed == 1f)
				_localTime += Time.deltaTime;
			else
				_localTime += Time.deltaTime * _sfx._playbackSpeed;

			if (_ps.main.loop)
			{
				if (_timeout != 0 && _localTime >= _timeout)
				{
					ObsoleteUtil.ParticleSystemSetEmitRate(_ps, 0);
					//if (_ps.particleCount == 0)
					//{
					//	NGUITools.Destroy(gameObject);
					//	return;
					//}
				}
			}
			else
			{
				if (_ps.time >= _ps.main.duration && _ps.particleCount == 0)
				{
					//NGUITools.Destroy(gameObject);
					return;
				}
			}

			if (_attachTargetGo)
				_ps.transform.position = SfxUtil.GetGameObjectCenter(_attachTargetGo);
		}
#if UNITY_EDITOR
		//ReassignRenderQueueForTest();
#endif
	}

	public void Decay()
	{
		if (_ps != null)
		{
			//FrDebug.Log("particle decay:" + SfxUtil.GetOwnerContainer(transform).name);
			ObsoleteUtil.ParticleSystemSetEmitRate(_ps, 0);
		}
	}

	void OnDestroy()
	{
		//if (_mtrl != null)
		//   _mtrl = null;
		if(_mtrl != null)
			NGUITools.Destroy(_mtrl);
	}

	void ReassignRenderQueueForTest()
	{
		Renderer ren = GetComponent<Renderer>();
		if (ren == null)
		{
			ParticleSystem sys = GetComponent<ParticleSystem>();
			if (sys != null)
				ren = sys.GetComponent<Renderer>();
		}
		if (ren == null)
			return;

		else if (_sfx != null)
		{
			// SFX 새버전 적용시 고려
			//UIPanel panel = GuiUtil.GetOwnerPanel(transform);
			//if(panel != null)
			//	renderQueue = panel.startingRenderQueue + _renderQueueOffset;
		}

		if (_mtrl != null && _mtrl.renderQueue != _customRQ)
			_mtrl.renderQueue = _customRQ;
	}
}
