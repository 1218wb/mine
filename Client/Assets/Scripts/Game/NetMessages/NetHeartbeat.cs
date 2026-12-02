using UnityEngine;
using System.Collections;
using System.Collections.Generic;
using System;

namespace Game.Entity
{
	/// <summary>
	/// Heartbeat를 보내기 위한 특수 패킷.
	/// 서버에서 응답을 주지 않으며, NetworkManager에서 Ack큐에서 대기하고 있지도 않는다.
	/// </summary>
	public class NetHeartbeat : NetMessage<Protocol.Actions.Heartbeat>
	{
		public NetHeartbeat()
		{
			NoResponse = true;
		}

		protected override bool OnResp()
		{
			return true;
		}
	}
}