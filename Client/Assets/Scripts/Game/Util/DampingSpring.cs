using UnityEngine;
using System.Collections;

class DamppingSpring
{
	Vector3 _amplitude;
	float _dampConst = 1;
	Vector3 _cycle;
	Vector3 _offsetT; // 진동주기의 랜덤 오프셋
	float _startTime;
	float _duration; // 감쇄전 진동 유지시간 (이 시간동안은 감쇄가 되지 않고 흔들림이 일정하게 지속된다)

	public DamppingSpring()
	{
		_cycle = Vector3.one;
		_dampConst = 1;
	}
	public void SetForce(Vector3 force, float mass, float duration = 0)
	{
		//force, mass 두 값으로 세 factor를 어떻게 세팅할것인가. 많은 테스트가 필요
		_amplitude = force;// *.05f;	//진동폭은 힘에 비례
		_dampConst = 10 / Mathf.Max(0.00001f, mass);		//가벼우면 빠르게 감소할것이다
		_duration = duration;

		//가벼우면 주기도 짧을것이다
		_cycle = new Vector3(Random.Range(0.18f, 0.22f) * mass, Random.Range(0.18f, 0.22f) * mass, Random.Range(0.18f, 0.22f) * mass);
		_offsetT.x = Random.Range(0f, 1f);
		_offsetT.y = Random.Range(0f, 1f);
		_offsetT.z = Random.Range(0f, 1f);
		_startTime = Time.time;
	}

	public Vector3 GetDelta()
	{
		Vector3 damppedAmp;
		return GetDelta(out damppedAmp);
	}

	public Vector3 GetDelta(out Vector3 retDamppedAmp)
	{
		float time = Time.time - _startTime;
		//sin과 지수감소로 감쇠진동을 흉내. 더 좋은 방법?

		Vector3 delta;
		
		delta.x = _Damp(_amplitude.x, time, _cycle.x, _offsetT.x, out retDamppedAmp.x);
		delta.y = _Damp(_amplitude.y, time, _cycle.y, _offsetT.y, out  retDamppedAmp.y);
		delta.z = _Damp(_amplitude.z, time, _cycle.z, _offsetT.z, out retDamppedAmp.z);
		return delta;
	}
	float _Damp(float amp, float time, float fcycle, float offsetT, out float retDamppedAmp)
	{
		float dampTime = Mathf.Max(0, time - _duration);
		float damppedAmp = amp * Mathf.Exp(-_dampConst * (dampTime * dampTime));
		float T = (Mathf.PI * 2) * (offsetT + time / fcycle);
		float delta = Mathf.Sin(T) * damppedAmp;
		// offsetT에 의해 초기값이 튀므로 1/8주기동안 보간
		delta = Mathf.Lerp(0, delta, (Mathf.PI * 0.25f) * time / fcycle);
		retDamppedAmp = damppedAmp;
		return delta;
	}
}
