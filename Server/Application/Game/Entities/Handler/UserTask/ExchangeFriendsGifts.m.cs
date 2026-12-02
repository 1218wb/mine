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

namespace Application.Game.Entities
{
	public partial class UserTask
	{
		public void OnMessage(INotifier notifier, ExchangeFriendsGifts msg)
		{
			if (Player.LgTier <= 0 || MiscCDB.Instance.FriendsGiftBonusPercent.Length < Player.LgTier)
			{
				Game.Api.ReturnError(notifier, Protocol.ErrorCode.LogicError, "Invalid League Tier");
				return;
			}
			DateTime curTime = ServerClock.Time;
			int contentDayNo = ServerClock.ContentTime.DayOfYear;

			int oldGiftsRecv = this.Player.FrGiftsRecv;
			if (this.Player.FrGiftsRecvDay != contentDayNo)
				oldGiftsRecv = 0;
			int canGiftsRecv = Math.Max(0, MiscCDB.Instance.FriendsGiftsLimit[Player.LgTier-1] - oldGiftsRecv);
			foreach (var entry in msg.Entries)
			{
				if (entry.TakeCnt > canGiftsRecv)
				{
					entry.TakeCnt = canGiftsRecv;
					canGiftsRecv = 0;
				}
				else
				{
					canGiftsRecv -= entry.TakeCnt;
				}
			}

			GiftsExchangeQuery query = new GiftsExchangeQuery() { i_PlayerUid = this.Player.Id, i_Entries= msg.Entries, io_Results = msg.Results };
			query.i_basicRewards = MiscCDB.Instance.FriendsGift;
			query.i_rewardBonusPercent = MiscCDB.Instance.FriendsGiftBonusPercent[Player.LgTier - 1];
			query.i_curTime = curTime;
			query.i_contentDayNo = contentDayNo;
			query.i_oldGiftsRecv = oldGiftsRecv;
			

			query.ExecuteAsync(this, () =>
			{
				int totalTake = 0;
				foreach (var result in query.io_Results)
					totalTake += result.TakeCnt;

				this.Player.Money += query.o_totalRewards;
				this.Player.FrGiftsRecv = query.o_newGiftsRecv;
				this.Player.FrGiftsRecvDay = contentDayNo;

				var wealthInfo = new Protocol.Sync.WealthInfo() { WealthStatus = BuildWealthStatus() };
				notifier.Notify(wealthInfo);

				msg.TotalRewards = query.o_totalRewards;
				msg.NewGiftsRecv = this.Player.FrGiftsRecv;
				msg.NewGiftsRecvDay = this.Player.FrGiftsRecvDay;

				notifier.Response(msg);
			});
			
		}
	}
}