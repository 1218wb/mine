using Application.Front.Queries;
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

namespace Application.Front.Schedulers
{
	class FrontSettingsScheduler : Engine.Framework.Scheduler
	{
		FrontSettingContainer _settingsContainer = new FrontSettingContainer();

		DateTime _prevCheckTime;
		DateTime _prevFrontInfoCheckTime;
		int _iteration = 0;

		public class ResultContext : IResultContext
		{
			public int Iteration;
		}

		public FrontSettingsScheduler()
		{
			_prevCheckTime = new DateTime(0);
		}

		protected override void OnUpdate()
		{
			Query query = new Query("GetFrontSettingsQueryWrapper");
			query.OverrideExecute = () =>
			{
				GetFrontSettingsQuery query1 = new GetFrontSettingsQuery();
				query1.Execute();

				_settingsContainer.Snippets = query1.o_Snippets;

				var mod = _settingsContainer.Snippets.Find(s => s.Id == SnippetIDs.ModTimeCollection);

				if (mod != null && _prevCheckTime != mod.TimeVal)
				{
					_prevCheckTime = (DateTime)mod.TimeVal;

					_settingsContainer.ModTimes = JsonConvert.DeserializeObject<ModTimeCollection>(mod.Data);

					if (_prevFrontInfoCheckTime != _settingsContainer.ModTimes.FrontInfo)
					{
						_prevFrontInfoCheckTime = _settingsContainer.ModTimes.FrontInfo;

						var maintSnippet = _settingsContainer.Snippets.Find(s => s.Id == SnippetIDs.MaintenanceStatus);

						if (maintSnippet == null)
							_settingsContainer.MaintStatus = null;
						else
							_settingsContainer.MaintStatus = JsonConvert.DeserializeObject<MaintenanceStatus>(maintSnippet.Data, new JsonSerializerSettings { DateFormatString = "yyyy-MM-ddTHH:mm:ssZ" });

						var frontVariablesSnippet = _settingsContainer.Snippets.Find(s => s.Id == SnippetIDs.FrontVariables);
						if (frontVariablesSnippet == null)
						{
							_settingsContainer.ClientUrlForAppleStore = null;
							_settingsContainer.ClientUrlForGoogleStore = null;
						}
						else
						{
							FrontVariables frontVariables = JsonConvert.DeserializeObject<FrontVariables>(frontVariablesSnippet.Data);
							_settingsContainer.ClientUrlForAppleStore = frontVariables.ClientUrlForAppleStore;
							_settingsContainer.ClientUrlForGoogleStore = frontVariables.ClientUrlForGoogleStore;
						}
						GetServerAndVersionDefs();
					}
				}
			};
			
			query.ExecuteAsync(Engine.Framework.Api.EH, () =>
			{
				InvokeResultCallback(new ResultContext() { Iteration = _iteration });
				_iteration++;
			});
		}

		void GetServerAndVersionDefs()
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
					entry.BundleId = reader.GetString(3);
					entry.TestBundleId = reader.GetString(4);
					entry.ServerId = reader.GetInt32(5);
					versionDefs.Add(entry);
				}
			}
			versionDefs.Sort((a, b) =>
			{
				return b.ClientVer.CompareTo(a.ClientVer);
			});


			command.CommandText = $@"SELECT Id, Name, Address FROM ServerDefs";

			List<ServerDef> serverDefs = new List<ServerDef>();

			using (var reader = command.ExecuteReader())
			{
				while (reader.Read())
				{
					ServerDef entry = new ServerDef();
					entry.Id = reader.GetInt32(0);
					entry.Name = reader.GetString(1);
					entry.Address = reader.GetString(2);
					serverDefs.Add(entry);
				}
			}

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

			_settingsContainer.ServerDefs = serverDefs;
			_settingsContainer.VersionDefs = versionDefs;
			_settingsContainer.WhiteUsers = whiteUsers;
		}

		
	}
}
