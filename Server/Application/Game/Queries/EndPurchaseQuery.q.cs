using Basis.CDB;
using Basis.Data;
using Basis.Data.Models;
using MySql.Data.MySqlClient;
using Newtonsoft.Json;
using System;
using System.Collections.Generic;
using System.Data;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace Application.Game.Queries
{
	/// <summary>
	/// 구매종료 및 상품 지급
	/// </summary>
	public class EndPurchaseQuery : Engine.Database.Driver.Query
	{
		public int i_PlayerId;
		public int i_PurchaseId;
		public ShopCDB i_ShopCDB;

		public long o_MoneyDelta;

		public override void Execute()
		{
			var mySql = Engine.Database.Driver.GetSession("Game") as Engine.Database.Sessions.MySql;
			var command = mySql.CreateCommand();

			int lgTier = 1;
			int menuId = 0;
			command.CommandText = $@"SELECT State, ShopId, LgTier FROM purchases WHERE Id={i_PurchaseId} AND PlayerId={i_PlayerId}";
			using (var reader = command.ExecuteReader())
			{
				if (!reader.Read())
				{
					SetError((int)Protocol.ErrorCode.PurchaseIdNotFound);
					return;
				}

				PurchaseState oldState = (PurchaseState)reader.GetInt32(0);
				menuId = reader.GetInt32(1);
				lgTier = reader.GetInt32(2);

				if (oldState != PurchaseState.HasReceipt)
				{
					SetError((int)Protocol.ErrorCode.PurchaseStateWrong);
					return;
				}
			}
			// 상품 지급 (리그 보너스 포함)
			ShopDef shopDef = i_ShopCDB.GetDef(menuId);

			if (lgTier > shopDef.BonusRewardsPercent.Length)
				lgTier = shopDef.BonusRewardsPercent.Length;
			if (lgTier < 1)
				lgTier = 1;

			long basicRewards = shopDef.RewardMoney;
			var ev = SnippetsContainer.Instance.ShopBonusEvent;
			if (ev != null && ev.IsInTime(DateTime.Now, 10) && ev.MenuIds.Contains(menuId))
			{
				basicRewards = (long)Math.Round((double)basicRewards * ev.Multiple);
			}
			long totalRewards = shopDef.RewardMoney * (100 + shopDef.BonusRewardsPercent[lgTier - 1]) / 100;
			o_MoneyDelta = totalRewards;

			UpdateMoneyQuery updateMoney = new UpdateMoneyQuery() { i_PlayerUid = i_PlayerId, i_MoneyDelta = totalRewards, i_PurchasingId = 0 };
			updateMoney.Execute();

			command.CommandText = $@"UPDATE purchases SET State={(int)PurchaseState.RewardsCompleted}, Rewards='{totalRewards}', EndTime=CURRENT_TIMESTAMP WHERE Id={i_PurchaseId} AND PlayerId={i_PlayerId}";
			int ret = command.ExecuteNonQuery();
			if (ret != 1)
			{
				SetError((int)Protocol.ErrorCode.DbInsertFail);
				return;
			}

			// Player테이블의 '구매중ID' 제거
			command.CommandText = $@"UPDATE Players SET PurchasingId=0 WHERE id={i_PlayerId} AND PurchasingId!=0";
			ret = command.ExecuteNonQuery();
			if (ret != 1)
			{
				SetError((int)Protocol.ErrorCode.DbInsertFail);
				return;
			}
		}
	}
}
