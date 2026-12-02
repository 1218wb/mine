using UnityEngine;
using System.Collections;
using System.Collections.Generic;
using System;
using Basis.CDB;

namespace Game.Entity
{
	public class NetEndPurchase : NetMessage<Protocol.Actions.EndPurchase>
	{
		public NetEndPurchase(int purchaseId, string receipt, string skuDetails, string errorTestCode, bool sampleTest = false)
		{
			_msg.PurchaseId = purchaseId;
			_msg.Receipt = receipt;
			_msg.Sku = skuDetails;
			_msg.IsSampleData = sampleTest;
			_msg.AppId = Application.identifier;
			_msg.ErrorTestCode = errorTestCode;
		}

		/// <summary>
		/// Send에 대한 콜백호출 직전 처리해야 할 일들. 
		/// 만약 특정 에러에 대한 처리를 이곳에서 한 경우, 추가 처리가 없도록 false를 리턴해야 한다.
		/// </summary>
		protected override bool OnResp()
		{
			// 에러는 모두 PurchaseManager에서 처리.
			return true;
		}
	}
}