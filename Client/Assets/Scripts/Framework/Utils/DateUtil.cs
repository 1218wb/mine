#define NO_CHECK_LOCALIZE // localize helper툴의 '로컬라이즈 안된 텍스트가 검색'에서 제외시킨다.
using UnityEngine;
using System;
using System.Collections;

public static class DateUtil
{
	public static readonly DateTime _epochTimeUtc = new DateTime(1970, 1, 1, 0, 0, 0, 0, DateTimeKind.Utc);

	public const long DayInMillisec = 1000 * 60 * 60 * 24;
	public const long HourInMillisec = 1000 * 60 * 60;
	public const long MinuteInMillisec = 1000 * 60;

	static DateUtil()
	{
	}

	/// <summary>
	/// 리셋시각 기준으로 'DaySequence'값을 구한다. 이값은 [refHour, refMin]기점으로 24시간마다 1씩 커지는 값이다.
	/// resetHourMin의 범위는 0시 00분 ~ 23시 59분
	/// </summary>
	public static int GetDaySequenceForRenewTime(long timestamp, int renewHour, int renewMin)
	{
		DateTime localDateTime = DateUtil.UtcTickToServerDateTime(timestamp - renewHour * System.TimeSpan.TicksPerHour - renewMin * System.TimeSpan.TicksPerMinute);
		return localDateTime.Year * 1000 + localDateTime.DayOfYear;
	}

	/// <summary>
	/// 클라이언트 디바이스에서 측정된 utc를 unix time stamp값(msec)으로 리턴. 디바이스 시간은 cheating 위험이 있어서 온라인에서는 사용하면 안된다.
	/// </summary>
	public static DateTime GetDeviceTimeForOffline()
	{
		return DateTime.UtcNow;
	}

	public static DateTime TimestampToLocalDateTimeForOffline(long timestamp)
	{
		return new DateTime(timestamp).ToLocalTime();
	}

	public static long LocalDateTimeToTimestampForOffline(DateTime localDateTime)
	{
		DateTime utc = TimeZone.CurrentTimeZone.ToUniversalTime(localDateTime);
		return utc.Ticks;
	}

	public static DateTime ParseDateTime(string text)
	{
		return DateTime.Parse(text);
	}

	static TimeSpan _deviceUtcOffsetSpan = TimeZone.CurrentTimeZone.GetUtcOffset(System.DateTime.Now);

	/// <summary>
	/// 디바이스에 설정된 TimeZone의 UtcOffset. 다른말로는 클라이언트의 UtcOffset (예: 한국은 +9h)
	/// </summary>
	public static int deviceUtcOffsetHour
	{
		get { return (int)_deviceUtcOffsetSpan.TotalHours; }
	}

	/// <summary>
	/// 디바이스에 설정된 TimeZone의 UtcOffset. 다른말로는 클라이언트의 UtcOffset (예: 한국은 +9h)
	/// </summary>
	public static TimeSpan deviceUtcOffset
	{
		get
		{
			return _deviceUtcOffsetSpan;
		}
	}


	//  utc 시간을 서버TimeZone의 datetime으로 변환
	public static DateTime UtcTickToServerDateTime(long utcTick)
	{
		DateTime utc = new DateTime(utcTick) + ClockManager.serverUtcOffset;
		return utc;
	}
	
	// 누적 시간를 H:MM:SS 형식 문자열로 변환한다. 1시간 밑으로는 MM:SS형식으로 줄여 변환한다.
	public static string FormatTimeAccum_HMMSS(long ticks, bool useShotFormat = true)
	{
		ticks += System.TimeSpan.TicksPerSecond;
		if (ticks < TimeSpan.TicksPerHour && useShotFormat)
		{
			return string.Format("{0}:{1:00}",
				ticks / TimeSpan.TicksPerMinute,
				(ticks % TimeSpan.TicksPerMinute) / TimeSpan.TicksPerSecond);
		}
		else
		{
			return string.Format("{0}:{1:00}:{2:00}",
				ticks / TimeSpan.TicksPerHour,
				(ticks % TimeSpan.TicksPerHour) / TimeSpan.TicksPerMinute,
				(ticks % TimeSpan.TicksPerMinute) / TimeSpan.TicksPerSecond);
		}
	}

	// 남은 시간(분)을 H:MM 형식 문자열로 변환한다.
	public static string FormatTimeLeft_HMM(long ticksLeft)
	{
		ticksLeft += System.TimeSpan.TicksPerMinute - 1; // 남은 시간을 분단위로 표시하는 경우 1분를 더해야 정상적으로 인지된다(그렇지 않으면 59초 밑으로는 0분으로 내림 표시되므로)
		return string.Format("{0}:{1:00}",
			ticksLeft / TimeSpan.TicksPerHour,
			(ticksLeft % TimeSpan.TicksPerHour) / TimeSpan.TicksPerMinute);
	}

