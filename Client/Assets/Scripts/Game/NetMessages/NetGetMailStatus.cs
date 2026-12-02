using UnityEngine;
using System.Collections;
using System.Collections.Generic;
using System;

namespace Game.Entity
{
	public class NetGetMailStatus : NetMessage<Protocol.Actions.GetMailStatus>
	{
		public NetGetMailStatus()
		{
		}

		/// <summary>
		/// Send에 대한 콜백호출 직전 처리해야 할 일들. 
		/// 만약 특정 에러에 대한 처리를 이곳에서 한 경우, 추가 처리가 없도록 false를 리턴해야 한다.
		/// </summary>
		protected override bool OnResp()
		{
			MailManager.Instance.OnRespMailStatus(_msg);
			return true;
		}
	}
}