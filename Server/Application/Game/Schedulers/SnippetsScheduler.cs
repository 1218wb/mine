using Application.Game.Entities;
using Application.Game.Queries;
using Basis.Data;
using Basis.Data.Models;
using Engine.Framework;
using Newtonsoft.Json;
using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using static Engine.Database.Driver;

namespace Application.Game.Schedulers
{
	public class SnippetsScheduler : Engine.Framework.Scheduler
	{
		SnippetsContainer _snippetsContainer = new SnippetsContainer();

		DateTime _prevCheckTime;
		DateTime _prevFrontInfoCheckTime;
		DateTime _prevTickerCheckTime;
		DateTime _prevEventCheckTime;
		int _iteration = 0;
		bool _HasWarnedNoFrontInfo = false;

		public class ResultContext : IResultContext
		{
			public int Iteration;
		}

		public SnippetsScheduler()
		{
			_prevCheckTime = ServerClock.Time;
		}

		protected override void OnUpdate()
		{
			Query query = new Query("GetSnippetsQueryWrapper");
			query.OverrideExecute = () =>
			{
				GetSnippetsQuery snippetsQuery = new GetSnippetsQuery();
				snippetsQuery.Execute();
				_snippetsContainer.Snippets = snippetsQuery.o_Snippets;

				var modTimesSnippet = _snippetsContainer.Snippets.Find(s => s.Id == SnippetIDs.ModTimeCollection);
				if (modTimesSnippet != null && _prevCheckTime != modTimesSnippet.TimeVal)
				{
					_snippetsContainer.ModTimes = JsonConvert.DeserializeObject<ModTimeCollection>(modTimesSnippet.Data);
					_prevCheckTime = modTimesSnippet.TimeVal;

					updateEventSettings();

					updateFrontSettings();

					updateTickerSettings();
				}

				
			};

			query.ExecuteAsync(Engine.Framework.Api.EH, () =>
			{
				InvokeResultCallback(new ResultContext() { Iteration = _iteration });
				_iteration++;
			});
		}

		void updateEventSettings()
		{
			if (_prevEventCheckTime != _snippetsContainer.ModTimes.Eventplans)
			{
				_prevEventCheckTime = _snippetsContainer.ModTimes.Eventplans;
				GetEventplansQuery eventplansQuery = new GetEventplansQuery();
				eventplansQuery.Execute();
				_snippetsContainer.SetupEventplans(eventplansQuery.o_Eventplans);

				Protocol.Sync.EventsInfo eventInfo = new Protocol.Sync.EventsInfo();
				foreach (var e in _snippetsContainer.Eventplans)
				{
					eventInfo.Events.Add(new Protocol.Entities.Eventplan() { EventType = (int)e.EventType, TimeFrom = e.TimeFrom.Ticks, TimeTo = e.TimeTo.Ticks, ContentJ = e.ContentJ });
				}

				Game.Api.SendToAllUsers(eventInfo);
			}
		}

		void updateFrontSettings()
		{
			if (_snippetsContainer.ModTimes.FrontInfo.Ticks == 0)
			{
				if (!_HasWarnedNoFrontInfo)
				{
					_HasWarnedNoFrontInfo = true;
					Console.WriteLine("-- WARN -- No front info. Use GMTool.");
				}
				return;
			}

			if (_prevFrontInfoCheckTime != _snippetsContainer.ModTimes.FrontInfo)
			{
				_prevFrontInfoCheckTime = _snippetsContainer.ModTimes.FrontInfo;

				bool prevMaint = (_snippetsContainer.MaintStatus != null && _snippetsContainer.MaintStatus.State == 1);

				var maintSnippet = _snippetsContainer.Snippets.Find(s => s.Id == SnippetIDs.MaintenanceStatus);
				if (maintSnippet == null)
					_snippetsContainer.MaintStatus = null;
				else
					_snippetsContainer.MaintStatus = JsonConvert.DeserializeObject<MaintenanceStatus>(maintSnippet.Data, new JsonSerializerSettings { DateFormatString = "yyyy-MM-ddTHH:mm:ssZ" });

				_snippetsContainer.VersionDefs = getVersionDefs();

				_snippetsContainer.WhiteUsers = getWhiteUsers();

				bool nowMaint = (_snippetsContainer.MaintStatus != null && _snippetsContainer.MaintStatus.State == 1);

				if (!prevMaint && nowMaint)
					Game.Api.KickAllUsers();
			}
		}

