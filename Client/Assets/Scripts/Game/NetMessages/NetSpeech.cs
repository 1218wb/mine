using UnityEngine;
using System.Collections;
using System.Collections.Generic;
using System;

namespace Game.Entity
{
	public class NetSpeech : NetMessage<Protocol.Actions.Speech>
	{
		public NetSpeech(int macroId, string message)
		{
			_msg.MacroId = macroId;
			_msg.Message = message;
		}

		protected override bool OnResp()
		{
			return true;
		}
	}
}