using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace Engine.Framework
{
	public static class ServerClock
	{
		private static TimeZoneInfo ContentZone;
		private static TimeZoneInfo AttendZone;

		public static void Initialize(int zone, int offset)
		{
			ContentZone = TimeZoneInfo.CreateCustomTimeZone("TH_Content", new TimeSpan(zone - offset, 0, 0), "TH_Content", "TH_Content");
			AttendZone = TimeZoneInfo.CreateCustomTimeZone("TH_Attend", new TimeSpan(zone, 0, 0), "TH_Attend", "TH_Attend");
		}

		public static DateTime Time
		{
			get
			{
				//return DateTime.Now;
				return TimeZoneInfo.ConvertTime(DateTime.UtcNow, AttendZone);
			}
		}


		public static DateTime ContentTime
		{
			get
			{
				return TimeZoneInfo.ConvertTime(DateTime.UtcNow, ContentZone);
			}
		}

		public static int GetCustomDayNo(DateTime time, DateTime origin, TimeSpan period)
		{
			TimeSpan delta = time - origin;
			int dayNo = (int)(delta.Ticks / period.Ticks) + 1;
			return dayNo;
		}
	}
}
