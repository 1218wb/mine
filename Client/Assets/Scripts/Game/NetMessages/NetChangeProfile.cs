using UnityEngine;
using System.Collections;
using System.Collections.Generic;
using System;

namespace Game.Entity
{
	public class NetChangeProfile : NetMessage<Protocol.Actions.ChangeProfile>
	{
		public NetChangeProfile(int portraitNo = -1, int country = -1, string name = null, bool openedAppRating = false)
		{
			_msg.PortraitNo = portraitNo;
			_msg.Country = country;
			if (name != null)
				_msg.Nickname = name;
			_msg.AppReview = openedAppRating;
		}

		protected override bool OnResp()
		{
			return true;
		}
	}
}