using Engine.Framework;
using League.Entities;
using Newtonsoft.Json.Linq;
using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Globalization;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace League
{
	public class Api
	{
		enum States
		{
			Build,

		}
		
		//static States _state = States.Build;

		public delegate void SaveLeagueRewardCb(LeagueResultSaveContext ctx);
		public delegate void NotifyPlayersSettlementBeginEndCb(bool isBegin, int leagueDayNo);
		public delegate void LeagueCollectPlayersCb(int leagueDayNo);
		public static LeagueCollectPlayersCb LeagueCollectPlayers;
		public static SaveLeagueRewardCb SaveLeagueReward;
		public static NotifyPlayersSettlementBeginEndCb NotifyPlayersSettlementBeginEnd;
		public static DateTime LeagueOriginDate { get; private set; }
		public static TimeSpan LeaguePeriod { get; private set; }

		public static int GetLeagueDayNo()
		{
			return GetLeagueDayNo(ServerClock.Time);
		}
		public static int GetLeagueDayNo(DateTime time)
		{
			Debug.Assert(LeagueOriginDate.Ticks != 0);
			TimeSpan delta = time - LeagueOriginDate;
			int dayNo = (int)(delta.Ticks / LeaguePeriod.Ticks) + 1;
			return dayNo;
		}
		public static DateTime LeagueDayNoToDate(int dayNo)
		{
			DateTime date = new DateTime((dayNo - 1) * LeaguePeriod.Ticks + LeagueOriginDate.Ticks);
			return date;
		}
		public static DateTime LeagueEndTime(int dayNo)
		{
			DateTime date = new DateTime((dayNo) * LeaguePeriod.Ticks + LeagueOriginDate.Ticks);
			return date;
		}

		public static void StartUp()
		{
			JToken leagueSettings = Engine.Framework.Api.Config["League"]; 
			LeagueOriginDate = DateTime.ParseExact((string)leagueSettings["LeagueOriginDate"], "yyyy-MM-dd HH:mm:ss", CultureInfo.InvariantCulture);
			var tokens = ((string)leagueSettings["LeaguePeriod"]).Split(':');
			LeaguePeriod = new TimeSpan(int.Parse(tokens[0]), int.Parse(tokens[1]), int.Parse(tokens[2]));

			// 빌드
			// 로그온 상태인 유저들로 Zone을 빌드한다.
			//_state = States.Build;

			Engine.Framework.Api.AddLayer(Singleton<LeagueLayer>.Instance);

			
			var mySql = Engine.Database.Driver.GetSession("Game") as Engine.Database.Sessions.MySql;
			var command = mySql.CreateCommand();
			command.CommandText = "CREATE TABLE IF NOT EXISTS LeagueState(Id int(11) NOT NULL, State int(11) NOT NULL, DayNo int(11) NOT NULL, PRIMARY KEY(Id));";
			command.ExecuteNonQuery();
			command.CommandText = "INSERT INTO LeagueState(Id, State, DayNo) SELECT 1, 0, 0 FROM dual WHERE NOT EXISTS (SELECT * FROM LeagueState)";
			command.ExecuteNonQuery();
			command.CommandText = "CREATE TABLE IF NOT EXISTS LeaguePlayers(PlayerUid int(11) NOT NULL, TierNo int(11), ZoneIdx int(11), PRIMARY KEY(PlayerUid));";
			command.ExecuteNonQuery();

			LeagueContainer.Instance.RestoreLeaguePlayers();

			//LeagueServer.CreateInstance();
		}

		public static bool IsReady()
		{
			return true;// return LeagueServer.Instance.IsReady();
		}

		public static void CleanUp()
		{
			//LeagueServer.Instance?.Shutdown();
		}
	}
}
