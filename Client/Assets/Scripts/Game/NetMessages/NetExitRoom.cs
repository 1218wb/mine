using UnityEngine;
using System.Collections;
using System.Collections.Generic;
using System;
using Game.Entity;

public class NetExitRoom : NetMessage<Protocol.Actions.ExitRoom>
{
	public NetExitRoom()
	{
	}

	protected override bool OnResp()
	{
		NetworkManager.Instance.RecoverMode = NetRecoverMode.None;
		PlayerManager.Instance.OnResp_ExitRoom(_msg);
		LeagueManager.Instance.OnResp_ExitRoom(_msg);
		FriendsManager.Instance.OnResp_ExitRoom(_msg);
		return true;
	}
}
