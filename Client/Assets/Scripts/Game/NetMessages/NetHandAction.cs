using UnityEngine;
using System.Collections;
using System.Collections.Generic;
using System;
using HoldemLogic;
using Game.Entity;

public class NetHandAction : NetMessage<Protocol.Actions.HandAction>
{
	public NetHandAction(int seatIdx, HandActionTypes actionType, long money, bool isAuto = false)
	{
		_msg.ActionType = (int)actionType;
		_msg.BetMoney = money;
		_msg.SeatIdx = seatIdx;
		_msg.IsAuto = isAuto;
	}

	/// <summary>
	/// Send에 대한 콜백호출 직전 처리해야 할 일들. 
	/// 만약 특정 에러에 대한 처리를 이곳에서 한 경우, 추가 처리가 없도록 false를 리턴해야 한다.
	/// </summary>
	protected override bool OnResp()
	{
		if(_msg.ErrorCode != Protocol.ErrorCode.None)
		{
			// 무의미한 액션.
			if (_msg.ErrorCode == Protocol.ErrorCode.HandActionNoEffect)
				return false;

			NetworkManager.ShowErrorMsgBox(_msg.ErrorCode);
				return false;
		}
		PlayerManager.Instance.OnResp_Money(_msg.Money);
		return true;
	}
}
