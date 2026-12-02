using UnityEngine;
using System.Collections;
using System.Collections.Generic;
using System;
using Game.Entity;

public class NetDeveloperCmd : NetMessage<Protocol.Actions.DeveloperCmd>
{
	public NetDeveloperCmd(string cmd, params string[] args)
	{
		_msg.Cmd = cmd;
		foreach (var arg in args)
			_msg.Args.Add(arg);
	}

	protected override bool OnResp()
	{
		return true;
	}
}
