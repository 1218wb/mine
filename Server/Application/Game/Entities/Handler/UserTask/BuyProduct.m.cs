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
using Basis.Data;

namespace Application.Game.Entities
{
	public partial class UserTask
	{
		public void OnMessage(INotifier notifier, BuyProduct msg)
		{
			// 결제 검증 없이 상품 머니를 지급하는 개발용 경로. Live에서는 거부한다.
			if (Engine.Framework.Api.ServiceType == ServiceTypes.Live)
			{
				Api.ReturnError(notifier, Protocol.ErrorCode.NoPermission);
				return;
			}

			if(msg.TierNo > 0 && msg.TierNo != Player.LgTier)
			{
				msg.ErrorCode = Protocol.ErrorCode.LeagueTierNotMatch;
				notifier.Response(msg);
				return;
			}

			ShopDef shopDef = ShopCDB.Instance.GetDef(msg.Id);

			long basicRewards = shopDef.RewardMoney;

			var ev = SnippetsContainer.Instance.ShopBonusEvent;
			if (ev != null && ev.IsInTime(DateTime.Now, 10) && ev.MenuIds.Contains(msg.Id))
			{
				basicRewards = (long)Math.Round((double)basicRewards * ev.Multiple);
			}

			long totalRewards = basicRewards * (100 + shopDef.BonusRewardsPercent[Player.LgTier - 1]) / 100;

			UpdateMoneyQuery updateMoney = new UpdateMoneyQuery() { i_PlayerUid = Player.Id, i_MoneyDelta = totalRewards };
			GetPlayerGoodsQuery findPlayer = new GetPlayerGoodsQuery() { i_PlayerUid = Player.Id };

			updateMoney.OverrideExecute = () =>
			{
				updateMoney.Execute();
				
				findPlayer.Execute();
			};
			updateMoney.ExecuteAsync(this, () =>
			{
				Player.Money = findPlayer.o_Money;
				Player.Ruby = findPlayer.o_Ruby;
				Player.Lv = findPlayer.o_Lv;
				Player.Exp = findPlayer.o_Exp;

				msg.WealthStatus = BuildWealthStatus();
				msg.Rewards.Add(new Reward() { Type = 0, Cnt = totalRewards });

				// 룸에 있다면, Player Money를 갱신시켜 준다.
				if (RoomUid != 0)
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