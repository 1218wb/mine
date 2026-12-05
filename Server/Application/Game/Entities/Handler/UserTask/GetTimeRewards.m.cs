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
using static Engine.Database.Driver;
using Basis.CDB;
using Basis.Data;

namespace Application.Game.Entities
{
	public partial class UserTask
	{
		/// <summary>
		/// [Collect] 클릭으로 얻는 시간보상
		/// </summary>
		/// <param name="notifier"></param>
		/// <param name="msg"></param>
		public void OnMessage(INotifier notifier, GetTimeRewards msg)
		{
			DateTime now = ServerClock.Time;
			DateTime nextTime = now + TimeSpan.FromHours(MiscCDB.Instance.TimeRewardsPeriodHours);

			if (now < this.Player.FreeGiftTime)
			{
				Game.Api.ReturnError(notifier, Protocol.ErrorCode.ItsNotTheTime);
				return;
			}
			if(Player.LgTier<=0|| MiscCDB.Instance.TimeRewardsBonusPercent.Length < Player.LgTier)
			{
				Game.Api.ReturnError(notifier, Protocol.ErrorCode.LogicError, "Invalid League Tier");
				return;
			}
			long basicRewards = MiscCDB.Instance.TimeRewardsValue;
			var ev = SnippetsContainer.Instance.CollectBonusEvent;
			if (ev != null && ev.IsInTime(DateTime.Now, 10))
			{
				basicRewards = (long)Math.Round((double)basicRewards * ev.Multiple);
			}
			long bonusRewards = basicRewards * MiscCDB.Instance.TimeRewardsBonusPercent[Player.LgTier-1] / 100;
			long totalRewards = basicRewards + bonusRewards;

			UpdateMoneyQuery query = new UpdateMoneyQuery();
			query.i_PlayerUid = this.Player.Id;
			query.i_MoneyDelta = totalRewards;
			query.i_FreeGiftTime = nextTime;
			// 연타로 응답 전에 두 번 요청하면 메모리의 FreeGiftTime이 아직 갱신되지 않아 둘 다 통과한다.
			// DB에서 'FreeGiftTime <= now'일 때만 갱신하고, 영향 행이 없으면 ItsNotTheTime으로 실패시킨다.
			query.i_RequireFreeGiftTimeBefore = now;

			query.ExecuteAsync(this, ()=>
			{
				this.Player.Money += totalRewards;
				this.Player.FreeGiftTime = nextTime;

				PlayerStatus ps = BuildPlayerStatus();
				Protocol.Sync.PlayerInfo playerInfo = new Protocol.Sync.PlayerInfo() { PlayerStatus = ps };
				notifier.Notify(playerInfo);

				msg.BasicRewards = basicRewards;
				msg.BonusRewards = bonusRewards;
				notifier.Response(msg);
			});
			
		}

	}
}