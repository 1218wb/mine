using UnityEngine;
using System.Collections;
using System.Collections.Generic;

public enum AutoZoomHoldFlags
{
	SkillFocus = 1<<0,
	VictoryCutScene = 1<<1,
	SkillTestScene = 1<<2,
	Dialog = 1<<3,
	TacticPause = 1<<4,
}

/// <summary>
/// 카메라 통제용 컨트롤러.
/// 
/// 카메라 흔들기를 포함하여 카메라의 위치, 회전 등의 변경을 위한 접근이 여러지점에서 다발적으로 이루어짐으로써 발생하는 문제해결을 위해 컨트롤러를 둔다.
/// 본 컨트롤러는 Camera오브젝트의 parent에 위치하며, 카메라를 대신하여 위치, 회전, 카메라 흔들기 동작을 시행한다.
/// 
/// Camera흔들기의 경우, 자식오브젝트인 Camera의 local좌표를 변경시킨다.
/// Camera위치나 회전지정의 경우, CameraController 오브젝트 자신의 transform을 변경함으로써 간접적용된다.
/// </summary>
public class CameraController : MonoBehaviour {

	public Transform _targetCamera; // 대상 카메라(반드시 자식 Hierarchy내에 있어야 한다)

	// Shake파라메터들은 인스펙터에서 테스트하기 좋게 파라메터를 노출시켜 놓는다.

	public Vector3 _shakeSize = Vector3.one;
	public float _shakeMass = 1;
	public float _duration = 0;
	public bool _isShakeLocal = false; // 카메라 로컬공간 기준 흔들기인가.
	public float _shakeDelayTime = 0;

	List<DamppingSpring> _dampers = new List<DamppingSpring>();

	Transform _cachedTransform;

	public Transform cachedTransform { get { return _cachedTransform; } }

	// 오토 줌아웃 기능. 카메라에서 벗어난 액터를 포함하기 위해 카메라를 후퇴시키는 기능
	public Vector3 _zoomOut; // 디버깅을 위해 public
	public Vector3 _zoomOutWant; // 디버깅을 위해 public

	[EnumFlagAttribute]
	public AutoZoomHoldFlags _autoZoomHoldFlags = 0; // 디버깅을 위해 public

	public Vector3 _basePosition;
	public Quaternion _baseRotation;
	bool _basePositionInit = false;

	public Vector3 basePosition
	{
		get
		{
			return _basePosition;
		}
		set
		{
			_basePosition = value;
			_basePositionInit = true;
			finalPosition = _basePosition + _zoomOut;
		}
	}

	public Quaternion baseRotation
	{
		get
		{
			return _baseRotation;
		}
		set
		{
			_baseRotation = value;
			finalRotation = _baseRotation;
		}
	}

	public Vector3 finalPosition
	{
		get
		{
			return transform.position;
		}
		set
		{
			transform.position = value;
		}
	}

	public Quaternion finalRotation
	{
		get
		{
			return transform.rotation;
		}
		set
		{
			transform.rotation = value;
		}
	}

	public void ClearOffset()
	{
		_zoomOut = _zoomOutWant = Vector3.zero;
	}
	public void ClearOffsetEventually()
	{
		_autoZoomHoldFlags = 0;
		_zoomOutWant = Vector3.zero;
	}

	void Awake()
	{
		_cachedTransform = transform;
	}

	public void StartShake(bool isLocal, Vector3 size, float mass, float duration = 0, float delayTime = 0)
	{
		_shakeSize = size;
		_shakeMass = mass;
		_duration = duration;

		FrUtil.WaitForSeconds(this, delayTime, delegate()
		{
			DamppingSpring damper = new DamppingSpring();
			damper.SetForce(_shakeSize, _shakeMass, _duration);
			_dampers.Add(damper);
		});
		enabled = true;
	}

	public void ClearShake()
	{
		_dampers.Clear();
	}

	void Update()
	{
		if (!_basePositionInit)
		{
			_basePosition = transform.position;
			_baseRotation = transform.rotation;
			_basePositionInit = true;
		}
        /*--
		if (_autoZoomHoldFlags == 0)
		{
			if ((_zoomOut - _zoomOutWant).sqrMagnitude < Mathf.Epsilon)
				_zoomOut = _zoomOutWant;
			else
				_zoomOut = NGUIMath.SpringLerp(_zoomOut, _zoomOutWant, BattleVisualSettings.Instance.autoZoomOut.springStrength, Time.deltaTime);

			
		}
        --*/

		if ((_autoZoomHoldFlags & (AutoZoomHoldFlags.SkillFocus | AutoZoomHoldFlags.VictoryCutScene)) == 0) // skillFocus시는 finalPosition을 직접 조절하므로 basePosition으로 연산하면 안된다.
		{
			finalPosition = _basePosition + _zoomOut;
			finalRotation = _baseRotation;
		}
		_UpdateShake();
	}

	void FixedUpdate()
	{
        /*--
		if (!DeveloperConfig.Instance.battle.supressAutoZoomOut)
		{
			_zoomOutWant = Vector3.zero;
			BattleSceneManager bsMgr = SceneManager.Instance as BattleSceneManager;
			if (bsMgr != null)
			{
				_zoomOutWant = bsMgr.CalcZoomOutAmountForPullshot();
				_zoomOutWant = _targetCamera.localToWorldMatrix.MultiplyVector(_zoomOutWant);
				//_zoomOutWant = transform.worldToLocalMatrix.MultiplyVector(_zoomOutWant);
			}
		}
        --*/
	}

	void _UpdateShake()
	{
		
		Vector3 deltaSum = Vector3.zero;

		for (int i = _dampers.Count - 1; i >= 0; i--)
		{
			DamppingSpring damper = _dampers[i];

			Vector3 damppedAmp;
			Vector3 delta = damper.GetDelta(out damppedAmp);

			if (_isShakeLocal)
			{
				delta = transform.localToWorldMatrix.MultiplyVector(delta);
			}

			if (damppedAmp.sqrMagnitude < 0.000001f)
			{
				_dampers.RemoveAt(i);
			}

			deltaSum += delta;
		}

		

		//BattleSceneManager bsMgr = SceneManager.Instance as BattleSceneManager;
		//if (bsMgr != null && bsMgr._tacticalPaused)
		//{
		//	// 전술모드시엔 offset이 없도록 한다.
		//	_targetCamera.localPosition = Vector3.zero;
		//}
		//else
		{
			_targetCamera.localPosition = /*_zoomOut + */deltaSum;

			if (_dampers.Count == 0)
			{
				_targetCamera.localPosition = /*_zoomOut + */Vector3.zero;
				//enabled = false;
			}
		}
	}

	public void HoldAutoZoom(AutoZoomHoldFlags reason)
	{
		_autoZoomHoldFlags |= reason;
	}
	public void ResumeAutoZoom(AutoZoomHoldFlags reason)
	{
		_autoZoomHoldFlags &= ~reason;
	}

}
