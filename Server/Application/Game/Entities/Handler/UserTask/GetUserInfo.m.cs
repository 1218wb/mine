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
using Newtonsoft.Json;

namespace Application.Game.Entities
{
	public partial class UserTask
	{
		public void OnMessage(INotifier notifier, GetUserInfo msg)
		{
			if(msg.PlayerUid == this.Player.Id)
			{
				msg.Nickname = this.Player.Nickname;
				msg.ProfileJ = this.Player.ProfileJ;
				msg.Money = this.Player.Money;
				msg.Lv = this.Player.Lv;
				msg.HandCntStatsJ = JsonConvert.SerializeObject(this.HandCntStats);
				msg.HandMaxStatsJ = JsonConvert.SerializeObject(this.HandMaxStats);
				msg.LeagueScore = this.Player.LgTier2 == 0 ? this.Player.LgScore : this.Player.LgScore2;
				notifier.Response(msg);
				return;
			}

			GetUserInfoQuery query = new GetUserInfoQuery() { i_MyUid = this.Player.Id, i_TargetUid = msg.PlayerUid };
			query.ExecuteAsync(this, () =>
			{
				msg.Nickname = query.o_Nickname;
				msg.Lv = query.o_Lv;
				msg.Money = query.o_Money;
				msg.ProfileJ = query.o_ProfileJ;
				msg.HandCntStatsJ = query.o_HandCntStatsJ;
				msg.HandMaxStatsJ = query.o_HandMaxStatsJ;
				msg.LeagueScore = query.o_LgScore;
				msg.LeagueTierNo = query.o_LgTier;
				msg.FriendState = (int)query.o_FriendStateEx;
				msg.FriendRemoveTime = query.o_FriendRemoveTime.Ticks;
				notifier.Response(msg);
			});
			
			
		}

	}
}