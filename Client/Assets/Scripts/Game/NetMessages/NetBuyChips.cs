using UnityEngine;
using System.Collections;
using System.Collections.Generic;
using System;

namespace Game.Entity
{
	public class NetBuyChips : NetMessage<Protocol.Actions.BuyChips>
	{
		public NetBuyChips(int productId)
		{
			_msg.ProductId = productId;
		}

		protected override bool OnResp()
		{
			PlayerManager.Instance.OnResp_PlayerStatus(_msg.PlayerStatus);
			return true;
		}
	}
}