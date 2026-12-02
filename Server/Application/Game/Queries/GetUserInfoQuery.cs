using Basis.Data.Models;
using Engine.Framework;
using MySql.Data.MySqlClient;
using System;
using System.Collections.Generic;
using System.Data;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace Application.Game.Queries
{
	public class GetUserInfoQuery : Engine.Database.Driver.Query
	{
		public int i_MyUid;
		public int i_TargetUid;

		public string o_Nickname;
		public int o_Lv;
		public long o_Money;
		public string o_ProfileJ;
		public string o_HandCntStatsJ;
		public string o_HandMaxStatsJ;
		public long o_LgScore;
		public int o_LgTier;
		public Const.FriendStatesEx o_FriendStateEx = Const.FriendStatesEx.None;
		public DateTime o_FriendRemoveTime;

		public GetUserInfoQuery() : base(Engine.Database.Driver.QueryFlags.NoTransaction)
		{
		}

		public override void Execute()
		{
			var mySql = Engine.Database.Driver.GetSession("Game") as Engine.Database.Sessions.MySql;
			var command = mySql.CreateCommand();

			command.CommandText = $@"SELECT Nickname, Lv, Money, ProfileJ, HandCntStatsJ, HandMaxStatsJ, LgScore, LgScore2, LgTier, LgTier2 FROM players WHERE id={i_TargetUid}";

			using (var reader = command.ExecuteReader())
			{
				if (!reader.Read())
				{
					throw new GameException((int)Protocol.ErrorCode.PlayerNotFound, "Player not found:" + i_TargetUid);
				}
				o_Nickname = reader.GetString(0);
				o_Lv = reader.GetInt32(1);
				o_Money = reader.GetInt64(2);
				o_ProfileJ = reader.GetString(3);
				o_HandCntStatsJ = reader.GetString(4);
				o_HandMaxStatsJ = reader.GetString(5);
				o_LgScore = reader.GetInt64(6);
				long score2 = reader.GetInt64(7);
				o_LgTier = reader.GetInt32(8);
				int lgTier2 = reader.GetInt32(9);
				if (lgTier2 != 0)
				{
					o_LgTier = lgTier2;
					o_LgScore = score2;
				}
			}

			// 친구 상태
			int playerIdA = Math.Min(i_MyUid, i_TargetUid);
			int playerIdB = Math.Max(i_MyUid, i_TargetUid);
			bool realRemove = false;
			command.CommandText = $@"SELECT actorId, state, GiftTimeAB FROM friends WHERE PlayerIdA={playerIdA} AND PlayerIdB={playerIdB}";
			using (var reader = command.ExecuteReader())
			{
				if (reader.Read())
				{
					int actorId = reader.GetInt32(0);
					int state = reader.GetSByte(1);
					DateTime giftTimeAB = reader.GetDateTime(2);

					if (state == (int)Const.FriendStates.Accepted)
						o_FriendStateEx = Const.FriendStatesEx.IsFriend;
					else if (state == (int)Const.FriendStates.Pending)
						o_FriendStateEx = (actorId == i_MyUid) ? Const.FriendStatesEx.RequestSent : Const.FriendStatesEx.RequestRecv;
					else if(state == (int)Const.FriendStates.WillRemove)
					{
						o_FriendStateEx = Const.FriendStatesEx.WillRemove;
						o_FriendRemoveTime = giftTimeAB + System.TimeSpan.FromDays(1);
						if (o_FriendRemoveTime < ServerClock.Time)
						{
							realRemove = true;
							o_FriendStateEx = Const.FriendStatesEx.None;
						}
					}
				}
			}
			if (realRemove)
			{
				command.CommandText = $"DELETE FROM friends WHERE PlayerIdA={playerIdA} AND PlayerIdB={playerIdB}";
				command.ExecuteNonQuery();
			}

		}
	}
}
