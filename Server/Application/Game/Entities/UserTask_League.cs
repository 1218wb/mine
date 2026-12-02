using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using Application.Game.Queries;
using Engine.Framework;
using Protocol;
using Protocol.Entities;
using RoomServer;
//using Protocol.Messages.Synchronize;

namespace Application.Game.Entities
{
	public partial class UserTask
	{
		/// <summary>
		/// 리그 정산 결과(보상, 새 리그티어)를 Player에 반영한다.
		/// </summary>
		public void TryResolveLeagueData(int leagueDayNo, Action<LeagueResult> onComplete)
		{
			// 이미 진행중
			if (Player.IsLgDataResoving)
			{
				onComplete(null);
				return;
			}

			ResolveLeagueDataQuery resolveQuery = new ResolveLeagueDataQuery() { i_playerUid = Player.Id, i_leagueDayNo = leagueDayNo };
			resolveQuery.ExecuteAsync(this, () =>
			{
				Player.Money = resolveQuery.o_moneyResult;
				Player.LgScore = resolveQuery.o_lgScore;
				Player.LgScore2 = 0;
				Player.LgScoreTime = resolveQuery.o_lgScoreTime;
				//Player.LgScoreTime2 => 굳이 초기화할 필요없다.
				Player.LgTier = resolveQuery.o_lgNewTier;
				Player.LgTier2 = 0;
				Player.LgReward = 0;
				Player.LgRank = 0;
				Player.IsLgDataResoving = false;
				_resolveState = LgDataResolveState.Normal;

				bool justResolved = resolveQuery.o_error == 0;
				int resolveTierDelta = justResolved ? (resolveQuery.o_lgNewTier - resolveQuery.o_lgOldTier) : 0;
				LeagueResult result = new LeagueResult();
				result.Tier = resolveQuery.o_lgOldTier;
				result.NextTier = resolveQuery.o_lgNewTier;
				result.Rank = resolveQuery.o_lgRank;
				result.Prize = resolveQuery.o_lgReward;

				onComplete(result);
			});
		}
	}
}
