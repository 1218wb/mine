using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;

// 서버와 동기화된 시간 기준으로 여러 시간관련 값을 제공.
// ClockManager에 의해 관리된다.
//
public static class ServerClock
{
	// 서버와 동기화되고 있는 utc.
	public static DateTime Utc;

	// 서버존의 로컬시각. 한국서버는 Utc + 9h
	public static DateTime Time;

	// 5시 리셋되는 컨텐츠용 서버시간. serverTime보다 -5h만큼 뒤쳐져 있다.
	public static DateTime ContentTime;

	public static TimeSpan UtcOffset;

	// ContentTime의 dayOfYear값.
	public static int ContentTimeDayNo { get { return ContentTime.DayOfYear; } }

	static ServerClock()
	{
		// 디폴트 설정. 이후로는 ClockManager에 의해 매 프레임 갱신됨.
		Utc = DateTime.UtcNow;

		UtcOffset = DateUtil.deviceUtcOffset;
		Time = DateTime.Now;
		ContentTime = Time - new TimeSpan(5, 0, 0);
	}
}

// 서버와 동기화된 시간 기준으로 Device시각을 제공.
// ClockManager에 의해 관리된다.
//
public static class DeviceClock
{
	// 디바이스(클라이언트) 로컬시각. 한국은 Utc + 9h
	public static DateTime Time;

	// 디바이스에서 측정한 UtcOffset
	public static TimeSpan UtcOffset;

	// 5시 리셋되는 컨텐츠용 클라시간. ClientTime보다 -5h만큼 뒤쳐져 있다.
	public static DateTime ContentTime;

	static DeviceClock()
	{
		// 디폴트 설정. 이후로는 ClockManager에 의해 매 프레임 갱신됨.
		UtcOffset = DateUtil.deviceUtcOffset;
		Time = DateTime.Now;
	}
}
