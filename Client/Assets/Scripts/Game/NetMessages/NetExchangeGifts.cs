using UnityEngine;
using System.Collections;
using System.Collections.Generic;
using System;

namespace Game.Entity
{
	public class NetExchangeGifts : NetMessage<Protocol.Actions.ExchangeFriendsGifts>
	{
		public NetExchangeGifts(List<Protocol.Actions.ExchangeFriendsGifts.Types.Entry> entries)
		{
			foreach (var entry in entries)
				_msg.Entries.Add(entry);
		}

		protected override bool OnResp()
		{
			FriendsManager.Instance.OnRespExchangeGifts(_msg);
			return true;
		}
	}
}