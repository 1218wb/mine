using UnityEngine;
using System.Collections;
using System;

// 서버와 동기화된 시간을 관리한다.
public class ClockManager : MonoBehaviour
{
	public static ClockManager Instance;

	// 서버와 동기화되고 있는 utc.
	public static DateTime utcNow { get; private set; }

	// 서버존의 로컬시각. 한국서버는 utcNow + 9h
	public static DateTime serverLocalTime { get; private set; }

	// 디바이스(클라이언트) 로컬시각. 한국은 utcNow + 9h
	public static DateTime clientLocalTime { get; private set; }

	public static TimeSpan serverUtcOffset { get; private set; }

	// 서버로부터 마지막으로 받았던 utc값
	static DateTime _recvUtc = DateTime.UtcNow;

	// 로그인시 서버로부터 받은 utcOffset
	static TimeSpan _recvUtcOffset = new TimeSpan(9, 0,0);

	long _activatingTime = 0; // 활성 시간 (앱이 활성화되어 있는 시간을 누적한 msec. 백그라운드에서 실행중일때 누적되지 않는다)
	DateTime _lastCheckedServerTimeForActivatingTime = new DateTime();
	bool _enableAccumActivatingTime = true;

	// 서버로부터 utc를 받았을 때의 시스템Tick
	long _sysTickAtUtcRecv = 0;
	//--bool _hasGotServerTime = false;


#if UNITY_EDITOR
	public DateTime _debugCurrServerTime; // 인스펙터에서 관찰 용도.
	public string _debugCurrServerTimeDesc; // 인스펙터에서 관찰 용도.
#endif

	// 정복전 스케쥴러의 UTC Offset 항상 +9 (글로벌 단일이기 때문에 한국시간 기준으로 함).
	public static readonly TimeSpan gwarUtcOffset = new TimeSpan(9, 0, 0);

	

	// 서버존의 utcOffset (예: 한국은 +9h)
	public static int serverUtcOffsetHour { get { return (int)serverUtcOffset.TotalHours; } }

	// 서버존의 utcOffset (예: 한국은 +9h)
	public static long serverUtcOffsetMsec { get { return (long)serverUtcOffset.TotalMilliseconds; } }

	// 클라이언트 타임존과 서버 타임존간의 utcOffset 차이. (예: 한국에서 중국서버로 접속시 +1h)
	public long c2sOffsetTimeMsec { get { return (long)(DateUtil.deviceUtcOffset - serverUtcOffset).TotalMilliseconds; } }

	/// <summary>
	/// 클라이언트 타임존과 서버 타임존간의 utcOffset 차이. (예: 한국에서 중국서버로 접속시 +1h)
	/// </summary>
	public TimeSpan c2sOffsetTimeSpan { get { return new TimeSpan(TimeSpan.TicksPerMillisecond * c2sOffsetTimeMsec); } }

	/// <summary>
	/// 앱이 활성화되어 있는 시간을 누적한 Tick. (백그라운드에서 실행중일때 누적되지 않는다)
	/// </summary>
	public long activatingTime { get { return _activatingTime; } }

	/// <summary>
	/// 컨텐츠별 리셋 시각 기준에 의한 dayNo을 계산한다. (dayNo는 unix epochTime으로부터 지난 일 수)
	/// 오리지널 dayNo대신 리셋 시각만큼 지연시간 시간으로 dayNo를 구한다.
	/// </summary>
	/// <param name="resetHour">해당 컨텐츠의 리셋 시각</param>
	/// <returns>dayNo</returns>
	public int GetDayNo(int resetHour)
	{
		DateTime serverTime = UtcToServerLocalTime(utcNow) - new TimeSpan(resetHour, 0, 0);
		return serverTime.DayOfYear;
		/*
		long ticks = 0;
		if(Application.isEditor)
			ticks = DateTime.UtcNow.Ticks + (_savedServerUtcOffset - new TimeSpan(resetHour, 0, 0)).Ticks;
		else
			ticks = _currServerTime.Ticks + (_savedServerUtcOffset - new TimeSpan(resetHour, 0, 0)).Ticks;
		return (int)(ticks / System.TimeSpan.TicksPerDay);
		*/
	}

