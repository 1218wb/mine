using Basis.CDB;
using Game.Entity;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace Game.View.GUI
{

	public class RoomBuyInProcess
	{

		public bool IsProgressing { get; private set; }
		
		public void TryBuyInOrShop(int stageId, bool isSitting, Action<long, bool, int> onBuyInFinished/*BuyInAmount, IsAutoBuyIn, SeatIdx*/)
		{
			if (IsProgressing)
				return;
			IsProgressing = true;

			StageDef stageDef = StageCDB.Instance.GetDef(stageId);

			// 돈이 부족하면 상점
			if (PlayerManager.Instance.PlayerStatus.Money < stageDef.MinBuyIn)
			{
				NetGetShopStatus net = new NetGetShopStatus();
				net.Send(() =>
				{
					GuiManager.Instance.ShowPopup(UiId.ShopPopupUi, new ShopPopupUiParam(net.msg.LgTierNo)).SetResultCb<UiResult>(uiResult =>
					{
						// 구매하여 돈이 넘쳐나는 경우 바이인 창.

						// 이때 자동 BuyIn이 켜져 있는 경우, 서버에서 자동 BuyIn을 시도 했다.
						if (DeviceConfig.Instance.AutoReBuy || DeviceConfig.Instance.AutoTopOff)
						{
							letServerAutoBuyIn(isSitting, onBuyInFinished);
							return;
						}
						
						if (PlayerManager.Instance.PlayerStatus.Money >= stageDef.MinBuyIn && GuiManager.Instance.GetCurrMainUiId() == UiId.RoomMainUi)
						{
							showBuyInUi(stageDef, isSitting, onBuyInFinished);
						}
						else // 구매 취소, 실패하면 콜백 리턴.
						{
							IsProgressing = false;
							onBuyInFinished(0, false, -1);
						}
					});
				});
			}
			else
			{
				if (DeviceConfig.Instance.AutoReBuy || DeviceConfig.Instance.AutoTopOff)
				{
					// AutoBuyIn인 경우 이곳이 호출될리 없다.
				}
				else
				{
					// 돈이 충분하면 바이인 창.
					showBuyInUi(stageDef, isSitting, onBuyInFinished);
				}
			}
			
		}

		void letServerAutoBuyIn(bool isSitting, Action<long, bool, int> onBuyInFinished/*BuyInAmount*/)
		{
			//게임 상황에 따라 BuyIn된 금액이 올 수도, 매치가 시작되어 안올 수도 있다.
			NetRoomBuyIn net = new NetRoomBuyIn(0, isSitting);
			net.Send(() =>
			{
				IsProgressing = false;
				onBuyInFinished(net.msg.ResultChips, true, net.msg.SeatIdx);
			},
			(error) =>
			{
				IsProgressing = false;
				onBuyInFinished(0, false, -1);

				return NetResult.Default;
			}
			);
		}

		void showBuyInUi(StageDef stageDef, bool isSitting, Action<long, bool, int> onBuyInFinished/*BuyInAmount*/)
		{
			var uiParam = new BuyInPopupUiParam() { SB = stageDef.SmallBlind, MinBuyIn = stageDef.MinBuyIn, MaxBuyIn = stageDef.MaxBuyIn };
			GuiManager.Instance.ShowPopup(UiId.BuyInPopupUi, uiParam).SetResultCb<BuyInPopupUiResult>(uiResult =>
			{
				if (uiResult.btId == ButtonId.OK && GuiManager.Instance.GetCurrMainUiId() == UiId.RoomMainUi)
				{
					NetRoomBuyIn net = new NetRoomBuyIn(uiResult.BuyInAmount, isSitting);
					net.Send(() =>
					{
						IsProgressing = false;
						onBuyInFinished(net.msg.ResultChips, false, net.msg.SeatIdx);
					},
					(error) =>
					{
						IsProgressing = false;
						onBuyInFinished(0, false, net.msg.SeatIdx);
						return NetResult.Default;
					});
				}
				else
				{
					IsProgressing = false;
					onBuyInFinished(0, false, -1);
				}
			});
		}
	}

}