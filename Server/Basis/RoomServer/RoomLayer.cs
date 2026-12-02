using Engine.Framework;
using Protocol.Entities;
using System;
using System.Collections.Concurrent;
using System.Collections.Generic;
using System.Diagnostics;
using System.Linq;
using System.Text;
using System.Threading;
using System.Threading.Tasks;

namespace RoomServer
{
	public class RoomLayer// : Layer
	{
		BlockingCollection<RoomRequest> _requests = new BlockingCollection<RoomRequest>();
		BlockingCollection<Room> _tasks = new BlockingCollection<Room>();
		//Engine.Framework.Task[] _tasks;
		DateTime _prevTime;

		private Thread mainThread;
		private Thread[] threads;
		private bool isOpen = false;

		public RoomLayer()
		{
			//_tasks = new Engine.Framework.Task[Engine.Framework.Api.ThreadCount];
			//for (int i = 0; i < _tasks.Length; i++)
			//	_tasks[i] = new Engine.Framework.Task(this);

			_prevTime = DateTime.Now;
		}

		public void Start()
		{
			if (isOpen == true) return;
			isOpen = true;

			mainThread = new Thread(() =>
			{
				try
				{
					MainThreadRun();
				}
				catch (Exception e)
				{
					Console.WriteLine(e);
				}
			});
			mainThread.Start();

			threads = new Thread[Engine.Framework.Api.ThreadCount];

			for (int i = 0; i < Engine.Framework.Api.ThreadCount; ++i)
			{
				int strand = i;

				threads[strand] = new Thread(() =>
				{
					try
					{
						TaskThreadRun(strand);
					}
					catch (Exception e)
					{
						Console.WriteLine(e);
					}
				});
				threads[strand].Name = "RoomThread" + (strand + 1);
				threads[strand].Start();
			}
		}
		public void Stop()
		{
			isOpen = false;

			for (int i = 0; i < Engine.Framework.Api.ThreadCount; ++i)
				threads[i].Join();
			mainThread.Join();
		}

		public bool IsOk()
		{
			return isOpen;
		}

		void MainThreadRun()
		{
//#if !DEBUG
//			{
//				Room room = RoomContainer.Instance.AddNewDevRoom(
//					new StageConfig() { ChipsInPractice = 10000 },
//					new RoomConfig() { MinBuyIn = 1000, SBlind = 100 });
//				room.SetRandomSeed(0);
//				room.CreateAIs(3, HoldemLogic.AIModes.AlwaysCall);

//				room = RoomContainer.Instance.AddNewDevRoom(
//					new StageConfig() { ChipsInPractice = 10000 },
//					new RoomConfig() { MinBuyIn = 1000, SBlind = 100 });
//				room.SetRandomSeed(0);
//				room.CreateAIs(3, HoldemLogic.AIModes.Smart);
//			}
//#endif


			while (IsOk())
			{
				RoomRequest req;
				if (_requests.TryTake(out req, 100))
				{
					if (req is RoomRequest_Enter)
					{
						PreEnterRoom(req as RoomRequest_Enter);
					}
					
					if (req.i_RoomUid == 0)
						throw new Exception("Room Uid must set.");
					Room room = RoomContainer.Instance.FindRoom(req.i_RoomUid);
					if(room == null)
						throw new Exception("Cannot find the room: " + req.i_RoomUid);
					room.Requests.Add(req);
					var prevState = room.SetTaskStateAnyToWait();
					// Idle->Wait로 전환되었다면 Task추가.
					if (prevState == Room.TaskState.Idle)
						_tasks.Add(room);
				}
				
				DateTime nowTime = DateTime.Now;
				float deltaTime = (float)(nowTime - _prevTime).TotalSeconds;
				if (deltaTime > 0.1f)
				{
					_prevTime = nowTime;

					List<Room> allRooms = new List<Room>();
					RoomContainer.Instance.AquireAllRooms(allRooms);
					foreach (var room in allRooms)
					{
						room.NeedUpdate = true;
						var prevState = room.SetTaskStateAnyToWait();
						// Idle->Wait로 전환되었다면 Task추가.
						if(prevState == Room.TaskState.Idle)
							_tasks.Add(room);
					}
				}
			}
		}

