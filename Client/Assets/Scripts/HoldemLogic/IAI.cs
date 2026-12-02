using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;

namespace HoldemLogic
{
	public interface IAI
	{
		void GetAction(HandEngine engine, Player player, out HandActionTypes action, out long amount);
	}
}
