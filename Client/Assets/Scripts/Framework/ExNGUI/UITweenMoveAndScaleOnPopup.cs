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
[AddComponentMenu("FR NGUI/UITweenMoveAndScaleOnPopup")]
public class UITweenMoveAndScaleOnPopup : MonoBehaviour
{
	// 공유할 TweenTransfrom
	public TweenTransform _sharedTweenTransfrom;

	// 공유할 TweenScale
	public TweenScale _sharedTweenScale;

	// Tween 대상 오브젝트(지정되지 않으면 자신을 Tween시킨다)
	public Transform _tweenTransfromTarget;
	public Transform _tweenScaleTarget;

	Transform _cachedScaleTrans;
	Transform _cachedTransfromTrans;
	bool _isTransfromTweenRunning = false;
	bool _isSacleTweenRunning = false;
	float _startTime = 0f;
	float _factor = 0f;

	[HideInInspector]
	public List<EventDelegate> onFinished = new List<EventDelegate>();

	public Transform cachedScaleTagetTransform { get { if (_cachedScaleTrans == null) _cachedScaleTrans = _tweenScaleTarget == null ? transform : _tweenScaleTarget; return _cachedScaleTrans; } }
	public Transform cachedTransfromTagetTransform { get { if (_cachedScaleTrans == null) _cachedTransfromTrans = _tweenTransfromTarget == null ? transform : _tweenTransfromTarget; return _cachedTransfromTrans; } }
	public Vector3 ScaleValue { get { return cachedScaleTagetTransform.localScale; } set { cachedScaleTagetTransform.localScale = value; } }
	public Vector3 TransfromValue { get { return cachedTransfromTagetTransform.localPosition; } set { cachedTransfromTagetTransform.localPosition = value; } }

	void OnUpdateScale(float factor)
	{
		ScaleValue = _sharedTweenScale.from * (1f - factor) + _sharedTweenScale.to * factor;
	}

	void OnUpdateTransfrom(float factor)
	{
		TransfromValue = _sharedTweenTransfrom.from.localPosition * (1f - factor) + _sharedTweenTransfrom.to.localPosition * factor;
	}

	void Start()
	{
		PlayTransfromTween();
		_tweenScaleTarget.transform.localScale = _sharedTweenScale.from;
		_tweenTransfromTarget.transform.localPosition = _sharedTweenTransfrom.from.localPosition;
		Update(); 
	}

	void PlayTransfromTween()
	{
		_startTime = Time.time;
		_isTransfromTweenRunning = true;
		_factor = 0;
	}

	void PlayScaleTween()
	{
		_startTime = Time.time;
		_isSacleTweenRunning = true;
		_factor = 0;
	}

	void Update()
	{
		if ((_sharedTweenScale == null || _tweenTransfromTarget == null) ||
			(_isTransfromTweenRunning == false && _isSacleTweenRunning == false) )
			return;

		float delta = Time.deltaTime;
		float time = Time.time;

		if (time < _startTime) return;

		float advance = delta * Mathf.Abs((_sharedTweenScale.duration > 0f) ? 1f / _sharedTweenScale.duration : 1000f);
		_factor += advance;

		if (_isTransfromTweenRunning)
		{
			if (_sharedTweenTransfrom.duration == 0f || _factor > 1f)
			{
				_factor = Mathf.Clamp01(_factor);
				float curveVal = _sharedTweenTransfrom.animationCurve.Evaluate(_factor);
				OnUpdateTransfrom(curveVal);

				if (_sharedTweenTransfrom.duration == 0f || _factor == 1f)
				{
					_isTransfromTweenRunning = false;
					PlayScaleTween();
				}
			}
			else
			{
				float curveVal = _sharedTweenTransfrom.animationCurve.Evaluate(_factor);
				OnUpdateTransfrom(curveVal);
			}
		}

		if(_isSacleTweenRunning)
		{
			if (_sharedTweenScale.duration == 0f || _factor > 1f)
			{
				_factor = Mathf.Clamp01(_factor);
				float curveVal = _sharedTweenScale.animationCurve.Evaluate(_factor);
				OnUpdateScale(curveVal);

				if (_sharedTweenScale.duration == 0f || _factor == 1f)
					_isSacleTweenRunning = false;

				if (onFinished != null)
					EventDelegate.Execute(onFinished);
			}
			else
			{
				float curveVal = _sharedTweenScale.animationCurve.Evaluate(_factor);
				OnUpdateScale(curveVal);
			}
		}
		
	}
}
