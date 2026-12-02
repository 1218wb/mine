using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using Holoville.HOTween;
using UnityEngine;

public class PortraitTurningAnim
{
	Tweener _tweener;

	Transform _portraitTrans;
	Vector3 _inflateScale = new Vector3(1.1f, 1.1f, 1f);
	public float _rotation = 0;

	public void Setup(Transform portraitTrans)
	{
		_portraitTrans = portraitTrans;
	}
	public void Destroy()
	{
		FrUtil.SafeKill(ref _tweener);
	}

	public void Start()
	{
		Stop();

		// 키우고
		_tweener = HOTween.To(_portraitTrans, 0.1f, new TweenParms().Prop(@"localScale", _inflateScale).Ease(EaseType.Linear).Delay(0).OnComplete((ev) =>
		{
			// 돌리고
			_rotation = 0;
			_tweener = HOTween.To(this, 0.2f, new TweenParms().Prop(@"_rotation", Mathf.PI * 2).Ease(EaseType.Linear)/*.Delay(0.1f)*/.OnUpdate((ev2) =>
			{
				Vector3 scale = _inflateScale;
				scale.x = _inflateScale.x * Mathf.Cos(_rotation);
				_portraitTrans.localScale = scale;
			})
			.OnComplete((ev3)=>
			{
				// 줄이고
				_tweener = HOTween.To(_portraitTrans, 0.1f, new TweenParms().Prop(@"localScale", Vector3.one).Ease(EaseType.Linear)/*.Delay(0.1f)*/.OnComplete((ev4) =>
				{
					_tweener = null;
				}));
			}));
		}));
	}

	public void Stop()
	{
		FrUtil.SafeKill(ref _tweener);
		_portraitTrans.localScale = Vector3.one;
		_rotation = 0;
	}

	public bool IsRunning()
	{
		return _tweener != null;
	}
}
