using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;

namespace RoomServer.HoldemLogic
{
	public interface IAI
	{
		void GetAction(HandEngine engine, Worker player, out HandActionTypes action, out long amount);
	}
}