	/// <summary>
	/// GetDayNo()가 현지시간대 기준을 사용하는데 반하여, GetDayNo_WithKor는 한국시간대 기준으로 계산한다.
	/// 현재 정복전에서만 쓰인다.
	/// </summary>
	public int GetDayNo_WithKor(int resetHour)
	{
		long ticks = 0;
		if (Application.isEditor)
			ticks = DateTime.UtcNow.Ticks + new TimeSpan(9-resetHour, 0, 0).Ticks;
		else
			ticks = utcNow.Ticks + new TimeSpan(9-resetHour, 0, 0).Ticks;
		return (int)(ticks / System.TimeSpan.TicksPerDay);
	}

	void Awake()
	{
		Instance = this;

		_recvUtc = DateTime.UtcNow;

		//CHECK: 서버에서 받기전엔 한국시간으로 가정
		_recvUtcOffset = new TimeSpan(9, 0, 0);

		utcNow = _recvUtc;

		_sysTickAtUtcRecv = System.Environment.TickCount & Int32.MaxValue;

		MainFrame.OnMainFrameFacilityCreated(MainFrameFacilityFlags.ClockMgr);
	}

	void OnDestroy()
	{
		Instance = null;
	}

	public void ResetContent()
	{
	}

	public void SetUtc(DateTime utc, bool isFirstSetting = false)
	{
		// 받은 서버시각을 저장한다.
		_recvUtc = utc;
		_lastCheckedServerTimeForActivatingTime = _recvUtc;

		_sysTickAtUtcRecv = System.Environment.TickCount & Int32.MaxValue;
		//--_hasGotServerTime = true;
		UpdateClock();
	}

	public void InitServerUtcOffset(TimeSpan span)
	{
		_recvUtcOffset = span;
		ServerClock.UtcOffset = span;
	}

	// ticks(UTC기준)를 서버시각으로 변환
	public static DateTime UtcToServerLocalTime(long ticks)
	{
		DateTime utc = new DateTime(ticks);
		return utc + _recvUtcOffset;
	}

	// UTC Ticks를 서버시각으로 변환
	public static DateTime UtcToServerLocalTime(DateTime utc)
	{
		return utc + _recvUtcOffset;
	}

	// UTC를 현지시각으로 변환
	public static DateTime UtcToLocalTime(long utcTicks, long utcOffsetTick = -1)
	{
		return UtcToLocalTime(new DateTime(utcTicks), utcOffsetTick);
	}

	// ticks(UTC기준)를 현지시각으로 변환
	public static DateTime UtcToLocalTime(DateTime utc, long utcOffsetTick = -1)
	{
		TimeSpan utcOffsetSpan = (utcOffsetTick == -1) ? DateUtil.deviceUtcOffset : new TimeSpan(utcOffsetTick);

		return utc + utcOffsetSpan;
	}

	/// <summary>
	/// 현지시각을 UTC ticks로 변환
	/// </summary>
	/// <param name="localDateTime"></param>
	/// <returns></returns>
	public static long LocalDateTimeToUtcTick(DateTime localDateTime)
	{
		return (localDateTime - _recvUtcOffset).Ticks;
	}

