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
using Newtonsoft.Json;
using League;

namespace Application.Game.Entities
{
	public partial class UserTask
	{
		public void OnMessage(INotifier notifier, ChangeProfile msg)
		{
			

			UpdateProfileQuery query = new UpdateProfileQuery();
			query.i_PlayerUid = this.Player.Id;

			if (!string.IsNullOrEmpty(msg.Nickname))
			{
				query.i_Nickname = msg.Nickname;
			}
			else if (msg.PortraitNo != -1)
			{
				PlayerProfile profile = JsonConvert.DeserializeObject<PlayerProfile>(this.Player.ProfileJ);
				profile.PortraitNo = msg.PortraitNo;
				query.i_ProfileJson = JsonConvert.SerializeObject(profile);
			}
			else if (msg.Country != -1)
			{
				PlayerProfile profile = JsonConvert.DeserializeObject<PlayerProfile>(this.Player.ProfileJ);
				profile.Country = msg.Country;
				query.i_ProfileJson = JsonConvert.SerializeObject(profile);
			}
			else if (msg.AppReview)
			{
				PlayerProfile profile = JsonConvert.DeserializeObject<PlayerProfile>(this.Player.ProfileJ);
				profile.Review = true;
				query.i_ProfileJson = JsonConvert.SerializeObject(profile);
			}
			else
			{
				// Do Nothing
				notifier.Response(msg);
				return;
			}
			
			query.ExecuteAsync(this, () =>
			{
				if (!string.IsNullOrEmpty(msg.Nickname))
				{
					this.Player.Nickname = msg.Nickname;
				}
				else
				{
					this.Player.ProfileJ = query.i_ProfileJson;
				}
				
				Protocol.Sync.PlayerInfo playerInfoSync = new Protocol.Sync.PlayerInfo();
				playerInfoSync.PlayerStatus = BuildPlayerStatus();
				notifier.Notify(playerInfoSync);

				notifier.Response(msg);

				if (!string.IsNullOrEmpty(msg.Nickname) || msg.PortraitNo != -1)
				{
					LeagueRequest_ChangeProfile leagueReq = new LeagueRequest_ChangeProfile();
					leagueReq.i_PlayerUid = this.Player.Id;
					leagueReq.i_Nickname = msg.Nickname;
					leagueReq.i_PortraitNo = msg.PortraitNo;
					leagueReq.Send();
				}
			});
		}

	}
}