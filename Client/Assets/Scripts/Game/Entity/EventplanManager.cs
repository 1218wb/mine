using Newtonsoft.Json;
using Protocol.Entities;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace Game.Entity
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

	public class EventplanManager
	{
		static EventplanManager _instance;
		public static EventplanManager Instance
		{
			get
			{
				if (_instance == null)
					_instance = new EventplanManager();
				return _instance;
			}
		}

		public Eventplan_ShopBonus FindShopEvent()
		{
			var eventplan = _rawEventplans.FirstOrDefault(e => e.EventType == (int)EventTypes.ShopBonus && TimeUtil.IsInTime(ServerClock.Time.Ticks, e.TimeFrom, e.TimeTo));
			if (eventplan == null)
				return null;
			Eventplan_ShopBonus ret = JsonConvert.DeserializeObject<Eventplan_ShopBonus>(eventplan.ContentJ);
			ret.TimeFrom = new DateTime(eventplan.TimeFrom);
			ret.TimeTo = new DateTime(eventplan.TimeTo);
			return ret;
		}
		public Eventplan_CollectBonus FindCollectEvent()
		{
			var eventplan = _rawEventplans.FirstOrDefault(e => e.EventType == (int)EventTypes.CollectBonus && TimeUtil.IsInTime(ServerClock.Time.Ticks, e.TimeFrom, e.TimeTo));
			if (eventplan == null)
				return null;
			Eventplan_CollectBonus ret = JsonConvert.DeserializeObject<Eventplan_CollectBonus>(eventplan.ContentJ);
			ret.TimeFrom = new DateTime(eventplan.TimeFrom);
			ret.TimeTo = new DateTime(eventplan.TimeTo);
			return ret;
		}

		string _checksum = null;

		IList<Protocol.Entities.Eventplan> _rawEventplans;
		public EventplanManager()
		{
			_rawEventplans = new List<Protocol.Entities.Eventplan>();
			GameEvents.OnLazyUpdate += OnLazyUpdate;
		}

		public void OnLogin(Protocol.Actions.Login msg)
		{
			_rawEventplans = msg.Events;
			bool isChanged;
			calcChecksum(out isChanged);
			if(isChanged)
				GameEvents.OnEventsModified();
		}

		public void OnSyncEventsInfo(Protocol.Sync.EventsInfo msg)
		{
			_rawEventplans = msg.Events;
			bool isChanged;
			calcChecksum(out isChanged);
			if (isChanged)
				GameEvents.OnEventsModified();
		}

		void calcChecksum(out bool isChanged)
		{
			string newChecksum = JsonConvert.SerializeObject(_rawEventplans);
			//for (int iEventType=(int)EventTypes.CollectBonus; iEventType<=(int)EventTypes.ShopBonus; iEventType++)
			//{
			//	var eventplan = _rawEventplans.FirstOrDefault(e => e.EventType == iEventType && TimeUtil.IsInTime(ServerClock.Time.Ticks, e.TimeFrom, e.TimeTo));
			//	if (eventplan != null)
			//		newChecksum += 1 << iEventType;
			//}
			isChanged = (_checksum != newChecksum);
			_checksum = newChecksum;
		}
		void OnLazyUpdate(LazyUpdateType lazyType)
		{
			if (lazyType == LazyUpdateType.Every1m)
			{
				bool isChanged;
				calcChecksum(out isChanged);
				if (isChanged)
					GameEvents.OnEventsModified();
			}
		}
	}
}
