using Basis.Data.Models;
using Newtonsoft.Json;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace Basis.Data
{
	public static class SnippetIDs
	{
		//public static string ReservedMailsModTime = "ReservedMailsModTime";
		public static string GlobalMailsModTime = "GlobalMailsModTime";
		//public static string FrontInfoModTime = "FrontInfoModTime";
		public static string MaintenanceStatus = "MaintenanceStatus";
		public static string TickerStatus = "TickerStatus";
		public static string FrontVariables = "FrontVariables";
		public static string ModTimeCollection = "ModTimeCollection";
	}

	public class ModTimeCollection
	{
		public DateTime ReservedMails;
		public DateTime FrontInfo;
		public DateTime Eventplans;
	}

	public class SnippetsContainer
	{
		public static SnippetsContainer Instance;

		
		public List<Snippet> Snippets = new List<Snippet>();
		public MaintenanceStatus MaintStatus = null;
		public TickerStatus TickerStatus = null;

		public List<VersionDef> VersionDefs = new List<VersionDef>();
		public Dictionary<string, WhiteUser> WhiteUsers = new Dictionary<string, WhiteUser>();

		public ModTimeCollection ModTimes = new ModTimeCollection();

		public List<Eventplan> Eventplans = new List<Eventplan>();

		public Eventplan_ShopBonus ShopBonusEvent = null;
		public Eventplan_CollectBonus CollectBonusEvent = null;
		public SnippetsContainer()
		{
			//for (int i = 1; i < Snippets.Count; i++)
			//	Snippets[i] = new Snippet() { Id = i, Data = "{}", TimeVal = new DateTime(0) };
			Instance = this;
		}
		public void SetupEventplans(List<Eventplan> eventplans)
		{
			Eventplans = eventplans;

			var ep = Eventplans.Find(e => e.EventType == EventTypes.ShopBonus);
			ShopBonusEvent = ep == null ? null : JsonConvert.DeserializeObject<Eventplan_ShopBonus>(ep.ContentJ);
			if (ShopBonusEvent != null)
			{
				ShopBonusEvent.TimeFrom = ep.TimeFrom;
				ShopBonusEvent.TimeTo = ep.TimeTo;
			}
			ep = Eventplans.Find(e => e.EventType == EventTypes.CollectBonus);
			CollectBonusEvent = ep == null ? null : JsonConvert.DeserializeObject<Eventplan_CollectBonus>(ep.ContentJ);
			if (CollectBonusEvent != null)
			{
				CollectBonusEvent.TimeFrom = ep.TimeFrom;
				CollectBonusEvent.TimeTo = ep.TimeTo;
			}
		}


	}
}
