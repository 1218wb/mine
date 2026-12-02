using UnityEngine;
using System.Collections;
using System.Collections.Generic;

/// <summary>
/// 버튼 클릭시 Scale Tween 후 Click이벤트를 보내는 구현.
/// AnimationCurve를 공유하기 위해 _sharedTweenScale 속성을 지정한다.
/// 옵션으로 Tween 대상 지정을 _tweenTarget 속성으로 할 수 있다.
/// 
/// TODO: UITweenScaleOnPopup과 코드 공유 필요.
/// 
/// </summary>
[AddComponentMenu("FR NGUI/UITweenScaleOnClick")]
public class UITweenScaleOnClick : MonoBehaviour
{
	// 공유할 TweenScale
	public TweenScale _sharedTweenScale;

	// Tween 대상 오브젝트(지정되지 않으면 자신을 Tween시킨다)
	public Transform _tweenTarget;

	// true면 cllick이벤트를 즉시 notify하는 대신 Tween이 종료된 후 notify한다.
	public bool _notifyAfterFinished = true;

	Transform _cachedTrans;
	bool _isRunning = false;
	float _startTime = 0f;
	float _factor = 0f;

	static public UITweenScaleOnClick current;

	[HideInInspector]
	public List<EventDelegate> onClick = new List<EventDelegate>();

	public Transform cachedTransform { get { if (_cachedTrans == null) _cachedTrans = _tweenTarget==null ? transform : _tweenTarget; return _cachedTrans; } }
	public Vector3 value { get { return cachedTransform.localScale; } set { cachedTransform.localScale = value; } }

	void OnUpdate(float factor)
	{
		value = _sharedTweenScale.from * (1f - factor) + _sharedTweenScale.to * factor;
	}

	protected virtual void Start()
	{
		//Update();
	}

	void OnClick()
	{
		if (!_isRunning && _notifyAfterFinished==false && onClick != null)
		{
			current = this;
			EventDelegate.Execute(onClick);
			current = null;
		}

		Play();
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

			if (_notifyAfterFinished && onClick != null)
			{
				current = this;
				EventDelegate.Execute(onClick);
				current = null;
			}
		}
		else
		{
			float curveVal = _sharedTweenScale.animationCurve.Evaluate(_factor);
			OnUpdate(curveVal);
		}
	}
}
