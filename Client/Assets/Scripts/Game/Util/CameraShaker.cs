using UnityEngine;
using System.Collections;
using System.Collections.Generic;

// Camera 흔드는 놈

// _target 파라메터:
// 흔들 대상. 카메라를 직접 연결하는 대신 상위 오브젝트를 마련하여 연결하는걸 강력 권장(카메라는 연출등으로 움직일 수 있으므로)
// 또한 target은 실행시간동안 위치가 변하지 않는 오브젝트여야 한다.
//
	
public class CameraShaker : MonoBehaviour 
{
	public GameObject _target;

	// 인스펙터에서 테스트하기 좋게 파라메터를 노출시켜 놓는다.
	//

	public Vector3 _size = Vector3.one;
	public float _mass = 1;
	public bool _isLocal = false;
	public float _delayTime = 0;

	//Vector3 _targetLocalPos;

	List<DamppingSpring> _dampers = new List<DamppingSpring>();

	Transform _targetTransform;

	public void StartShake(bool isLocal, Vector3 size, float mass, float delayTime)
	{
		_size = size;
		_mass = mass;

		FrUtil.WaitForSeconds(this, delayTime, delegate()
		{
			DamppingSpring damper = new DamppingSpring();
			damper.SetForce(_size, _mass);
			_dampers.Add(damper);
		});
		enabled = true;
	}

	public Vector3 targetPos
	{
		get
		{
			return _targetTransform.position;
		}
		set
		{
			_targetTransform.position = value;
		}
	}
	public Quaternion targetRot
	{
		get
		{
			return _targetTransform.rotation;
		}
		set
		{
			_targetTransform.rotation = value;
		}
	}
	
	void Awake()
	{
		if (_target != null)
		{
			_targetTransform = _target.transform;
			//_targetLocalPos = _targetTransform.localPosition;
		}
	}
	
	void Update()
	{
		Vector3 deltaSum = Vector3.zero;

		for(int i=_dampers.Count-1; i>=0; i--)
		{
			DamppingSpring damper = _dampers[i];
			
			Vector3 damppedAmp;
			Vector3 delta = damper.GetDelta(out damppedAmp);

			if (_isLocal)
			{
				delta = transform.localToWorldMatrix.MultiplyVector(delta);
			}

			if (damppedAmp.sqrMagnitude < 0.000001f)
			{
				_dampers.RemoveAt(i);
			}

			deltaSum += delta;
		}

		_target.transform.localPosition = deltaSum;
		
		if(_dampers.Count == 0)
		{
			_target.transform.localPosition = Vector3.zero;
		}
	}
}
