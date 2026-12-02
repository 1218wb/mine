using UnityEngine;
using System.Collections;
using System.Collections.Generic;
using System;

namespace Game.Entity
{
	public class NetGetTimeRewards : NetMessage<Protocol.Actions.GetTimeRewards>
	{
		public NetGetTimeRewards()
		{
		}

		protected override bool OnResp()
		{
			return true;
		}
	}
}