	// 남은 시간(초)를 H:MM:SS 형식 문자열로 변환한다. 1시간 밑으로는 MM:SS형식으로 줄여 변환한다.
	public static string FormatTimeLeft_HMMSS(long ticks, bool useShotFormat = true)
	{
		ticks += System.TimeSpan.TicksPerSecond - 1; // 남은 시간을 초단위로 표시하는 경우 1초를 더해야 정상적으로 인지된다(0.99초 밑으로는 0초로 내림 표시되므로)
		if (ticks < 0)
			ticks = 0;

		if (ticks < TimeSpan.TicksPerHour && useShotFormat)
		{
			return string.Format("{0}:{1:00}",
				ticks / TimeSpan.TicksPerMinute,
				(ticks % TimeSpan.TicksPerMinute) / TimeSpan.TicksPerSecond);
		}
		else
		{
			return string.Format("{0}:{1:00}:{2:00}",
				ticks / TimeSpan.TicksPerHour,
				(ticks % TimeSpan.TicksPerHour) / TimeSpan.TicksPerMinute,
				(ticks % TimeSpan.TicksPerMinute) / TimeSpan.TicksPerSecond);
		}
	}

	// 남은 시간(초)를 HH:MM:SS 형식 문자열로 변환한다. 1시간 밑으로는 MM:SS형식으로 줄여 변환한다.
	public static string FormatTimeLeft_HHMMSS(long ticks, bool useShotFormat = true)
	{
		ticks += System.TimeSpan.TicksPerSecond - 1; // 남은 시간을 초단위로 표시하는 경우 1초를 더해야 정상적으로 인지된다(0.99초 밑으로는 0초로 내림 표시되므로)
		if (ticks < TimeSpan.TicksPerHour && useShotFormat)
		{
			return string.Format("{0}:{1:00}", 
				ticks / TimeSpan.TicksPerMinute,
				(ticks % TimeSpan.TicksPerMinute) / TimeSpan.TicksPerSecond);
		}
		else
		{
			return string.Format("{0}:{1:00}:{2:00}",
				ticks / TimeSpan.TicksPerHour,
				(ticks % TimeSpan.TicksPerHour) / TimeSpan.TicksPerMinute,
				(ticks % TimeSpan.TicksPerMinute) / TimeSpan.TicksPerSecond);
		}
	}

	// 남은 시간를 스케일에 따라 DD:HH -> HH:MM -> MM:SS 형식으로 단계적으로 표시한다.
	public static string FormatTimeLeft_Smart(long ticks)
	{
		ticks += System.TimeSpan.TicksPerSecond - 1; // 남은 시간을 초단위로 표시하는 경우 1초를 더해야 정상적으로 인지된다(0.99초 밑으로는 0초로 내림 표시되므로)
		if (ticks < TimeSpan.TicksPerHour)
		{
			return string.Format(I18N.Translate(LC.TIMESPAN_MINUTES_AND_SECONDS),
				ticks / TimeSpan.TicksPerMinute,
				(ticks % TimeSpan.TicksPerMinute) / TimeSpan.TicksPerSecond);
		}
		else if(ticks < TimeSpan.TicksPerDay)
		{
			return string.Format(I18N.Translate(LC.TIMESPAN_HOURS_AND_MINUTES),
				ticks / TimeSpan.TicksPerHour,
				(ticks % TimeSpan.TicksPerHour) / TimeSpan.TicksPerMinute);
		}
		else
		{
			return string.Format(I18N.Translate(LC.TIMESPAN_DAYS_AND_HOURS),
				ticks / TimeSpan.TicksPerDay,
				(ticks % TimeSpan.TicksPerDay) / TimeSpan.TicksPerHour);
		}
	}

	//public static string FormatTime_HMMSS(long ticks)
	//{
	//	return FormatTime_HMMSS(ticks);
	//}
	//public static string FormatTime_HMMSS(DateTime dateTime)
	//{
	//	return string.Format("{0}:{1:00}:{2:00}", dateTime.Hour, dateTime.Minute, dateTime.Second);
	//}
	public static string FormatTime_HHMMSS(DateTime dateTime)
	{
		return string.Format("{0:00}:{1:00}:{2:00}", dateTime.Hour, dateTime.Minute, dateTime.Second);
	}

	public static string FormatTime_HHMMSS(long ticks)
	{
		DateTime time = new DateTime(ticks);
		return string.Format("{0:00}:{1:00}:{2:00}", time.Hour, time.Minute, time.Second);
	}
	public static string FormatTime_YYYYMMDD_HMMSS(DateTime dateTime)
	{
		return string.Format("{0}/{1:00}/{2:00} {3}:{4:00}:{5:00}", dateTime.Year, dateTime.Month, dateTime.Day, dateTime.Hour, dateTime.Minute, dateTime.Second);
	}

