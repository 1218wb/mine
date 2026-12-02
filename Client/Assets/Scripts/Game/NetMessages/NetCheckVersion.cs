using UnityEngine;
using System.Collections;
using System.Collections.Generic;
using System;

namespace Game.Entity
{
	public class NetCheckVersion : NetMessage<Protocol.Actions.CheckVersion>
	{
		public NetCheckVersion(int clientVer)
		{
			_msg.ClientVer = clientVer;
			_msg.MarketType = (int)MarketType.GooglePlay;
			_msg.DeviceId = FrApplication.GetDeviceId();
		}

		protected override bool OnResp()
		{
			return true;
		}
	}

}