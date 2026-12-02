using UnityEngine;
using System.Collections;
using System.Collections.Generic;
using System;
using Game.Entity;

public class NetConsumeMail : NetMessage<Protocol.Actions.ConsumeMail>
{
	public NetConsumeMail(int mailId, bool isGlobalMail)
	{
		_msg.Id = mailId;
		_msg.IsGlobalMail = isGlobalMail;
	}

	protected override bool OnResp()
	{
		if(_msg.ErrorCode != 0)
		{
			NetUtil.ShowNetErrorMsgBox(_msg.ErrorCode, null, null);
			return false;
		}
		MailManager.Instance.OnResp_ConsumeMail(_msg);
		
		return true;
	}
}
