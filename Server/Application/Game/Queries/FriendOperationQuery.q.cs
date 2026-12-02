using Basis.Data.Models;
using Engine.Framework;
using MySql.Data.MySqlClient;
using System;
using System.Collections.Generic;
using System.Data;
using System.Diagnostics;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace Application.Game.Queries
{
	public class FriendOperationQuery : Engine.Database.Driver.Query
	{
		public Const.FriendOpTypes i_ActionType;
		public int i_PlayerUid;
		public int i_FriendUid;
		public int i_MaxFriendCnt;
		public int i_MaxRequestCnt;
		public DateTime i_curTime;

		public Const.FriendOpResult o_Result;
		
		public override void Execute()
		{
			o_Result = Const.FriendOpResult.Success;

			var mySql = Engine.Database.Driver.GetSession("Game") as Engine.Database.Sessions.MySql;
			var command = mySql.CreateCommand();

			int playerIdA = Math.Min(i_PlayerUid, i_FriendUid);
			int playerIdB = Math.Max(i_PlayerUid, i_FriendUid);
			int actorId = i_PlayerUid;

			if (i_ActionType == Const.FriendOpTypes.Request)
			{
				int requestCnt = 0;
				command.CommandText = $"SELECT COUNT(*) FROM Friends WHERE PlayerIdA={i_PlayerUid} AND State=0 AND ActorId={i_PlayerUid} ";
				using (var reader = command.ExecuteReader())
				{
					if (!reader.Read())
						throw new GameException((int)Protocol.ErrorCode.DbQueryFail);
					requestCnt += reader.GetInt32(0);
				}
				command.CommandText = $"SELECT COUNT(*) FROM Friends WHERE PlayerIdB={i_PlayerUid} AND State=0 AND ActorId={i_PlayerUid}";
				using (var reader = command.ExecuteReader())
				{
					if (!reader.Read())
						throw new GameException((int)Protocol.ErrorCode.DbQueryFail);
					requestCnt += reader.GetInt32(0);
				}
				if (requestCnt >= i_MaxRequestCnt)
				{
					o_Result = Const.FriendOpResult.YourRequestSendLimitReached;
					return;
				}
				//command.CommandText = $"INSERT INTO friends(PlayerIdA, PlayerIdB, ActorId, State, GiftsAB, GiftTimeAB, GiftsBA, GiftTimeBA) values" +
				//	$" ({playerIdA},{playerIdB},{actorId},0,0,'1-1-1', 0,'1-1-1') ON DUPLICATE KEY UPDATE State=IF(State=0 AND ActorId={i_FriendUid}, 1, 0);";

				// 레코드가 없을 때만 추가
				command.CommandText = $"INSERT INTO friends(PlayerIdA, PlayerIdB, ActorId, State, GiftsAB, GiftTimeAB, GiftsBA, GiftTimeBA) SELECT " +
					$" {playerIdA},{playerIdB},{actorId},0,0,'1-1-1', 0,'1-1-1' WHERE NOT EXISTS (SELECT state FROM friends where PlayerIdA={playerIdA} AND PlayerIdB={playerIdB});";

				int ret = command.ExecuteNonQuery();
				if (ret > 0)
				{
					// 성공. 노티 갯수 늘리기
					command.CommandText = $"UPDATE players SET FriendsNoti=FriendsNoti+1 WHERE id={i_FriendUid} AND FriendsNoti<99";
					command.ExecuteNonQuery();
				}
				else // 이미 있음. 높은 확률로 상대방이 친구신청을 했을 것임. Accept를 시도한다.
				{
					i_ActionType = Const.FriendOpTypes.Accept;
				}
			}


			if (i_ActionType == Const.FriendOpTypes.Accept)
			{
				int friendsCnt = 0;
				command.CommandText = $"SELECT COUNT(*) FROM Friends WHERE PlayerIdA={i_PlayerUid} AND State=1";
				using (var reader = command.ExecuteReader())
				{
					if (!reader.Read())
						throw new GameException((int)Protocol.ErrorCode.DbQueryFail);
					friendsCnt += reader.GetInt32(0);
				}
				command.CommandText = $"SELECT COUNT(*) FROM Friends WHERE PlayerIdB={i_PlayerUid} AND State=1";
				using (var reader = command.ExecuteReader())
				{
					if (!reader.Read())
						throw new GameException((int)Protocol.ErrorCode.DbQueryFail);
					friendsCnt += reader.GetInt32(0);
				}
				if(friendsCnt >= i_MaxFriendCnt)
				{
					o_Result = Const.FriendOpResult.YourFriendsLimitReached;
					return;
				}
				friendsCnt = 0;
				command.CommandText = $"SELECT COUNT(*) FROM Friends WHERE PlayerIdA={i_FriendUid} AND State=1";
				using (var reader = command.ExecuteReader())
				{
					if (!reader.Read())
						throw new GameException((int)Protocol.ErrorCode.DbQueryFail);
					friendsCnt += reader.GetInt32(0);
				}
				command.CommandText = $"SELECT COUNT(*) FROM Friends WHERE PlayerIdB={i_FriendUid} AND State=1";
				using (var reader = command.ExecuteReader())
				{
					if (!reader.Read())
						throw new GameException((int)Protocol.ErrorCode.DbQueryFail);
					friendsCnt += reader.GetInt32(0);
				}
				if (friendsCnt >= i_MaxFriendCnt)
				{
					o_Result = Const.FriendOpResult.TheUserFriendsLimitReached;
					return;
				}

				command.CommandText = $"UPDATE friends SET ActorId={actorId}, State=1 WHERE PlayerIdA={playerIdA} AND PlayerIdB={playerIdB} AND State=0 AND ActorId={i_FriendUid}";

				int ret = command.ExecuteNonQuery();

				if (ret == 0)
					o_Result = Const.FriendOpResult.Failed;
			}
			else if (i_ActionType == Const.FriendOpTypes.Decline || i_ActionType == Const.FriendOpTypes.Cancel || i_ActionType == Const.FriendOpTypes.Remove)
			{
				string curTimeS = i_curTime.ToString("yyyy-MM-dd HH:mm:ss");

				// 삭제 대신 유예기간. FriendStates.WillRemove 참고.
				// GiftTime은 현재 시각을 기록해 놓는다. 1일뒤 삭제 된다.
				command.CommandText = $"UPDATE friends SET State=3, GiftTimeAB='{curTimeS}', GiftTimeBA='{curTimeS}' WHERE PlayerIdA={playerIdA} AND PlayerIdB={playerIdB}";
				command.ExecuteNonQuery();

			}
			else if (i_ActionType == Const.FriendOpTypes.RemoveNow)
			{
				if(Engine.Framework.Api.ServiceType == ServiceTypes.Live)
				{ o_Result = Const.FriendOpResult.Failed; return; }

				command.CommandText = $"DELETE FROM friends WHERE PlayerIdA={playerIdA} AND PlayerIdB={playerIdB}";
				command.ExecuteNonQuery();
			}
			else if (i_ActionType == Const.FriendOpTypes.AddNow)
			{
				if (Engine.Framework.Api.ServiceType == ServiceTypes.Live)
				{ o_Result = Const.FriendOpResult.Failed; return; }

				command.CommandText = $"INSERT INTO friends(PlayerIdA, PlayerIdB, ActorId, State, GiftsAB, GiftTimeAB, GiftsBA, GiftTimeBA) values" +
					$" ({playerIdA},{playerIdB},{actorId},0,0,'1-1-1', 0,'1-1-1') ON DUPLICATE KEY UPDATE State=1";
				command.ExecuteNonQuery();
			}

			// 노티 갯수 줄이기

			if ((i_ActionType == Const.FriendOpTypes.Decline|| i_ActionType == Const.FriendOpTypes.Accept) && o_Result== Const.FriendOpResult.Success)
			{
				command.CommandText = $"UPDATE players SET FriendsNoti=FriendsNoti-1 WHERE id={i_PlayerUid} AND FriendsNoti>0";
				command.ExecuteNonQuery();
			}
		}
	}
}
