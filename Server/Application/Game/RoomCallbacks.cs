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
	public static class RoomCallbacks
	{
		/// <summary>
		/// Room멤버에게 Noti전송
		/// </summary>
		public static void OnRoomNotify(int playerUid, ISerializer serializer, bool doNotDefer)
		{
			// 1. 쓰레드안전성 확인. RoomNotify호출은 UserTask.Parallel, LayerUpdate 쓰레드로부터 발생.
			// 2. doNotDefer가 true인 경우 - msg를 공유하므로 먼저 스트림으로 변환해야 한다.
			//MemoryStream stream = new MemoryStream();
			MemoryStream stream = Engine.Framework.Api.RmsMgr.GetStream();
			serializer.Serialize(stream);

			UserTask userTask = Entities.UserTask.FindLoginUser(playerUid)?._userTask;
			if (userTask != null)
			{
				userTask.PostMessage(() =>
				{
					if (doNotDefer)
					{
							userTask.AddRoomNoti(stream);
						//else
						//	Console.WriteLine("No userTask.");
					
						//MemoryStream stream = new MemoryStream();
						//serializer.Serialize(stream);
						//agent.Notify(stream);
					}
					else
					{
						//MemoryStream stream = new MemoryStream();
						//serializer.Serialize(stream);
						if (userTask != null)
							userTask.AddRoomNoti(stream);
						else
							Console.WriteLine("No userTask.");
						//agent.Write(serializer);
					}
				});
			}
		}

		public static void OnRoomNotifyAll(int[] playerUids, ISerializer serializer, int debug)
		{
			// 1. 쓰레드안전성 확인. RoomNotify호출은 UserTask.Parallel, LayerUpdate 쓰레드로부터 발생.

			// 기존: 스트림 하나를 모든 수신자에게 공유해, 각 연결의 전송 스레드가 같은 Position을 Seek/CopyTo 하면서
			//       수신자 일부가 빈·잘린 패킷을 받을 수 있었다(#10).
			// 변경: 한 번만 직렬화해 byte[]로 만들고, 수신자마다 그 배열을 감싼 읽기 전용 스트림을 따로 넘긴다.
			byte[] bytes;
			using (MemoryStream stream = Engine.Framework.Api.RmsMgr.GetStream())
			{
				serializer.Serialize(stream);
				bytes = stream.ToArray();
			}

			foreach (int playerUid in playerUids)
			{
				UserTask userTask = Entities.UserTask.FindLoginUser(playerUid)?._userTask;
				if (userTask != null)
				{
					// writable=false, publiclyVisible=true (Tcp 쪽에서 GetBuffer를 쓰더라도 안전)
					userTask.AddRoomNoti(new MemoryStream(bytes, 0, bytes.Length, false, true), debug);
					//agent.Write(serializer);

				}
			}
		}

		/// <summary>
		/// 룸 유저를 쫓아낸다.
		/// </summary>
		/// <param name="playerUid"></param>
		/// <param name="disconnect">false면 로비로 쫓음. true면 접속을 끊음</param>
		public static void OnRoomKickOut(int playerUid, int playerToken, bool disconnect)
		{
			TcpAgent agent = Entities.UserTask.FindLoginUser(playerUid);
			
			if (agent != null)
			{
				UserTask userTask = agent._userTask;
				if (userTask != null && userTask.RoomUid != 0 && userTask.RoomUserToken == playerToken)
				{
					if (disconnect)
						agent.Disconnect();
					else
						userTask.ExitRoomByServer();
				}
			}
				
		}

		public static void OnRoomSpendMoney(RoomServer.RoomSpentMoneySaveContext ctx)
		{
			// ((RoomServer Thread))
			Debug.Assert(ctx.SpentChips > 0);

			Entities.UserTask task = Entities.UserTask.FindLoginUser(ctx.PlayerUid)?._userTask;

			// Hand통계 갱신
			PlayerHandCntStats cntStats = null;
			PlayerHandMaxStats maxStats = null;
			bool saveMaxStats = false;

			if (task != null)
			{
				if (ctx.isFirstSpent && ctx.StageId > 0)
				{
					cntStats = task.HandCntStats;
					maxStats = task.HandMaxStats;
					cntStats.StagePlays = cntStats.StagePlays.ResizeIfLess(ctx.StageId);
					cntStats.StagePlays[ctx.StageId - 1] += 1;
					if (maxStats.MaxStage < ctx.StageId)
					{
						saveMaxStats = true;
						maxStats.MaxStage = ctx.StageId;
					}
				}
			}

			UpdateMoneyQuery query = new UpdateMoneyQuery();
			query.i_PlayerUid = ctx.PlayerUid;
			query.i_MoneyDelta = -ctx.SpentChips;
			if(cntStats != null)
				query.i_CntStatsJ = JsonConvert.SerializeObject(cntStats);
			if(maxStats != null && saveMaxStats)
				query.i_MaxStatsJ = JsonConvert.SerializeObject(maxStats);

			query.ExecuteAsync(task??Engine.Framework.Api.EH, () =>
			{
				if (task != null)
				{
					task.PostMessage(() =>
					{
						if (query.HasError)
						{
							Game.Api.ReturnError(task.Client, query.Error, query.ErrorDesc);
							return;
						}
						task.Player.Money -= ctx.SpentChips;
						Protocol.Sync.WealthInfo msg = new Protocol.Sync.WealthInfo();
						msg.WealthStatus = task.BuildWealthStatus();
						task.Client.Notify(msg);
					});
				}
			});
		}

		public static void OnRoomLose(RoomServer.RoomResultSaveContext ctx)
		{
			Entities.UserTask task = Entities.UserTask.FindLoginUser(ctx.PlayerUid)?._userTask;
			if(task != null && ctx.TotalSpent > 0)
			{
				int rewardExp = 0;
				int newLv = 0;
				int newExp = 0;
				Application.Game.Util.CalcLevelExp(task.Player, ctx.StageId, ctx.TotalSpent, ExpGettingType.Lose, out rewardExp, out newLv, out newExp);

				long lvupRewards = 0;
				for (int lv = task.Player.Lv + 1; lv <= newLv; lv++)
					lvupRewards += LevelCDB.Instance.GetDef(lv).Rewards;

				// Hand통계 갱신
				task.HandCntStats.Loses += 1;
				bool saveMaxStats = false;
				if (task.HandMaxStats.BestHScore < ctx.HandScore)
				{
					saveMaxStats = true;
					task.HandMaxStats.BestHScore = ctx.HandScore;
					task.HandMaxStats.BestHCards = ctx.HandCardBits;
				}
				if (rewardExp > 0 || saveMaxStats || lvupRewards > 0)
				{
					// 획득 경험치 저장			
					UpdateMoneyQuery query = new UpdateMoneyQuery();
					query.i_PlayerUid = ctx.PlayerUid;
					query.i_MoneyDelta = lvupRewards;
					query.i_Lv = newLv;
					query.i_exp = newExp;
					// 통계저장
					query.i_CntStatsJ = JsonConvert.SerializeObject(task.HandCntStats);
					if (saveMaxStats)
						query.i_MaxStatsJ = JsonConvert.SerializeObject(task.HandMaxStats);

					query.ExecuteAsync(task, () =>
					{
						if (query.HasError)
						{
							return;
						}
						task.Player.Lv = newLv;
						task.Player.Exp = newExp;
						task.Player.Money += lvupRewards;
						Protocol.Sync.WealthInfo wealthInfo = new Protocol.Sync.WealthInfo();
						wealthInfo.WealthStatus = task.BuildWealthStatus();
						task.Client.Notify(wealthInfo);
					});
						
				}
			}
		}

		// 언콜드 벳 반환(아무도 콜하지 않은 베팅분)을 계정 머니에 되돌린다.
		// 승리가 아니므로 승리 횟수·경험치·리그 획득 머니에는 넣지 않는다.
		public static void OnRoomRefund(RoomServer.RoomResultSaveContext ctx)
		{
			if (ctx.RefundChips <= 0)
				return;

			Entities.UserTask task = Entities.UserTask.FindLoginUser(ctx.PlayerUid)?._userTask;

			UpdateMoneyQuery query = new UpdateMoneyQuery();
			query.i_PlayerUid = ctx.PlayerUid;
			query.i_MoneyDelta = ctx.RefundChips;

			query.ExecuteAsync(task ?? Engine.Framework.Api.EH, () =>
			{
				if (query.HasError)
					return;
				if (task != null)
				{
					task.Player.Money += ctx.RefundChips;
					Protocol.Sync.WealthInfo wealthInfo = new Protocol.Sync.WealthInfo();
					wealthInfo.WealthStatus = task.BuildWealthStatus();
					task.Client.Notify(wealthInfo);
				}
			});
		}

		public static void OnRoomWin(RoomServer.RoomResultSaveContext ctx)
		{
			// ((RoomLayer))

			Entities.UserTask task = Entities.UserTask.FindLoginUser(ctx.PlayerUid)?._userTask;
			int rewardExp = 0;
			int newLv = 0;
			int newExp = 0;
			long lvupRewards = 0;
			PlayerHandCntStats cntStats = null;
			PlayerHandMaxStats maxStats = null;
			bool saveMaxStats = false;
			if (task != null)
			{
				Application.Game.Util.CalcLevelExp(task.Player, ctx.StageId, ctx.TotalSpent, ExpGettingType.Win, out rewardExp, out newLv, out newExp);
				
				for (int lv = task.Player.Lv + 1; lv <= newLv; lv++)
					lvupRewards += LevelCDB.Instance.GetDef(lv).Rewards;

				// Hand통계 갱신
				cntStats = task.HandCntStats;
				maxStats = task.HandMaxStats;
				task.HandCntStats.Wins += 1;
				
				if (maxStats.BestHScore < ctx.HandScore)
				{
					saveMaxStats = true;
					maxStats.BestHScore = ctx.HandScore;
					maxStats.BestHCards = ctx.HandCardBits;
				}
				if(maxStats.MaxWinChips < ctx.WinChips)
				{
					saveMaxStats = true;
					maxStats.MaxWinChips = ctx.WinChips;
				}
			}

			// 획득 Money 저장	
			UpdateMoneyQuery query = new UpdateMoneyQuery();
			query.i_PlayerUid = ctx.PlayerUid;
			query.i_MoneyDelta = ctx.WinChips + lvupRewards;
			if (rewardExp > 0)
			{
				query.i_Lv = newLv;
				query.i_exp = newExp;
			}
			// 통계저장
			if (task != null)
			{
				query.i_CntStatsJ = JsonConvert.SerializeObject(task.HandCntStats);
				if (saveMaxStats)
					query.i_MaxStatsJ = JsonConvert.SerializeObject(task.HandMaxStats);
			}

			query.ExecuteAsync(task ?? Engine.Framework.Api.EH, () =>
			{ //((QueryLayer))
				if (query.HasError)
				{
					return;
				}
				if (task != null)
				{
					if (rewardExp > 0)
					{
						task.Player.Lv = newLv;
						task.Player.Exp = newExp;
					}
					task.Player.Money += ctx.WinChips + lvupRewards;


					Protocol.Sync.WealthInfo wealthInfo = new Protocol.Sync.WealthInfo();
					wealthInfo.WealthStatus = task.BuildWealthStatus();
					task.Client.Notify(wealthInfo);
				}

				// 리그서버 통신
				LeagueRequest_WinMoney leagueReq = new LeagueRequest_WinMoney() { i_PlayerUid = ctx.PlayerUid, i_WinMoney = ctx.WinChips };
				leagueReq.Send(() =>
				{ //((LeagueLayer))

					if (leagueReq.o_ErrorCode != ErrorCode.None)
						return;

					// 정산중인가
					if (leagueReq.o_IsSettleMode)
					{
						long finalScore = leagueReq.o_FinalScore;
						UpdateLeagueDataQuery updateLeagueDataQuery = new UpdateLeagueDataQuery() { i_playerUid = ctx.PlayerUid, i_alwaysIntoScore2 = true, i_Score = finalScore, i_scoreTime = leagueReq.o_TimeStamp };
						updateLeagueDataQuery.ExecuteAsync(task ?? Engine.Framework.Api.EH, () =>
						{//((QueryLayer))
						if (task != null)
							{
								task.Player.LgScore2 = finalScore;
								task.Player.LgScoreTime2 = leagueReq.o_TimeStamp;
							}
						});
					}
					// 일반상태인가
					else
					{
						// 리그컬럼 업데이트
						UpdateLeagueDataQuery updateLeagueDataQuery = new UpdateLeagueDataQuery()
						{
							i_playerUid = ctx.PlayerUid,
							i_Score = leagueReq.o_FinalScore,
							i_scoreTime = leagueReq.o_TimeStamp
						};

						updateLeagueDataQuery.ExecuteAsync(task ?? Engine.Framework.Api.EH, () =>
						{//((QueryLayer))

							Protocol.Sync.LeagueInfo msg = new Protocol.Sync.LeagueInfo();
							msg.ZoneStatus = leagueReq.o_ZoneStatus;
							//if(hasResolved)
							//	msg.ResolvedPlayerUid = playerUid;

							if (task != null)
							{
								Debug.Assert(task._resolveState != UserTask.LgDataResolveState.Unknwon);
								if (task._resolveState ==  UserTask.LgDataResolveState.NeedResolve)
								{
									task.Player.LgScore2 = leagueReq.o_FinalScore;
									task.Player.LgScoreTime2 = leagueReq.o_TimeStamp;
								}
								else
								{
									task.Player.LgScore = leagueReq.o_FinalScore;
									task.Player.LgScoreTime = leagueReq.o_TimeStamp;
								}
								task.Client.Notify(msg);
							}

							Protocol.Sync.LeaguePartialInfo msg2 = new Protocol.Sync.LeaguePartialInfo();
							msg2.ZoneStatus = leagueReq.o_ZoneStatusPartial;
							
							// zone참가자들에게 모두 발송
							foreach (var zonePlayer in msg2.ZoneStatus.ZonePlayers)
							{
								if (zonePlayer.PlayerUid == ctx.PlayerUid)
									continue;
								Entities.UserTask userTask = Entities.UserTask.FindLoginUser(zonePlayer.PlayerUid)?._userTask;
								if (userTask != null)
									userTask.Client.Notify(msg2);
							}
						});
					}
				});

			});
		}
		
	}
}
