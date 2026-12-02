using UnityEngine;
using System.Collections;
using System.Collections.Generic;
using System;

public class NetEnterRoom : NetMessage<Protocol.Actions.EnterRoom>
{
	public NetEnterRoom(int stageId, long buyIn, bool byChange)
	{
		_msg.StageId = stageId;
		_msg.BuyIn = buyIn;
		_msg.ByChange = byChange;
		_msg.AutoTopOff = DeviceConfig.Instance.AutoTopOff;
		_msg.AutoReBuy = DeviceConfig.Instance.AutoReBuy;
	}
	//public NetEnterRoom(int roomUid, long buyIn)
	//{
	//	_msg.BuyIn = buyIn;
	//	_msg.DevTest = roomUid;
	//}

	protected override bool OnResp()
	{
		if(_msg.ErrorCode != Protocol.ErrorCode.None)
		{
			NetworkManager.ShowErrorMsgBox(_msg.ErrorCode);
			return false;
		}
		NetworkManager.Instance.RecoverMode = NetRecoverMode.Immediate;
		return true;
	}
}
