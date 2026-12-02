using UnityEngine;
using System.Collections;
using System.Collections.Generic;

/// <summary>
/// Popup창이 열릴 때 UI Scaling 목적.
/// AnimationCurve를 공유하기 위해 _sharedTweenScale 속성을 지정한다.
/// 옵션으로 Tween 대상 지정을 _tweenTarget 속성으로 할 수 있다.
/// 
/// TODO: UITweenScaleOnClick과 코드 공유 필요.
/// 
/// </summary>
[AddComponentMenu("FR NGUI/UITweenScaleOnPopup")]
public class UITweenScaleOnPopup : MonoBehaviour {

	// 공유할 TweenScale
	public TweenScale _sharedTweenScale;

	// Tween 대상 오브젝트(지정되지 않으면 자신을 Tween시킨다)
	public Transform _tweenTarget;

	Transform _cachedTrans;
	bool _isRunning = false;
	float _startTime = 0f;
	float _factor = 0f;

	[HideInInspector]
	public List<EventDelegate> onFinished = new List<EventDelegate>();

	public Transform cachedTransform { get { if (_cachedTrans == null) _cachedTrans = _tweenTarget == null ? transform : _tweenTarget; return _cachedTrans; } }
	public Vector3 value { get { return cachedTransform.localScale; } set { cachedTransform.localScale = value; } }

	void OnUpdate(float factor)
	{
		value = _sharedTweenScale.from * (1f - factor) + _sharedTweenScale.to * factor;
	}

	void Start()
	{
		Play();
		Update(); 
	}

	void Play()
	{
		_startTime = Time.time;
		_isRunning = true;
		_factor = 0;
	}

	void Update()
	{
		if (_sharedTweenScale == null || !_isRunning)
			return;

		float delta = Time.deltaTime;
		float time = Time.time;

		if (time < _startTime) return;

		float advance = delta * Mathf.Abs((_sharedTweenScale.duration > 0f) ? 1f / _sharedTweenScale.duration : 1000f);
		_factor += advance;

		if (_sharedTweenScale.duration == 0f || _factor > 1f)
		{
			_factor = Mathf.Clamp01(_factor);
			float curveVal = _sharedTweenScale.animationCurve.Evaluate(_factor);
			OnUpdate(curveVal);

			if (_sharedTweenScale.duration == 0f || _factor == 1f)
				_isRunning = false;

			if (onFinished != null)
				EventDelegate.Execute(onFinished);
		}
		else
		{
			float curveVal = _sharedTweenScale.animationCurve.Evaluate(_factor);
			OnUpdate(curveVal);
		}
	}
}
