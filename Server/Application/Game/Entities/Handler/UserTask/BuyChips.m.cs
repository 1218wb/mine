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
		public void OnMessage(INotifier notifier, BuyChips msg)
		{
			ShopDef shopDef = ShopCDB.Instance.GetDef(msg.ProductId);
			UpdateMoneyQuery query = new UpdateMoneyQuery();
			query.i_PlayerUid = this.Player.Id;
			query.i_MoneyDelta = shopDef.RewardMoney;

			query.ExecuteAsync(this, () =>
			{
				this.Player.Money += query.i_MoneyDelta;
				msg.PlayerStatus = this.BuildPlayerStatus();

				// 룸에 있다면, Player Money를 갱신시켜 준다.
				if (this.RoomUid != 0)
				{
					RoomRequest_UpdatePlayerMoney rr = new RoomRequest_UpdatePlayerMoney() { i_PlayerUid = Player.Id, i_RoomUid = RoomUid, i_UserToken = RoomUserToken, i_PlayerMoney = Player.Money };
					rr.DoRequest(this, () =>
					{
						notifier.Response(msg);
					});
				}
				else
				{
					notifier.Response(msg);
				}
			});
		}

	}
}