	public void UpdateClock()
	{
		if (GameLogicInternal.GameLogic.Instance != null)
		{
			//if (FrontInfo.onlineMode == OnlineMode.Online)
			{
				int prevAttentionDayNo = ServerClock.Time.DayOfYear;
				int prevContentDayNo = ServerClock.ContentTime.DayOfYear;

				// 현재 서버시각 = 저장된server시각 + 흐른시간
				long currSysTick = System.Environment.TickCount & Int32.MaxValue;

				if (currSysTick < _sysTickAtUtcRecv) // Tick이 32bit를 넘어서서 다시 0부터 시작되는 경우 
				{
					long milliSec = (currSysTick + Int32.MaxValue) - _sysTickAtUtcRecv;
					_recvUtc += new TimeSpan(milliSec * TimeSpan.TicksPerMillisecond);
					_sysTickAtUtcRecv = currSysTick;
				}

				utcNow = _recvUtc + new TimeSpan((currSysTick - _sysTickAtUtcRecv) * TimeSpan.TicksPerMillisecond);
				
				serverLocalTime = utcNow + _recvUtcOffset;
				clientLocalTime = utcNow + DateUtil.deviceUtcOffset;

				ServerClock.Time = serverLocalTime;
				DeviceClock.Time = clientLocalTime;

				ServerClock.ContentTime = serverLocalTime - new TimeSpan(5, 0, 0);
				DeviceClock.ContentTime = clientLocalTime - new TimeSpan(5, 0, 0);

				// 새벽 5시 리셋
				if (prevContentDayNo != ServerClock.ContentTime.DayOfYear)
					GameEvents.onContentResetTime();

				// 자정 리셋
				if (prevAttentionDayNo != ServerClock.Time.DayOfYear)
					GameEvents.onAttentionResetTime();
			}
			//else
			//{
			//	// Offline용
			//	utcNow = DateUtil.GetDeviceTimeForOffline();
			//}
		}

		_UpdateActivatingTime();
		
		

#if UNITY_EDITOR
		_debugCurrServerTime = utcNow;
		_debugCurrServerTimeDesc = ClockManager.UtcToLocalTime(utcNow).ToLongTimeString();
#endif
	}

	// 활성 시간 갱신
	void _UpdateActivatingTime()
	{
		if (_enableAccumActivatingTime)
		{
			long deltaTicks = (utcNow - _lastCheckedServerTimeForActivatingTime).Ticks;
			if (0 <= deltaTicks && deltaTicks <= 10 * TimeSpan.TicksPerSecond) // 10초이상 차이 나는 경우는 online/offline전환시 또는 서버시각을 다시 받아올때 등
				_activatingTime += deltaTicks;
		}
		_lastCheckedServerTimeForActivatingTime = utcNow;
	}

	//--bool isDoingTimeSync = false;

	public void DoTimeSync(CallbackType onComplete = null)
	{
//		if (!_hasGotServerTime)
//			return;

//		UpdateClock();
//		long serverLocalTime = ClockManager.utcNow.Ticks;
//		long deviceLocalTime = DateUtil.GetDeviceTimeForOffline().Ticks;

//		// 5초이상 차이나면 서버에서 시각을 다시 받아온다.
//		long diff = serverLocalTime - deviceLocalTime;

//#if UNITY_EDITOR
//		if (new PrefBool("Editor.forceTimeSync").value)
//			diff = 10 * System.TimeSpan.TicksPerSecond;
//#endif

//		if (Math.Abs(diff) < 5 * System.TimeSpan.TicksPerSecond)
//		{
//			FrDebug.Log("No Need Sync Time(diff: " + (float)diff*0.001f + ")");
//			if (onComplete != null)
//				onComplete();
//		}
//		else
//		{
//			//--isDoingTimeSync = true;

//			FrDebug.Log("SendRequest for TimeSync(diff: " + (float)diff * 0.001f + ")");

//			NetCheckClock net = new NetCheckClock();
//			net.DoRequest(delegate()
//			{
//				FrDebug.Log("TimeSync OK.");
//				SetUtc(new DateTime(net.result.time));
//				//--isDoingTimeSync = false;
//				if (onComplete != null)
//					onComplete();
//			});
//		}
	}

	public void EnableAccumulatingActivatingTime(bool enabled)
	{
		_enableAccumActivatingTime = enabled;
	}
}
