using UnityEngine;
using System.Collections;
using Holoville.HOTween;
using Holoville.HOTween.Core;
using System;

/// <summary>
/// 실수값 증가 Tween.
/// </summary>
public class NumberTween
{
	public const float DEFAULT_SPEED = 5;
	public const float DEFAULT_MAXDURTIME = 1;

	public double _number;
	public struct Event
	{
		public double number;
		public object[] parms;
	}
	public delegate void Callback(Event tweenEvent);
	public Callback onUpdate;
	public Callback onComplete;

	Tweener _tweener;

	public Tweener tweener { get { return _tweener; } }

	/// <summary>
	/// 초기값 지정
	/// </summary>
	public NumberTween(double initNum)
	{
		_number = initNum;
	}

	/// <summary>
	/// 증가 애니메이션을 시작한다. 재호출 가능하며, 이때는 기존 증가중이던 값에 이어서 진행된다.
	/// </summary>
	/// <param name="numTo">최종값</param>
	/// <param name="userData">콜백으로 전달될 유저 데이터</param>
	public void StartTween(double numTo, params object[] userData)
	{
		StartTween(numTo, NumberTween.DEFAULT_SPEED, NumberTween.DEFAULT_MAXDURTIME, userData);
	}

	/// <summary>
	/// 증가 애니메이션을 시작한다. 재호출 가능하며, 이때는 기존 증가중이던 값에 이어서 진행된다.
	/// </summary>
	/// <param name="numTo">최종값</param>
	/// <param name="speed">초당 증가치</param>
	/// <param name="maxDurTime">증가연출 최대시간</param>
	/// <param name="userData">콜백으로 전달될 유저 데이터</param>
	public void StartTween(double numTo, float speed, float maxDurTime, params object[] userData)
	{
		if (_tweener != null)
			_tweener.Kill();

		float unitTime = (speed == 0) ? 0.001f : (1f / speed);
		float dTime = (float)Math.Min(maxDurTime, Math.Abs(numTo - _number) * unitTime);

		_tweener = HOTween.To(this, dTime, new TweenParms().Prop(@"_number", numTo).Ease(EaseType.Linear));

		_tweener.ApplyCallback(Holoville.HOTween.CallbackType.OnUpdate, delegate(TweenEvent te)
		{
			_OnTweenUpdate(te);
			
		}, userData);

		_tweener.ApplyCallback(Holoville.HOTween.CallbackType.OnComplete, delegate(TweenEvent te)
		{
			_OnTweenUpdate(te);
			_OnTweenComplete(te);
				
		}, userData);
	}

	void _OnTweenUpdate(TweenEvent te)
	{
		if (onUpdate != null)
		{
			Event e = new Event();
			e.number = _number;
			e.parms = te.parms;
			try
			{
				onUpdate(e);
			}
			catch (MissingReferenceException)
			{
				// Tween Update중에 GameObject가 소멸된 경우에 해당.
				_tweener.Kill();
			}
			catch (Exception ex)
			{
				FrDebug.Warning(ex.ToString());
			}
		}
	}
	void _OnTweenComplete(TweenEvent te)
	{
		if (onComplete != null)
		{
			Event e = new Event();
			e.number = _number;
			e.parms = te.parms;
			try
			{
				onComplete(e);
			}
			catch (MissingReferenceException)
			{
				// Tween Update중에 GameObject가 소멸된 경우에 해당.
			}
			catch (Exception ex)
			{
				FrDebug.Warning(ex.ToString());
			}
		}
	}

	/// <summary>
	/// NumberTween.StartTween()의 간편 static버전. 재시작할 필요가 없는 경우 사용하면 편리함.
	/// </summary>
	/// <param name="numFrom">초기값</param>
	/// <param name="numTo">최종값</param>
	/// <param name="userData">콜백으로 전달될 유저 데이터</param>
	/// <returns></returns>
	public static NumberTween Start(double numFrom, double numTo, params object[] userData)
	{
		return Start(numFrom, numTo, NumberTween.DEFAULT_SPEED, NumberTween.DEFAULT_MAXDURTIME, userData);
	}

