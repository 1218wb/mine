using UnityEngine;
using System.Collections;
using System;

public class TimeUtil
{
	public static long FloorToHour(long timestamp)
	{
		return timestamp - (timestamp % DateUtil.HourInMillisec);
	}

	public static bool IsInTime(long curTicks, long fromTicks, long toTicks)
	{
		return fromTicks <= curTicks && curTicks < toTicks;
	}
}