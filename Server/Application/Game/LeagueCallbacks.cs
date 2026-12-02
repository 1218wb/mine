using Application.Game.Entities;
using Application.Game.Queries;
using Basis.CDB;
using Basis.Data.Models;
using Engine.Framework;
using Engine.Framework.Utils;
using League;
using Newtonsoft.Json;
using Protocol;
using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using System.Xml;

namespace Application.Game
{
	public static class LeagueCallbacks
	{
		public static void OnLeagueCollectPlayers(int dayNo)
		{
			DateTime leagueBeginTime = League.Api.LeagueDayNoToDate(dayNo);
			var task = new Engine.Framework.Task(Engine.Framework.Singleton<LeagueLayer>.Instance);
			task.PostMessage(() =>
			{
				LeagueRequest_InsertPlayers req = new LeagueRequest_InsertPlayers();

				lock (Entities.UserTask._loginUsers)
				{
					foreach (var loginUser in Entities.UserTask._loginUsers)
					{
						var userTask = loginUser.Value._userTask;
						if (userTask == null)
							continue;
						var player = userTask.Player;
						League.Entities.ZPlayer zonePlayer = new League.Entities.ZPlayer();
						zonePlayer.PlayerUid = player.Id;
						zonePlayer.Nickname = player.Nickname;
						PlayerProfile profile = JsonConvert.DeserializeObject<PlayerProfile>(player.ProfileJ);
						zonePlayer.PortraitNo = profile.PortraitNo;
						zonePlayer.FbUserId = profile.FbUserId;

						// 리그 시작 시각 이전의 Score2는 의미가 없다. (복구 고려할 필요 없다. 보상은 이미 끝난 시점이다)
						if (player.LgScoreTime2 < leagueBeginTime)
						{
							zonePlayer.Score = 0;
							zonePlayer.ScoreTime = leagueBeginTime.Ticks;
							player.LgScore2 = 0;
							player.LgScoreTime2 = leagueBeginTime;
						}
						else
						{
							zonePlayer.Score = player.LgScore2;
							zonePlayer.ScoreTime = player.LgScoreTime2.Ticks;
						}
						// UserTask는 DB의 갱신된 TierNo2를 아직 읽어오지 않았을 때이므로
						// 결정할 수 없다. League서버내에서 방금전 결산내용을 토대로 직접 지정해야 할 것이다.
						// 단, 결산목록에 없을 수 있는 유저(결산 진행중 로그인한 유저)는 League서버에 등록되지 않았으므로 이전(아마도 어제 이전)에 결정된 Tier2를 기본값으로 넣어준다.
						zonePlayer.TierNo = Math.Max(1, player.LgTier2 == 0 ? player.LgTier : player.LgTier2);
						zonePlayer.ZoneIdx = -1;
						req.i_players.Add(zonePlayer);
					}
				}

				req.Send();
			});
		}


		public static void OnNotifyPlayersSettlementBeginEnd(bool isBegin, int leagueDayNo)
		{
			lock (Entities.UserTask._loginUsers)
			{
				foreach (var loginUser in Entities.UserTask._loginUsers.Values)
				{
					var task = loginUser._userTask;
					if (task == null)
						continue;

					task.PostMessage(() =>
					{
						if (isBegin)
						{
							Protocol.Sync.LeagueSettleBegin msg = new Protocol.Sync.LeagueSettleBegin();
							task.Client.Notify(msg);
						}
						else
						{
							Protocol.Sync.LeagueSettleEnd msg = new Protocol.Sync.LeagueSettleEnd();
							msg.LeagueBeginTime = League.Api.LeagueDayNoToDate(leagueDayNo).Ticks;
							msg.LeagueEndTime = League.Api.LeagueEndTime(leagueDayNo).Ticks;

							task.TryResolveLeagueData(leagueDayNo, (leagueResult) =>
							{
								if (task.RoomUid == 0)
								{
									LeagueRequest_ZoneStatus req = new LeagueRequest_ZoneStatus() { i_PlayerUid = task.Player.Id };
									req.Send(() =>
									{
										msg.ZoneStatus = req.o_ZoneStatus;
										if (leagueResult != null)
											msg.LeagueResult = leagueResult;
										task.Client.Notify(msg);
									});
								}
								else
								{
									task.Client.Notify(msg);
									// 룸 참가유저들은 퇴장할때 보내도록 한다.
									task.NeedSendZoneStatus = true;
								}
							});
						}
					});
				}
			}
		}

		public static void OnSaveLeagueReward(LeagueResultSaveContext ctx)
		{
			Entities.UserTask task = Entities.UserTask.FindLoginUser(ctx.playerUid)?._userTask;
			PlayerHandMaxStats maxStats = null;
			bool saveMaxStats = false;
			if (task != null)
			{
				maxStats = task.HandMaxStats;
				if (maxStats.MaxLeague < ctx.nextTier)
				{
					maxStats.MaxLeague = ctx.nextTier;
					saveMaxStats = true;
				}
				if (maxStats.MaxPrize < ctx.reward)
				{
					maxStats.MaxPrize = ctx.reward;
					saveMaxStats = true;
				}
				//maxStats.MaxRanks = maxStats.MaxRanks.ResizeIfLess(ctx.oldTier);
				//if (maxStats.MaxRanks[ctx.oldTier - 1] > ctx.rank)
				//{
				//	maxStats.MaxRanks[ctx.oldTier - 1] = ctx.rank;
				//	saveMaxStats = true;
				//}
			}

			SaveLeagueRewardQuery query = new SaveLeagueRewardQuery() { i_PlayerUid = ctx.playerUid, i_Reward = ctx.reward, i_Rank = ctx.rank, i_RewardDayNo = ctx.rewardDayNo, i_NextTier = ctx.nextTier };
			if (saveMaxStats)
				query.i_MaxStatsJ = JsonConvert.SerializeObject(maxStats);

			query.ExecuteAsync(Engine.Framework.Api.EH);
		}

	}
}
