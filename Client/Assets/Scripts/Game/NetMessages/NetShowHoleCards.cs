using UnityEngine;
using System.Collections;
using System.Collections.Generic;
using System;

namespace Game.Entity
{
	// (폴드 이후) 내 카드 공개 기능
	public class NetShowHoleCards : NetMessage<Protocol.Actions.ShowHoleCards>
	{
		public NetShowHoleCards()
		{
		}

		protected override bool OnResp()
		{
			return true;
		}
	}
}