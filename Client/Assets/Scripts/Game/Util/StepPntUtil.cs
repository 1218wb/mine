using UnityEngine;
using System.Collections;
using System;

public static class TimeStepPntUtil
{
#if TEMP
    /// <summary>
    /// 시간 증가형 last pnt값과 last time값을 TimeStep범위안으로 정규화한다.
    /// </summary>
    public static void Normalize(this IntTimed source, int maxVal, long timeStep, long currTime = 0)
	{
		long timeToNextPnt, timeToMaxPnt;
		if (currTime == 0)
			currTime = ClockManager.utcNow.Ticks;
		IntTimed newStepPnt = NormalizeStepPnt(source, maxVal, timeStep, currTime, out timeToNextPnt, out timeToMaxPnt);
		source.now = newStepPnt.now;
		source.lastUpdateTime = newStepPnt.lastUpdateTime;
	}

	/// <summary>
	/// 시간 증가형 last pnt값과 last time값을 TimeStep범위안으로 정규화한다.
	/// </summary>
	public static void Normalize(this IntTimed source, int maxVal, long timeStep, out long timeToNextPnt, out long timeToMaxPnt, long currTime = 0)
	{
		if (currTime == 0)
			currTime = ClockManager.utcNow.Ticks;
		IntTimed newStepPnt = NormalizeStepPnt(source, maxVal, timeStep, currTime, out timeToNextPnt, out timeToMaxPnt);
		source.now = newStepPnt.now;
		source.lastUpdateTime = newStepPnt.lastUpdateTime;
	}

	/// <summary>
	/// 시간 증가형 last pnt값과 last time값을 TimeStep범위안으로 정규화한다.
	/// </summary>
	public static IntTimed GetNormalized(this IntTimed source, int maxVal, long timeStep, long currTime = 0)
	{
		long timeToNextPnt, timeToMaxPnt;
		if (currTime == 0)
			currTime = ServerClock.ContentTime.Ticks;
		return NormalizeStepPnt(source, maxVal, timeStep, currTime, out timeToNextPnt, out timeToMaxPnt);
	}

	/// <summary>
	/// 시간 증가형 last pnt값과 last time값을 TimeStep범위안으로 정규화한다.
	/// </summary>
	public static IntTimed GetNormalized(this IntTimed source, int maxVal, long timeStep, out long timeToNextPnt, out long timeToMaxPnt, long currTime = 0)
	{
		if (currTime == 0)
			currTime = ServerClock.ContentTime.Ticks;
		return NormalizeStepPnt(source, maxVal, timeStep, currTime, out timeToNextPnt, out timeToMaxPnt);
	}

	/// <summary>
	/// 시간 증가형 last pnt값과 last time값을 TimeStep범위안으로 정규화한다.
	/// </summary>
	public static long GetTimeLeftToNext(this IntTimed source, int maxVal, long timeStep, long currTime = 0)
	{
		long timeToNextPnt, timeToMaxPnt;
		if (currTime == 0)
			currTime = ServerClock.ContentTime.Ticks;
		NormalizeStepPnt(source, maxVal, timeStep, currTime, out timeToNextPnt, out timeToMaxPnt);
		return timeToNextPnt;
	}

	/// <summary>
	/// StepPnt를 주어진 시각으로 정규화한다.
	/// </summary>
	/// <param name="timeLeftToNext">다음 포인트 증가까지 남은 시간</param>
	/// <param name="timeLeftToMax">최대 포인트까지 남은 시간</param>
	public static IntTimed NormalizeStepPnt(IntTimed stepPnt, int maxValue, long timeStep, long currTime, out long timeLeftToNext, out long timeLeftToMax)
	{
		IntTimed ret = new IntTimed();
		NormalizeTimeStepPnt(stepPnt.now, stepPnt.lastUpdateTime, maxValue, timeStep, currTime, out ret.now, out ret.lastUpdateTime, out timeLeftToNext, out timeLeftToMax);
		return ret;
	}

	/// <summary>
	/// 시간 증가형 last pnt값과 last time값을 TimeStep범위안으로 정규화한다.
	/// </summary>
	/// <param name="retTimeLeftToNext">다음 포인트 증가까지 남은 시간</param>
	/// <param name="retTimeLeftToMax">최대 포인트까지 남은 시간</param>
	public static void NormalizeTimeStepPnt(int lastPnt, long lastTime, int maxValue, long timeStep, long currTime, out int retNewPnt, out long retNewTime, out long retTimeLeftToNext, out long retTimeLeftToMax)
	{
		if (timeStep == 0)
		{
			retNewPnt = lastPnt;
			retNewTime = lastTime;
			retTimeLeftToNext = 0;
			retTimeLeftToMax = 0;
			return;
		}
		// currValue가 지정되고 난 후 흐른 시간
		long timePast = Math.Max(0L, currTime - lastTime);
		// currValue ~ maxValue까지의 원래 걸리는 시간
		long timeToMax = (maxValue - lastPnt) * timeStep;

		if (timePast >= timeToMax) // 값이 최대치를 넘어가는 경우
		{
			retNewPnt = maxValue;
			retNewTime = currTime;
			retTimeLeftToNext = 0;
			retTimeLeftToMax = 0;
		}
		else
		{
			// 증가될 포인트
			int inc = (int)(timePast / timeStep);
			// 최종값 계산
			int newValue = Math.Min(maxValue, lastPnt + inc);
			// 남은 시간
			retTimeLeftToMax = timeToMax - timePast;
			if (newValue == maxValue)
				retTimeLeftToNext = 0;
			else
				retTimeLeftToNext = retTimeLeftToMax % timeStep;


			long newRefTime = currTime - (timePast % timeStep);

			retNewPnt = newValue;
			retNewTime = newRefTime;
		}
	}

