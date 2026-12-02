using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace Engine.Framework.Utils
{
	public static class DateUtil
	{
		static long DayNoTicksSince = new DateTime(2017, 12, 31).Ticks;
		
		public static int GetDayNo(this DateTime dt)
		{
			int days = (int)(dt.Ticks / TimeSpan.TicksPerDay - DayNoTicksSince);
			return days;
		}

		public static DateTime DayNoToDate(this int dayNo)
		{
			return new DateTime(DayNoTicksSince + TimeSpan.TicksPerDay * dayNo);
		}

		public static string ToSqlString(this DateTime date)
		{
			return date.ToString("yyyy-MM-dd HH:mm:ss");
		}
	}

}
