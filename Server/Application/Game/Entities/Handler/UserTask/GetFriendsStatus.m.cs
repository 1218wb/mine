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

namespace Application.Game.Entities
{
	public partial class UserTask
	{
		public void OnMessage(INotifier notifier, GetFriendsStatus msg)
		{
			GetFriendsStatusQuery query = new GetFriendsStatusQuery() { i_PlayerId = this.Player.Id };
			query.ExecuteAsync(this, () =>
			{
				msg.Status = query.o_FriendsStatus;
				notifier.Response(msg);
			});
		}
	}
}