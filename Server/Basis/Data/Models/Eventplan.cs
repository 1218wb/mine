using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace Basis.Data.Models
{
	public enum EventTypes
	{
		CollectBonus = 1,
		ShopBonus = 2,
	}

	public class Eventplan
	{
		public EventTypes EventType;
		public DateTime TimeFrom;
		public DateTime TimeTo;
		public string ContentJ;
	}

	public class Eventplan_ShopBonus : Eventplan
	{
		public float Multiple;
		public int[] MenuIds;
	}
	public class Eventplan_CollectBonus : Eventplan
	{
		public float Multiple;
	}

	public static class EventplanExtentions
	{
		static public bool IsInTime(this Eventplan plan, DateTime time, int marginSecs)
		{
			TimeSpan margin = TimeSpan.FromSeconds(marginSecs);
			return (plan.TimeFrom- margin) <= time && time < (plan.TimeTo + margin);
		}
	}
}