	/// <summary>
	/// 시간 증가형 last pnt값과 last time값을 현재시간을 기준으로 재계산한다.
	/// </summary>
	/// <param name="retTimeLeftToNext">다음 포인트 증가까지 남은 시간</param>
	/// <param name="retTimeLeftToMax">최대 포인트까지 남은 시간</param>
	public static void NormalizeTimeStepPntWithFloat(float lastPnt, long lastTime, float maxValue, float timeStep, long currTime, out float retNewPnt, out long retNewTime, out long retTimeLeftToNext, out long retTimeLeftToMax)
	{
		if (timeStep == 0)
		{
			retNewPnt = lastPnt;
			retNewTime = lastTime;
			retTimeLeftToNext = 0;
			retTimeLeftToMax = 0;
			return;
		}
		// currValue가 지정되고 난 후 흐른 시간
		long timePast = Math.Max(0L, currTime - lastTime);
		// currValue ~ maxValue까지의 원래 걸리는 시간
		long timeToMax = (long)((maxValue - lastPnt) * timeStep);

		if (timePast >= timeToMax) // 값이 최대치를 넘어가는 경우
		{
			retNewPnt = maxValue;
			retNewTime = currTime;
			retTimeLeftToNext = 0;
			retTimeLeftToMax = 0;
		}
		else
		{
			// 증가될 포인트
			float inc = (float)timePast / timeStep;
			// 최종값 계산
			float newValue = Mathf.Min(maxValue, lastPnt + inc);
			// 최대값까지 남은 시간
			retTimeLeftToMax = timeToMax - timePast;
			// 다음값까지 남은 시간
			if (newValue == maxValue)
				retTimeLeftToNext = 0;
			else
				retTimeLeftToNext = (long)((float)retTimeLeftToMax % timeStep);


			long newRefTime = currTime - (long)((float)timePast % timeStep);

			retNewPnt = newValue;
			retNewTime = newRefTime;
		}
	}
}


public static class IntTimedExUtil
{
	/// <summary>
	/// 시간 증가형 last pnt값과 last time값을 TimeStep범위안으로 정규화한다.
	/// </summary>
	public static void Normalize(this IntTimedEx source)
	{
		long timeToNextPnt;
		long timeToMaxPnt;
		long currTime = ClockManager.utcNow.Ticks;
		int newPnt;
		long newLastTime;
		TimeStepPntUtil.NormalizeTimeStepPnt(source.lastPnt, source.lastTime, source.maxPnt, source.timeStep, currTime, out newPnt, out newLastTime, out timeToNextPnt, out timeToMaxPnt);
		source.lastPnt = newPnt;
		source.lastTime = newLastTime;
	}

	/// <summary>
	/// 시간 증가형 last pnt값과 last time값을 TimeStep범위안으로 정규화한다.
	/// </summary>
	public static void Normalize(this IntTimedEx source, out long timeToNextPnt, out long timeToMaxPnt, long currTime = 0)
	{
		if (currTime == 0)
			currTime = ClockManager.utcNow.Ticks;
		int newPnt;
		long newLastTime;
		TimeStepPntUtil.NormalizeTimeStepPnt(source.lastPnt, source.lastTime, source.maxPnt, source.timeStep, currTime, out newPnt, out newLastTime, out timeToNextPnt, out timeToMaxPnt);
		source.lastPnt = newPnt;
		source.lastTime = newLastTime;
	}

	/// <summary>
	/// 시간 증가형 last pnt값과 last time값을 TimeStep범위안으로 정규화한다.
	/// </summary>
	public static IntTimedEx GetNormalized(this IntTimedEx source)
	{
		IntTimedEx ret = new IntTimedEx();
		ret.timeStep = source.timeStep;
		ret.maxPnt = source.maxPnt;

		long timeToNextPnt;
		long timeToMaxPnt;
		long currTime = ClockManager.utcNow.Ticks;

		int newPnt;
		long newLastTime;
		TimeStepPntUtil.NormalizeTimeStepPnt(source.lastPnt, source.lastTime, source.maxPnt, source.timeStep, currTime, out newPnt, out newLastTime, out timeToNextPnt, out timeToMaxPnt);
		ret.lastPnt = newPnt;
		ret.lastTime = newLastTime;
		return ret;
	}

	/// <summary>
	/// 시간 증가형 last pnt값과 last time값을 TimeStep범위안으로 정규화한다.
	/// </summary>
	public static IntTimedEx GetNormalized(this IntTimedEx source, out long timeToNextPnt, out long timeToMaxPnt, long currTime = 0)
	{
		IntTimedEx ret = new IntTimedEx();
		ret.timeStep = source.timeStep;
		ret.maxPnt = source.maxPnt;

		if (currTime == 0)
			currTime = ClockManager.utcNow.Ticks;

		int newPnt;
		long newLastTime;
		TimeStepPntUtil.NormalizeTimeStepPnt(source.lastPnt, source.lastTime, source.maxPnt, source.timeStep, currTime, out newPnt, out newLastTime, out timeToNextPnt, out timeToMaxPnt);
		ret.lastPnt = newPnt;
		ret.lastTime = newLastTime;
		return ret;
	}

#endif   
}