		void updateTickerSettings()
		{
			var mod = _snippetsContainer.Snippets.Find(s => s.Id == SnippetIDs.TickerStatus);
			if (mod != null && _prevTickerCheckTime != mod.TimeVal)
			{
				_prevTickerCheckTime = mod.TimeVal;

				TickerStatus tickerStatus = JsonConvert.DeserializeObject<TickerStatus>(mod.Data, new JsonSerializerSettings { DateFormatString = "yyyy-MM-ddTHH:mm:ssZ" });
				TickerStatus old = _snippetsContainer.TickerStatus;
				bool modified = false;
				if (old == null)
				{
					if (tickerStatus.Enabled)
						modified = true;
				}
				else
				{
					if (tickerStatus.Enabled != old.Enabled || (tickerStatus.Enabled && (tickerStatus.TimeFrom != old.TimeFrom || tickerStatus.TimeTo != old.TimeTo || tickerStatus.Message != old.Message)))
						modified = true;
				}
				if (modified)
				{
					_snippetsContainer.TickerStatus = tickerStatus.Enabled ? tickerStatus : null;

					Protocol.Sync.TickerInfo noti = new Protocol.Sync.TickerInfo();
					if (_snippetsContainer.TickerStatus != null)
					{
						noti.TickerStatus = new Protocol.Entities.TickerStatus();
						noti.TickerStatus.Message = tickerStatus.Message;
						noti.TickerStatus.TimeFrom = tickerStatus.TimeFrom.Ticks;
						noti.TickerStatus.TimeTo = tickerStatus.TimeTo.Ticks;
					}
					Game.Api.SendToAllUsers(noti);
				}
			}
		}

		List<VersionDef> getVersionDefs()
		{
			var mySql = Engine.Database.Driver.GetSession("Game") as Engine.Database.Sessions.MySql;
			var command = mySql.CreateCommand();

			command.CommandText = $@"SELECT Id, ClientVer, MarketType, BundleId, TestBundleId, ServerId FROM VersionDefs";

			List<VersionDef> versionDefs = new List<VersionDef>();

			using (var reader = command.ExecuteReader())
			{
				while (reader.Read())
				{
					VersionDef entry = new VersionDef();
					entry.Id = reader.GetInt32(0);
					entry.ClientVer = reader.GetInt32(1);
					entry.MarketType = reader.GetInt32(2);
					versionDefs.Add(entry);
				}
			}
			return versionDefs;
		}

		Dictionary<string, WhiteUser> getWhiteUsers()
		{
			var mySql = Engine.Database.Driver.GetSession("Game") as Engine.Database.Sessions.MySql;
			var command = mySql.CreateCommand();

			command.CommandText = $@"SELECT Id, Name, GroupName, DeviceId, Enabled FROM WhiteUsers";

			var whiteUsers = new Dictionary<string, WhiteUser>();
			using (var reader = command.ExecuteReader())
			{
				while (reader.Read())
				{
					var entry = new WhiteUser();
					entry.Id = reader.GetInt32(0);
					entry.Name = reader.GetString(1);
					entry.GroupName = reader.GetString(2);
					entry.DeviceId = reader.GetString(3);
					entry.Enabled = reader.GetBoolean(4);
					whiteUsers.Add(entry.DeviceId, entry);
				}
			}
			return whiteUsers;
		}

	}
}
