using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace RoomServer
{
	public partial class Room
	{
		public void NotifyMessage<T>(int playerUid, T msg, bool doNotDefer = false)
		{
			Api.Serializer<T> serializer = new Api.Serializer<T>();
			serializer.Message = msg;
			RoomServer.Api.RoomNotify(playerUid, serializer, doNotDefer);
		}

		public void NotifyMessageAll<T>(int[] playerUids, T msg, int debug = 0)
		{
			Debug.WriteLine($"NotifyMessageAll[{msg.GetType().ToString()}]: + {playerUids[0]} + {(playerUids.Length > 1 ? playerUids[1] : 0)}");
			Api.Serializer<T> serializer = new Api.Serializer<T>();
			serializer.Message = msg;
			RoomServer.Api.RoomNotifyAll(playerUids, serializer, debug);
		}
	}
}
