using Basis.CDB;
using Protocol.Entities;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading;
using System.Threading.Tasks;

namespace RoomServer
{
	public class StageConfig
	{
		public long ChipsInPractice;
	}

    public class RoomContainer// : LockedContainer<int, Room>
    {
		static public RoomContainer Instance = new RoomContainer();

		class Stage
		{
			public int StageNo;
			public StageConfig StageConfig;
			public RoomConfig RoomConfig;

			List<Room> _rooms = new List<Room>();
			ReaderWriterLockSlim _roomsLock = new ReaderWriterLockSlim();

			public int GetRoomsCount()
			{
				_roomsLock.EnterReadLock();
				int count = _rooms.Count;
				_roomsLock.ExitReadLock();
				return count;
			}

			public void SetAllRoomUpdateFlag()
			{
				_roomsLock.EnterReadLock();
				foreach (var room in _rooms)
					room.NeedUpdate = true;
				_roomsLock.ExitReadLock();
			}
			public void AqcureAllRooms(List<Room> accumRooms)
			{
				_roomsLock.EnterReadLock();
				accumRooms.AddRange(_rooms);
				_roomsLock.ExitReadLock();
			}

			public Room GetRoom(int index)
			{
				_roomsLock.EnterReadLock();
				Room room = _rooms[index];
				_roomsLock.ExitReadLock();
				return room;
			}
			public void AddRoom(Room room)
			{
				_roomsLock.EnterWriteLock();
				_rooms.Add(room);
				_roomsLock.ExitWriteLock();
			}
		}
		Stage[] _stages;
		List<Room> _devRooms = new List<Room>();
		ReaderWriterLockSlim _devRoomsLock = new ReaderWriterLockSlim();

		public RoomContainer()
		{
			StageDef[] defs = StageCDB.Instance.GetAllDefs();

			_stages = new Stage[defs.Length];
			for (int i = 0; i < _stages.Length; i++)
			{
				_stages[i] = new Stage()
				{
					StageNo = defs[i].Id,
					StageConfig = new StageConfig() { ChipsInPractice = defs[i].ChipsInPractice },
					RoomConfig = new RoomConfig() { SBlind = defs[i].SmallBlind, MinBuyIn = defs[i].MinBuyIn, MaxBuyIn = defs[i].MaxBuyIn }
				};
			}

		}
		public void SetAllRoomUpdateFlag()
		{
			foreach (Stage stage in _stages)
			{
				stage.SetAllRoomUpdateFlag();
			}
		}
		public void AquireAllRooms(List<Room> rooms)
		{
			foreach (Stage stage in _stages)
			{
				stage.AqcureAllRooms(rooms);
			}
			_devRoomsLock.EnterReadLock();
			rooms.AddRange(_devRooms);
			_devRoomsLock.ExitReadLock();
		}
		//public void OnUpdate(float deltaTime)
		//{
		//	foreach (Stage stage in _stages)
		//	{
		//		foreach (Room room in stage.Rooms)
		//			room.OnUpdate(deltaTime);
		//	}
		//	foreach (Room room in _devRooms)
		//		room.OnUpdate(deltaTime);
		//}

		/// <summary>
		/// 스테이지 번호로 Stage를 찾는다. 범위 밖이면 null.
		/// (기존: _stages[stageNo - 1]을 바로 접근해 잘못된 StageId 하나로 IndexOutOfRange가 룸 메인 스레드까지 올라갔다)
		/// </summary>
		Stage getStage(int stageNo)
		{
			int idx = stageNo - 1;
			if (idx >= 0 && idx < _stages.Length && _stages[idx].StageNo == stageNo)
				return _stages[idx];
			// StageCDB ID가 1..N 연속이 아닐 경우 대비
			foreach (Stage s in _stages)
				if (s.StageNo == stageNo)
					return s;
			return null;
		}

		public bool IsValidStage(int stageNo)
		{
			return getStage(stageNo) != null;
		}

		/// <summary>
		/// 룸 UID로 룸을 찾는다. 없거나 잘못된 값이면 null (예외를 던지지 않는다).
		/// </summary>
		public Room FindRoom(int roomUid)
		{
			if (roomUid <= 0)
				return null;
			if (roomUid < 10000)
				return getDevRoom(roomUid);
			else
				return FindRoom(roomUid / 10000, roomUid % 10000);
		}

		public Room FindRoom(int stageNo, int roomIdx)
		{
			Stage stage = getStage(stageNo);
			if (stage == null)
				return null;
			if (roomIdx < 0 || roomIdx >= stage.GetRoomsCount())
				return null;
				//throw new Engine.Framework.GameException((int)Protocol.ErrorCode.RoomNotFound);

			return stage.GetRoom(roomIdx);
		}

		public Room SearchRoom(int stageNo, int prevRoomIdx, Predicate<Room> predicate)
		{
			Stage stage = getStage(stageNo);
			if (stage == null)
				return null;
			if (prevRoomIdx < -1)
				prevRoomIdx = -1;

			for(int i = prevRoomIdx+1; i<stage.GetRoomsCount(); i++)
			{
				var room = stage.GetRoom(i);
				if (predicate(room))
					return room;
			}

			if(prevRoomIdx != -1)
			{
				for (int i = 0; i < System.Math.Min(prevRoomIdx, stage.GetRoomsCount()); i++)
				{
					var room = stage.GetRoom(i);
					if (predicate(room))
						return room;
				}
			}

			return null;
		}

		/// <summary>
		/// 개발자 룸 조회. 범위 밖이면 null.
		/// (기존: 0이면 예외, 음수면 _devRooms[-n] 접근으로 예외. 범위 검사도 락 밖에서 했다)
		/// </summary>
		Room getDevRoom(int roomUid)
		{
			_devRoomsLock.EnterReadLock();
			try
			{
				if (roomUid <= 0 || roomUid > _devRooms.Count)
					return null;
				return _devRooms[roomUid - 1];
			}
			finally
			{
				_devRoomsLock.ExitReadLock();
			}
		}
		public Room FindDevRoom(Predicate<Room> predicate)
		{
			_devRoomsLock.EnterReadLock();
			Room found = null;
			foreach (Room room in _devRooms)
			{
				if (predicate(room))
					found = room;
			}
			_devRoomsLock.ExitReadLock();
			return found;
		}

		/// <summary>
		/// 스테이지에 새 룸 추가. 잘못된 stageNo면 null.
		/// </summary>
		public Room AddNewRoom(int stageNo)
		{
			Stage stage = getStage(stageNo);
			if (stage == null)
				return null;

			int uid = stageNo * 10000 + stage.GetRoomsCount();
			Room room = new Room(uid, stage.StageConfig, stage.RoomConfig);

			stage.AddRoom(room);
			
			return room;
		}

		public Room AddNewDevRoom(StageConfig stageConfig, RoomConfig config)
		{
			int uid = _devRooms.Count + 1;
			Room room = new Room(uid, stageConfig, config);

			_devRoomsLock.EnterWriteLock();
			_devRooms.Add(room);
			_devRoomsLock.ExitWriteLock();

			return room;
		}

	}
}
