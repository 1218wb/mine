using UnityEngine;
using System.Collections;
using System.Collections.Generic;
using System;
using Game.Entity;

/// <summary>
/// 룸 내에서 앉기
/// </summary>
public class NetRoomSit : NetMessage<Protocol.Actions.RoomSit>
{
	public NetRoomSit()
	{
	}

	//protected override NetResult OnError(Protocol.Sync.Error msg)
	//{
	//	return base.OnError(msg);
	//}

	/// <summary>
	/// Send에 대한 콜백호출 직전 처리해야 할 일들. 
	/// 만약 특정 에러에 대한 처리를 이곳에서 한 경우, 추가 처리가 없도록 false를 리턴해야 한다.
	/// </summary>
	protected override bool OnResp()
	{
		// 자리 쟁탈 실패!
		if (!_msg.Success)
			return false;
		return true;
	}
}