		void TaskThreadRun(int strand)
		{
			while (IsOk())
			{
				Room room;
				if (!_tasks.TryTake(out room, 1000))
					continue;

				if (!room.SetTaskStateWaitToRun())
				{
					Console.WriteLine("RoomLayer TaskState error.");
					continue;
				}
				if (room.TaskRunning)
					throw new Exception("RoomLayer Task Error.");
				room.TaskRunning = true;

				if (room.NeedUpdate)
					room.OnUpdate();
				room.ExecuteAllRequests();

				for (int i = 0; room.SetTaskStateWaitToRun() && i < 5; i++)
				{
					room.ExecuteAllRequests();
				}
				room.TaskRunning = false;

				// Idle상태로 전환 시도.
				// 만약 실패한다는 건 작업도중에 room.Requests가 추가된 경우이며, 작업이 진행될 수 있도록 Task를 추가해준다.
				if (!room.SetTaskStateRunToIdle())
				{
					room.SetTaskStateAnyToWait();
					_tasks.Add(room);
				}
			}
		}

		public void Request(RoomRequest req)
		{
			_requests.Add(req);
		}


		public void PreEnterRoom(RoomRequest_Enter req)
		{
			if (!Monitor.TryEnter(this))
			{
				req.NeedRetry = true;
				return;
			}
			try
			{
				Room room = null;

				if (req.i_WantRoomUid > 0)
				{
					room = RoomContainer.Instance.FindRoom(req.i_WantRoomUid);
				}

				if(room == null)
				{
					room = RoomContainer.Instance.SearchRoom(req.i_StageId, req.i_prevRoomIdxForRoomChanging, r =>
					{
						if (r.CanEnter(req))
							return true;
						return false;
					});
				}

				if (room == null)
				{
					//if (req.i_WantRoomUid > 0) // 개발자 전용방은 고정되어 있음
					//{
					//	req.o_ErrorCode = Protocol.ErrorCode.RoomIsFull;
					//	if (req.Callback != null)
					//		req.UserTask.PostMessage(req.Callback);
					//	return;
					//}
					//else // 유저 방 - 증가가능.
					{
						room = RoomContainer.Instance.AddNewRoom(req.i_StageId);
					}
				}
				req.i_RoomUid = room.RoomUid;
				room.OnUserPreEnter();
				//room.OnUserEnter(req);
				//req.o_RoomUid = room.RoomUid;
				//req.o_RoomConfig = room.Config;
				//req.o_DevOptions = room.DevOptions;
			}
			finally
			{
				Monitor.Exit(this);
			}
		}


		public static int Benchmark_RoomRequestCnt = 0;
		public static DateTime Benchmark_PrevTime;
		
		static ParallelOptions parallelOptions = new ParallelOptions() { MaxDegreeOfParallelism = Engine.Framework.Api.ThreadCount };

		BlockingCollection<Callback> RoomUpdates = new BlockingCollection<Callback>();

		/*--
		public override int OnUpdate(LayerUpdateTP tp)
		{
			
			return 0;

//#if DEBUG
//			if (deltaTime > 0.1f)
//				deltaTime = 0.1f;
//#endif			
			



//			Stopwatch sw = new Stopwatch();
//			sw.Start();

//			allRooms.Clear();
//			RoomContainer.Instance.AquireAllRooms(allRooms);

//			Benchmark_RoomRequestCnt = _requests.Count;

//			int requestCnt = _requests.Count;
//			for (int i = 0; i < requestCnt; i++)
//			{
//				RoomRequest req;
//				if (!_requests.TryTake(out req))
//					break;
//				if (req is RoomRequest_Enter)
//				{
//					OnRequest_Enter(req as RoomRequest_Enter);
//					req.UserTask.PostMessage(req.Callback);
//				}
//				else
//				{
//					if (req.i_RoomUid == 0)
//						throw new Exception("Room Uid must set.");
//					Room room = RoomContainer.Instance.GetRoom(req.i_RoomUid);
//					room.Requests.Add(req);
//				}
//			}

//			Parallel.ForEach(allRooms, parallelOptions, (room) =>
//			{
//				room.OnUpdate();
//			});

//			int jobCnt = 0;

			

//			sw.Stop();
			
//			//if (RoomServer.Api.Benchmark_RoomExecuteTime < (float)sw.Elapsed.TotalSeconds)
//				RoomServer.Api.Benchmark_RoomExecuteTime = (float)sw.Elapsed.TotalSeconds;
			
//			return jobCnt;
		}
		--*/
	}
}