	public static string FormatTime_HHMM(long ticks)
	{
		return FormatTime_HHMM(new DateTime(ticks));
	}
	public static string FormatTime_HHMM(DateTime dateTime)
	{
		return string.Format("{0:00}:{1:00}", dateTime.Hour, dateTime.Minute);
	}

	// 툴에서 사용할 분:초:밀리초 형식
	/**public static string FormatTime_MMSSmmm(long timestamp)
	{
		DateTime localTime = ClockManager.UtcToLocalTime(timestamp);
		return string.Format("{0:00}:{1:00}:{2:000}", localTime.Minute, localTime.Second, localTime.Millisecond);
	}**/

	public static string ToDaysAgoString(System.TimeSpan ts)
	{
		int days = (int)ts.TotalDays;
		if (days < 1)
			return I18N.Translate("TODAY");
		if (days < 2)
			return I18N.Translate("YESTERDAY");
		return string.Format(I18N.Translate("N_DAYS_AGO"), days);

	}
	public static string TimeAgoToString(System.TimeSpan ts)
	{
		if (ts.Days > 0)
		{
			return string.Format(I18N.Translate("{0} 일전"), ts.Days);
		}
		else if (ts.Hours > 0)
		{
			return string.Format(I18N.Translate("{0} 시간전"), ts.Hours);
		}
		else if (ts.Minutes > 0)
		{
			return string.Format(I18N.Translate("{0} 분전"), ts.Minutes);
		}
		return string.Format(I18N.Translate("{0} 초전"), ts.Seconds);
	}


    public static CronDayofWeek DatimeDayofWeekConvertCronDayofWeek(DayOfWeek dayofWeek)
    {
        switch (dayofWeek)
        {
            case DayOfWeek.Monday:
                return CronDayofWeek.Monday;
            case DayOfWeek.Tuesday:
                return CronDayofWeek.Tuesday;
            case DayOfWeek.Wednesday:
                return CronDayofWeek.Wednesday;
            case DayOfWeek.Thursday:
                return CronDayofWeek.Thursday;
            case DayOfWeek.Friday:
                return CronDayofWeek.Friday;
            case DayOfWeek.Saturday:
                return CronDayofWeek.Saturday;
            case DayOfWeek.Sunday:
                return CronDayofWeek.Sunday;
            default:
                return CronDayofWeek.Invaid;
        }
    }
	
	///// <summary>
	///// 대상 ClockTime이 두 ClockTime범위안에 드는지 테스트한다.
	///// 예) target이 1:00이고, from,to가 -1:00, 2:00이면 참을 리턴.
	///// </summary>
	///// <param name="target">ClockTime(하루내에서의 시각)</param>
	//public static TimeRangeTestResult TestClockTimeRange(TimeSpan val, TimeSpan from, TimeSpan to)
	//{
	//	// 0~24시 이내값으로 조정
	//	val = NormalizeClockTime(val);
	//	from = NormalizeClockTime(from);
	//	to = NormalizeClockTime(to);

	//	if (from <= to)
	//	{
	//		// val이 from, to 사이에 있으면 된다.
	//		if (val < from)
	//			return TimeRangeTestResult.Before;
	//		else if (val > to)
	//			return TimeRangeTestResult.After;
	//		else
	//			return TimeRangeTestResult.InRange;
	//	}
	//	else // from > to, 즉, 23시부터 (다음날)1시까지
	//	{
	//		if (from <= val || val <= to)
	//			return TimeRangeTestResult.InRange;
	//		else if (val < from)
	//			return TimeRangeTestResult.Before;
	//		else // (val > to)
	//			return TimeRangeTestResult.After;
	//	}
	//	return false;
	//}

	//static readonly TimeSpan _24oclockTimeSpan = new TimeSpan(24, 0, 0);

	///// <summary>
	///// ClockTime을 0~24시간 이내값으로 재계산한다.
	///// </summary>
	///// <param name="t"></param>
	///// <returns></returns>
	//public static TimeSpan NormalizeClockTime(TimeSpan t)
	//{
	//	if (t.Ticks < 0) // -00:00:01인 경우는 23:59:59가 된다. Day 스케일은 떼어버린다.
	//		return _24oclockTimeSpan + new TimeSpan(0, t.Hours, t.Minutes, t.Seconds, t.Milliseconds);
	//	else if (t.Days >= 1)
	//		return new TimeSpan(0, t.Hours, t.Minutes, t.Seconds, t.Milliseconds);
	//	else
	//		return t;
	//}
}


public enum CronDayofWeek : int
{
    Invaid = -1,
    Monday = 0,
    Tuesday = 1,
    Wednesday = 2,
    Thursday = 3,
    Friday = 4,
    Saturday = 5,
    Sunday = 6,

}