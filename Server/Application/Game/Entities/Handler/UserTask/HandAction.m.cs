using Basis.Data.Models;
using Engine.Database;
using Engine.Framework;
using Protocol.Entities;
using Protocol.Actions;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using RoomServer;
using RoomServer.HoldemLogic;
using Application.Game.Queries;
using Basis.CDB;
using Engine.Framework.Utils;
using Newtonsoft.Json;
using System.Diagnostics;

namespace Application.Game.Entities
{
	public partial class UserTask
	{
		internal static float Benchmark_MaxRoomRequest_Action = 0;
		//internal static float Benchmark_MaxRoomRequest_Action_MsgElapsed = 0;
		internal static string Benchmark_MaxRoomRequest_ActionDesc;
		DateTime benchmark_prevTime;

		public void OnMessage(INotifier notifier, HandAction msg)
		{
			if (this.RoomUid == 0)
			{
				Api.ReturnError(notifier, Protocol.ErrorCode.YouAreNotInTheRoom);
				return;
			}

			BeginResponse();

			RoomRequest_Action rr = new RoomRequest_Action();
			rr.i_RoomUid = this.RoomUid;
			rr.i_PlayerUid = this.Player.Id;
			rr.i_UserToken = this.RoomUserToken;
			rr.i_Nickname = this.Player.Nickname;
			rr.i_HandActionType = (HandActionTypes)msg.ActionType;
			rr.i_Money = msg.BetMoney;
			rr.i_IsAuto = msg.IsAuto;

			Stopwatch sw = new Stopwatch();
			sw.Start();

			rr.DoRequest(this, () =>
			{
				rr.endReqTime = DateTime.Now;
				sw.Stop();
				float elapsed = (float)sw.Elapsed.TotalSeconds;
				if (Benchmark_MaxRoomRequest_Action < elapsed) {
					Benchmark_MaxRoomRequest_Action = elapsed;
					//Benchmark_MaxRoomRequest_Action_MsgElapsed = Layer.currentElapsed.Value;
					string s1 = (rr.fetchTime - rr.reqTime).TotalSeconds.ToString("0.0000");
					string s2 = (rr.endExecTime - rr.reqTime).TotalSeconds.ToString("0.0000");
					string msg1 = Layer.currentElapsed.Value.ToString("0.0000");
					string s3 = (rr.endReqTime - rr.reqTime).TotalSeconds.ToString("0.0000");
					Benchmark_MaxRoomRequest_ActionDesc = $"f:{s1} e:{s2} msg:{msg1},{Layer.currentMsgLoop.Value} r:{s3} debug:{Layer.currentDebug}";
				}
				DateTime curTime = DateTime.Now;
				if (benchmark_prevTime.Second / 10 != curTime.Second / 10)
				{
					benchmark_prevTime = curTime;
					Benchmark_MaxRoomRequest_Action = elapsed;
					//Benchmark_MaxRoomRequest_Action_MsgElapsed = 0;
				}

				if (rr.o_ErrorCode == Protocol.ErrorCode.HandActionNoEffect)
				{
					msg.ErrorCode = Protocol.ErrorCode.HandActionNoEffect;
					notifier.Response(msg);
					EndResponse();
					return;
				}

				if(rr.o_ErrorCode != Protocol.ErrorCode.None)
				{
					Game.Api.ReturnError(notifier, rr.o_ErrorCode);
					EndResponse();
					return;
				}

				if(rr.o_IsPracticeMode)
				{
					msg.RoomStatus = rr.o_RoomStatus;
					msg.Money = this.Player.Money;
					if (rr.o_HistoryInfo != null)
						msg.HistoryInfo = rr.o_HistoryInfo;
					notifier.Response(msg);
					EndResponse();
					return;
				}

				int rewardExp = 0;
				int newLv = 0;
				int newExp = 0;
				// Hand통계 갱신
				bool saveMaxStats = false;

				if (rr.o_IsFirstSpent)
				{
					int stageId = rr.i_RoomUid / 10000;
					if (stageId > 0)
					{
						this.HandCntStats.StagePlays = this.HandCntStats.StagePlays.ResizeIfLess(stageId);
						this.HandCntStats.StagePlays[stageId - 1] += 1;
					}
					if(this.HandMaxStats.MaxStage < stageId)
					{
						this.HandMaxStats.MaxStage = stageId;
						saveMaxStats = true;
					}
				}
				if(rr.i_HandActionType == HandActionTypes.Fold)
				{
					this.HandCntStats.Folds += 1;
					this.HandCntStats.RoundFolds = this.HandCntStats.RoundFolds.Resize(4);
					this.HandCntStats.RoundFolds[toFourRoundsIdx(rr.o_RoomStatus.Round)] += 1;
				}

				long lvupRewards = 0;

				if (rr.i_HandActionType == HandActionTypes.Fold && rr.o_TotalSpent > 0)
				{
					Application.Game.Util.CalcLevelExp(this.Player, this.RoomUid / 10000, rr.o_TotalSpent, ExpGettingType.Fold, out rewardExp, out newLv, out newExp);

					for (int lv = this.Player.Lv + 1; lv <= newLv; lv++)
						lvupRewards += LevelCDB.Instance.GetDef(lv).Rewards;
				}
				
				UpdateMoneyQuery query = new UpdateMoneyQuery();
				query.i_PlayerUid = this.Player.Id;
				query.i_MoneyDelta = -rr.o_FixedMoney + lvupRewards;
				if (rewardExp > 0)
				{
					query.i_Lv = newLv;
					query.i_exp = newExp;
				}
				query.i_CntStatsJ = JsonConvert.SerializeObject(this.HandCntStats);
				if(saveMaxStats)
					query.i_MaxStatsJ = JsonConvert.SerializeObject(this.HandMaxStats);
#if false
				msg.RoomStatus = rr.o_RoomStatus;
				msg.Money = this.Player.Money;
				if (rr.o_HistoryInfo != null)
					msg.HistoryInfo = rr.o_HistoryInfo;
				notifier.Response(msg);
				EndResponse();
#else
				query.ExecuteAsync(this, () =>
				{
					this.Player.Money -= rr.o_FixedMoney + lvupRewards;
					if (this.Player.Money < 0)
					{
						//TODO: 로그
						this.Player.Money = 0;
					}

					if (rewardExp > 0)
					{
						this.Player.Lv = newLv;
						this.Player.Exp = newExp;
						Protocol.Sync.WealthInfo wealthInfo = new Protocol.Sync.WealthInfo();
						wealthInfo.WealthStatus = BuildWealthStatus();
						notifier.Notify(wealthInfo);
					}

					msg.RoomStatus = rr.o_RoomStatus;
					msg.Money = this.Player.Money;
					if (rr.o_HistoryInfo != null)
						msg.HistoryInfo = rr.o_HistoryInfo;
					notifier.Response(msg);
					EndResponse();
				});
#endif
			});
		}

		int toFourRoundsIdx(int round)
		{
			if (round <= (int)Round.Preflop)
				return 0;
			if (round == (int)Round.Flop)
				return 1;
			if (round == (int)Round.River)
				return 2;
			return 3;
		}
	}
}