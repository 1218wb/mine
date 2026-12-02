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
		public void OnMessage(INotifier notifier, GetShopStatus msg)
		{
			msg.LgTierNo = Player.LgTier;
			if (msg.ShopCdbChecksum != ShopCDB.Instance.GetChecksum())
			{
			}
			notifier.Response(msg);
		}

	}
}