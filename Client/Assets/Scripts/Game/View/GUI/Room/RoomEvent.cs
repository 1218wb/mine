using Protocol.Entities;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace Game.View.GUI
{
	public enum RoomEventTypes
	{
		Sit,
		Stand,
	}

	public class RoomEvent
	{
		public delegate bool HaveSitCb();
		public static HaveSitCb HaveSit = delegate () { return false; };

		public delegate bool IsMatchPlayingCb();
		public static IsMatchPlayingCb IsMatchPlaying = delegate () { return false; };

		public delegate RoomConfig GetRoomConfigCb();
		public static GetRoomConfigCb GetRoomConfig;

		public delegate void OnRoomEventWaitBuyInCb(RoomStatus roomStatus);
		public static OnRoomEventWaitBuyInCb OnRoomEventWaitBuyIn;

		public delegate void OnRoomEventSitCb();
		public static OnRoomEventSitCb OnRoomEventISit;

		public delegate void OnRoomEventStandCb();
		public static OnRoomEventStandCb OnRoomEventIStand;

		public RoomEventTypes Type;
		public RoomEvent(RoomEventTypes type)
		{
			Type = type;
		}


	}

	public class RoomEventSit : RoomEvent
	{
		public RoomEventSit()
			:base(RoomEventTypes.Sit)
		{
		}
	}
	public class RoomEventStand : RoomEvent
	{
		public RoomEventStand()
			: base(RoomEventTypes.Stand)
		{
		}
	}

	

}
