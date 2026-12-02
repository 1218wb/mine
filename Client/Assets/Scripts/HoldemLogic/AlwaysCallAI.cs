using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;

namespace HoldemLogic
{
	class AlwaysCallAI : IAI
	{
		public void GetAction(HandEngine engine, Player player, out HandActionTypes action, out long amount)
		{
			action = HandActionTypes.Call;
			amount = 0;
		}
	}
}
