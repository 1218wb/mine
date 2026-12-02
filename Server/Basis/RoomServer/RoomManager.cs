using System;
using System.Collections.Concurrent;
using System.Collections.Generic;
using System.Diagnostics;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace RoomServer
{
	//public class RoomManager
	//{
	//	public static RoomManager Instance = new RoomManager();

	//	List<Room> _rooms = new List<Room>();
	//	List<int> _freeRoomIds = new List<int>();

	//	public RoomManager()
	//	{
	//	}

	//	public Room CreateRoom()
	//	{
	//		Room room;

	//		lock (_rooms)
	//		{
	//			if (_freeRoomIds.Count == 0)
	//			{
	//				int uid = _rooms.Count;
	//				room = new Room(uid);
	//				_rooms.Add(room);
	//			}
	//			else
	//			{
	//				int freeId = _freeRoomIds[_freeRoomIds.Count - 1];
	//				room = _rooms[freeId];
	//			}
	//		}
	//		Debug.Assert(room.State == Room.States.Pooled);
	//		room.ChangeState(Room.States.None);
	//		return room;
	//	}

 //       public Room GetRoom(int uid)
 //       {
 //           lock (_rooms)
 //           {
 //               Room room = _rooms[uid];
 //               Debug.Assert(room.State != Room.States.Pooled);
 //               return room;
 //           }
 //       }

 //       public void DestroyRoom(int uid)
 //       {
 //           lock (_rooms)
 //           {
 //               Room room = _rooms[uid];
 //               Debug.Assert(room.State != Room.States.Pooled);

 //               Debug.Assert(!_freeRoomIds.Contains(uid));
 //               _freeRoomIds.Add(uid);
 //               room.ChangeState(Room.States.Pooled);
 //           }
 //       }

 //       public void Update()
 //       {
 //           //foreach(var room in _rooms)
 //           //{
 //           //    if (room.State != Room.States.Pooled)
 //           //        room.Update();
 //           //}
 //       }
	//}
}
