using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace Assets.Scripts.Game.Util
{
	public class LazyUpdateGenerator
	{
		long[] durations = new long[(int)LazyUpdateType._NumOfTypes]
			{
			System.TimeSpan.TicksPerMillisecond * 50,
			System.TimeSpan.TicksPerMillisecond * 100,
			System.TimeSpan.TicksPerSecond,
			System.TimeSpan.TicksPerSecond * 5,
			System.TimeSpan.TicksPerSecond * 10,
			System.TimeSpan.TicksPerMinute,
			System.TimeSpan.TicksPerHour,
			System.TimeSpan.TicksPerDay,
			System.TimeSpan.TicksPerDay,
			};
		long[] lastCheckValues = new long[(int)LazyUpdateType._NumOfTypes];
		System.Action<LazyUpdateType> _callback;

		public LazyUpdateGenerator(System.Action<LazyUpdateType> callback = null)
		{
			_callback = callback;
		}

		public void Reset()
		{
			for (int i = 0; i < (int)LazyUpdateType._NumOfTypes; i++)
			{
				long nowTime = (i == (int)LazyUpdateType.Every1dContent) ? ServerClock.ContentTime.Ticks : ServerClock.Time.Ticks;
				lastCheckValues[i] = nowTime / durations[i];
			}
		}

		public void DoUpdate(System.Action<LazyUpdateType> callback)
		{
			for (int i = 0; i < (int)LazyUpdateType._NumOfTypes; i++)
			{
				long nowTime = (i == (int)LazyUpdateType.Every1dContent) ? ServerClock.ContentTime.Ticks : ServerClock.Time.Ticks;
				long nowVal = nowTime / durations[i];
				if (lastCheckValues[i] != nowVal)
				{
					lastCheckValues[i] = nowVal;
					callback((LazyUpdateType)i);
				}
			}
		}

		public void DoUpdate()
		{
			if (_callback != null)
			{
				for (int i = 0; i < (int)LazyUpdateType._NumOfTypes; i++)
				{
					long nowTime = (i == (int)LazyUpdateType.Every1dContent) ? ServerClock.ContentTime.Ticks : ServerClock.Time.Ticks;
					long nowVal = nowTime / durations[i];
					if (lastCheckValues[i] != nowVal)
					{
						lastCheckValues[i] = nowVal;
						_callback((LazyUpdateType)i);
					}
				}
			}
		}
	}
}
