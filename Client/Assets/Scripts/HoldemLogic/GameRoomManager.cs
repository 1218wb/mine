using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;

namespace HoldemLogic
{
	public class GameRoomManager
	{
		static GameRoomManager _instance;

		public static GameRoomManager Instance {  get { return _instance;  } }

		List<GameRoom> _rooms = new List<GameRoom>();

		public GameRoomManager()
		{
			_instance = this;
		}

		public void Destroy()
		{
			_instance = null;
		}

		public GameRoom CreateRoom()
		{
			GameRoom room = new GameRoom();
			return room;
		}

		
		public void RemoveRoom(GameRoom room)
		{
			_rooms.Remove(room);
		}

		public void Update()
		{
		}
	}
}
