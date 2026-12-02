using Game.Entity;
using Game.View.GUI;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace Game.View
{
	public static class ViewHelper
	{
		public static void ShowUserPopupUiDefered(int playerUid, bool forceHideAddFriendBt = false)
		{
			GetUserInfoUiContextDefered(playerUid, forceHideAddFriendBt, context =>
			{
				var uiParam = new UserInfoPopupUiParam() { Context = context };

				GuiManager.Instance.ShowPopup(UiId.UserInfoPopupUi, uiParam);
			});
		}

		

		public static void ShowRoomUserPopupUiDefered(int curPosition, int playerUid, GetPrevNextPlayerIdCb onGetPrevNextPlayerId)
		{
			if (GuiManager.Instance.FindUi(UiId.UserInfoRoomPopupUi))
				return;

			GetUserInfoUiContextDefered(playerUid, false, context =>
			{
				var uiParam = new UserInfoRoomPopupUiParam() { CurPosition = curPosition, Context = context, OnGetPrevNextPlayerId = onGetPrevNextPlayerId };

				GuiManager.Instance.ShowPopup(UiId.UserInfoRoomPopupUi, uiParam);
			});
		}

		public static void GetUserInfoUiContextDefered(int playerId, bool forceHideAddFrendBt, Action<UserInfoUiContext> onComplete)
		{
			NetGetUserInfo net = new NetGetUserInfo(playerId);
			net.Send(() =>
			{
				var context = new UserInfoUiContext();

				context.IsMe = (playerId == PlayerManager.Instance.PlayerStatus.Uid);

				if (context.IsMe)
				{
					context.LeagueTierNo = LeagueManager.Instance.ZoneStatus.TierNo;
				}
				else
				{

					context.LeagueTierNo = net.msg.LeagueTierNo;
					context.FriendState = (FriendStatesEx)net.msg.FriendState;
					context.FriendRemoveTime = new DateTime(net.msg.FriendRemoveTime);
				}

				context.PlayerId = playerId;
				context.Nickname = net.msg.Nickname;
				context.Lv = net.msg.Lv;
				context.Money = net.msg.Money;
				context.LeagueScore = net.msg.LeagueScore;
				context.Profile = FrUtil.JsonToObj<PlayerProfile>(net.msg.ProfileJ);
				context.CntStats = FrUtil.JsonToObj<PlayerHandCntStats>(net.msg.HandCntStatsJ);
				context.MaxStats = FrUtil.JsonToObj<PlayerHandMaxStats>(net.msg.HandMaxStatsJ);
				context.ForceHideAddFriendsBt = forceHideAddFrendBt;
				onComplete(context);
			});
		}
	}
}
