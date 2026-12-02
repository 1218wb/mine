using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace League.Queries
{
	class BackupLeaguePlayerQuery : Engine.Database.Driver.Query
	{
		public List<Entities.ZPlayer> i_zonePlayers;
		public Entities.ZPlayer i_zonePlayer;

		public BackupLeaguePlayerQuery()
			:base(Engine.Database.Driver.QueryFlags.NoTransaction)
		{
		}

		public override void Execute()
		{
			var mySql = Engine.Database.Driver.GetSession("Game") as Engine.Database.Sessions.MySql;
			var command = mySql.CreateCommand();
			command.CommandText = $"INSERT INTO LeaguePlayers(PlayerUid, TierNo, ZoneIdx) VALUES (@PlayerUid, @TierNo, @ZoneIdx) ON DUPLICATE KEY UPDATE TierNo=@TierNo, ZoneIdx=@ZoneIdx;";
			command.Parameters.AddWithValue("@PlayerUid", (int)0);
			command.Parameters.AddWithValue("@TierNo", (int)0);
			command.Parameters.AddWithValue("@ZoneIdx", (int)0);
			if (i_zonePlayers != null)
			{
				command.Prepare();
				foreach (var player in i_zonePlayers)
				{
					if (player.ZoneIdx != -1)
					{
						command.Parameters[0].Value = player.PlayerUid;
						command.Parameters[1].Value = player.TierNo;
						command.Parameters[2].Value = player.ZoneIdx;
						command.ExecuteNonQuery();
					}
				}
			}
			else
			{
				if (i_zonePlayer.ZoneIdx != -1)
				{
					command.Parameters[0].Value = i_zonePlayer.PlayerUid;
					command.Parameters[1].Value = i_zonePlayer.TierNo;
					command.Parameters[2].Value = i_zonePlayer.ZoneIdx;
					command.ExecuteNonQuery();
				}
			}
		}
	}
}
