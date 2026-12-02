using Basis.Data.Models;
using Engine.Framework;
using Google.Protobuf.Collections;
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
	public class GiftsExchangeQuery : Engine.Database.Driver.Query
	{
		public int i_PlayerUid;
		public long i_basicRewards;
		public int i_rewardBonusPercent;
		public DateTime i_curTime;
		public int i_contentDayNo;
		public int i_oldGiftsRecv;

		public RepeatedField<Protocol.Actions.ExchangeFriendsGifts.Types.Entry> i_Entries;
		public RepeatedField<Protocol.Actions.ExchangeFriendsGifts.Types.Entry> io_Results = new RepeatedField<Protocol.Actions.ExchangeFriendsGifts.Types.Entry>();
		public int o_newGiftsRecv;
		public long o_totalRewards;

		public GiftsExchangeQuery() : base(Engine.Database.Driver.QueryFlags.NoTransaction)
		{
		}

		public override void Execute()
		{
			var mySql = Engine.Database.Driver.GetSession("Game") as Engine.Database.Sessions.MySql;
			var command = mySql.CreateCommand();

			int recvCnt = 0;

			foreach (var entry in i_Entries)
			{
				var result = new Protocol.Actions.ExchangeFriendsGifts.Types.Entry() { FriendId = entry.FriendId };
				io_Results.Add(result);

				int friendId = entry.FriendId;
				bool doGive = entry.DoGive;
				int takeCnt = entry.TakeCnt;

				int playerIdA = Math.Min(i_PlayerUid, friendId);
				int playerIdB = Math.Max(i_PlayerUid, friendId);

				bool isAB = playerIdA == i_PlayerUid;

				string timeS = i_curTime.ToString("yyyy-MM-dd HH:mm:ss");

				// 선물 주기
				if (doGive)
				{
					string giftsXX = isAB ? "GiftsAB" : "GiftsBA";
					string giftTimeXX = isAB ? "GiftTimeAB" : "GiftTimeBA";

					DateTime timeYesterday = i_curTime - TimeSpan.FromDays(1);
					string timeYesterdayS = timeYesterday.ToString("yyyy-MM-dd HH:mm:ss");

					command.CommandText = $"UPDATE friends SET {giftsXX}={giftsXX}+1, {giftTimeXX}='{timeS}' WHERE PlayerIdA={playerIdA} AND PlayerIdB={playerIdB} AND State=1 AND {giftsXX}<99 AND {giftTimeXX}<'{timeYesterdayS}'";

					int ret = command.ExecuteNonQuery();

					// 실패이유 - 아직 마지막 준 시각으로부터 24시간이 되지 않았거나, 최대 수량 99에 이름
					if (ret == 1)
						result.DoGive = true;
					
					if (ret == 1)
					{
						command.CommandText = $"UPDATE players SET FriendsNoti=FriendsNoti+1 WHERE id={friendId} AND FriendsNoti<99";
						command.ExecuteNonQuery();
					}
				}

				// 선물 받기
				if (takeCnt > 0)
				{
					// 주의: 선물받기는 상대방 레코드를 다루기 때문에 AB가 바뀐다.
					string giftsXX = isAB ? "GiftsBA" : "GiftsAB";
					string giftTimeXX = isAB ? "GiftTimeBA" : "GiftTimeAB";

					command.CommandText = $"UPDATE friends SET {giftsXX}={giftsXX}-{takeCnt} WHERE PlayerIdA={playerIdA} AND PlayerIdB={playerIdB} AND State=1 AND {giftsXX}>={takeCnt}";

					int ret = command.ExecuteNonQuery();

					// 요청개수보다 적은 경우 에러
					if (ret == 1)
						result.TakeCnt = entry.TakeCnt;

					if (ret == 1)
						recvCnt += takeCnt;
				}
			}
			
			if(recvCnt > 0)
			{
				o_newGiftsRecv = i_oldGiftsRecv + recvCnt;
				o_totalRewards = i_basicRewards * recvCnt;
				o_totalRewards += o_totalRewards * i_rewardBonusPercent / 100;

				command.CommandText = $"UPDATE players SET FriendsNoti=GREATEST(0, FriendsNoti-{recvCnt}), money=money+{o_totalRewards}, FrGiftsRecv={o_newGiftsRecv}, FrGiftsRecvDay={i_contentDayNo} WHERE id={i_PlayerUid}";
				command.ExecuteNonQuery();
			}
		}
	}
}
