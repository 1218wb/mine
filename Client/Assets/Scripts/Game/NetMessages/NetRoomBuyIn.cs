using UnityEngine;
using System.Collections;
using System.Collections.Generic;
using System;
using Game.Entity;

/// <summary>
/// 룸 내에서 BuyIn
/// </summary>
public class NetRoomBuyIn : NetMessage<Protocol.Actions.RoomBuyIn>
{
	public NetRoomBuyIn(long chips, bool isSitting)
	{
		_msg.Chips = chips;
		_msg.IsSitting = isSitting;
	}

	//protected override NetResult OnError(Protocol.Sync.Error msg)
	//{
	//	return base.OnError(msg);
	//}

	protected override bool OnResp()
	{
		return true;
	}
}