	/// <summary>
	/// NumberTween.StartTween()의 간편 static버전. 재시작할 필요가 없는 경우 사용하면 편리함.
	/// </summary>
	/// <param name="numFrom">초기값</param>
	/// <param name="numTo">최종값</param>
	/// <param name="speed">초당 증가치</param>
	/// <param name="maxTime">증가연출 최대시간</param>
	/// <param name="userData">콜백으로 전달될 유저 데이터</param>
	/// <returns></returns>
	public static NumberTween Start(double numFrom, double numTo, float speed, float maxTime, params object[] userData)
	{
		NumberTween numTween = new NumberTween(numFrom);

		numTween.StartTween(numTo, speed, maxTime, userData);

		return numTween;
	}

	/// <summary>
	/// tweener를 잠시 멈춤  
	/// </summary>
	public void Pause()
    {
		if (_tweener != null)
        {
			HOTween.Pause(_tweener);
		}  
	}

	public void Restart()
	{
		if (_tweener != null)
		{
			HOTween.Restart(_tweener);
		}
	}
}

///// <summary>
///// 정수값 증가 Tween.
///// </summary>
//public class NumberTween
//{
//	public int _number;
//	Tweener _tweener;

//	public const float DEFAULT_SPEED = 5;
//	public const float DEFAULT_MAXDURTIME = 1;
	
//	/// <summary>
//	/// 초기값 지정
//	/// </summary>
//	public NumberTween(int initNum)
//	{
//		_number = initNum;
//	}

//	/// <summary>
//	/// 증가 애니메이션을 시작한다. 재호출 가능하며, 이때는 기존 증가중이던 값에 이어서 진행된다.
//	/// </summary>
//	/// <param name="numTo">최종값</param>
//	/// <param name="updateCb">값이 변경될 때마다의 호출 콜백</param>
//	public void StartTween(int numTo, System.Action<int> updateCb)
//	{
//		StartTween(numTo, DEFAULT_SPEED, DEFAULT_MAXDURTIME, updateCb);
//	}

//	/// <summary>
//	/// 증가 애니메이션을 시작한다. 재호출 가능하며, 이때는 기존 증가중이던 값에 이어서 진행된다.
//	/// </summary>
//	/// <param name="numTo">최종값</param>
//	/// <param name="speed">초당 증가치</param>
//	/// <param name="maxDurTime">증가연출 최대시간</param>
//	/// <param name="updateCb">값이 변경될 때마다의 호출 콜백</param>
//	public void StartTween(int numTo, float speed, float maxDurTime, System.Action<int> updateCb)
//	{
//		if (_tweener != null)
//			_tweener.Kill();

//		float unitTime = (speed == 0) ? 0.001f : (1f / speed);
//		float dTime = Mathf.Min(1.0f, Mathf.Abs(numTo - _number) * unitTime);
//		_tweener = HOTween.To(this, dTime, new TweenParms().Prop("_number", numTo).Ease(EaseType.Linear));
//		_tweener.ApplyCallback(Holoville.HOTween.CallbackType.OnUpdate, delegate()
//		{
//			updateCb(_number);
//		});
//	}

//	/// <summary>
//	/// NumberTween.StartTween()의 간편 static버전. 재시작할 필요가 없는 경우 사용하면 편리함.
//	/// </summary>
//	/// <param name="numFrom">초기값</param>
//	/// <param name="numTo">최종값</param>
//	/// <param name="updateCb">값이 변경될 때마다의 호출 콜백</param>
//	/// <returns></returns>
//	public static NumberTween Start(int numFrom, int numTo, System.Action<int> updateCb)
//	{
//		NumberTween numTween = new NumberTween(numFrom);
//		numTween.StartTween(numTo, updateCb);
//		return numTween;
//	}

//	/// <summary>
//	/// NumberTween.StartTween()의 간편 static버전. 재시작할 필요가 없는 경우 사용하면 편리함.
//	/// </summary>
//	/// <param name="numFrom">초기값</param>
//	/// <param name="numTo">최종값</param>
//	/// <param name="speed">초당 증가치</param>
//	/// <param name="maxDurTime">증가연출 최대시간</param>
//	/// <param name="updateCb">값이 변경될 때마다의 호출 콜백</param>
//	/// <returns></returns>
//	public static NumberTween Start(int numFrom, int numTo, float speed, float maxDurTime, System.Action<int> updateCb)
//	{
//		NumberTween numTween = new NumberTween(numFrom);
//		numTween.StartTween(numTo, speed, maxDurTime, updateCb);
//		return numTween;
//	}
//}
