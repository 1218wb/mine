using Engine.Framework;
using Protocol.Actions;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace Application.Game.Entities
{
	public partial class UserTask
	{
		public void OnMessage(INotifier notifier, GetPlayerStatus msg)
		{
			var status = new Protocol.Entities.PlayerStatus();
			//status.Name = this.Player.Nickname;

			msg.PlayerStatus = status;

			notifier.Response(msg);
		}
	}
}