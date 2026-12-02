using UnityEngine;
using System.Collections;
using System.Collections.Generic;
using System;

namespace Game.Entity
{
	public class NetBuyProduct : NetMessage<Protocol.Actions.BuyProduct>
	{
		public NetBuyProduct(int productId, int leagueTierNo = 0)
		{
			_msg.Id = productId;
			_msg.TierNo = leagueTierNo;
		}

		/// <summary>
		/// Send에 대한 콜백호출 직전 처리해야 할 일들. 
		/// 만약 특정 에러에 대한 처리를 이곳에서 한 경우, 추가 처리가 없도록 false를 리턴해야 한다.
		/// </summary>
		protected override bool OnResp()
		{
			if (_msg.ErrorCode == Protocol.ErrorCode.LeagueTierNotMatch)
			{
				MsgBoxUi.Show(null, I18N.Translate("LEAGUE_TIER_NOT_MATCH"));
				return false;
			}
			if (_msg.ErrorCode != 0)
			{
				NetUtil.ShowNetErrorMsgBox((int)_msg.ErrorCode, null, null);
				return false;
			}

			if(_msg.WealthStatus != null)
				PlayerManager.Instance.OnResp_WealthStatus(_msg.WealthStatus);

			Kochava.Event myEvent = new Kochava.Event(Kochava.EventType.Purchase);
			myEvent.name = "test";
			myEvent.price = 10.0;
			Kochava.Tracker.SendEvent(myEvent);

			return true;
		}
	}
}