using UnityEngine;
using System.Collections;
using System.Collections.Generic;
using System;

namespace Game.Entity
{
	public class NetClaimAdRewards : NetMessage<Protocol.Actions.ClaimAdRewards>
	{
		public NetClaimAdRewards()
		{
		}

		/// <summary>
		/// Send에 대한 콜백호출 직전 처리해야 할 일들. 
		/// 만약 특정 에러에 대한 처리를 이곳에서 한 경우, 추가 처리가 없도록 false를 리턴해야 한다.
		/// </summary>
		protected override bool OnResp()
		{
			// 일일제한을 넘어선 경우
			if (_msg.ErrorCode == Protocol.ErrorCode.Fail)
			{
				MsgBoxUi.Show(null, I18N.Translate(LC.YOUR_REQUEST_FAILED));
				return false;
			}
			return true;
		}
	}
}