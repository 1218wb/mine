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
					// 요청 하나의 예외가 메인 스레드(=전체 룸 시스템)를 멈추지 않도록 요청 단위로 보호한다.
					try
					{
						routeRequest(req);
					}
					catch (Exception e)
					{
						logRoomError($"RoomLayer route request failed. type:{req.GetType().Name} roomUid:{req.i_RoomUid}", e);
						failRequest(req, Protocol.ErrorCode.Fail, e);
					}
				}

				DateTime nowTime = DateTime.Now;
				float deltaTime = (float)(nowTime - _prevTime).TotalSeconds;
				if (deltaTime > 0.1f)
				{
					_prevTime = nowTime;

					try
					{
						List<Room> allRooms = new List<Room>();
						RoomContainer.Instance.AquireAllRooms(allRooms);
						foreach (var room in allRooms)
						{
							if (IsQuarantined(room))
								continue; // 격리된 방은 갱신하지 않는다.
							room.NeedUpdate = true;
							var prevState = room.SetTaskStateAnyToWait();
							// Idle->Wait로 전환되었다면 Task추가.
							if(prevState == Room.TaskState.Idle)
								_tasks.Add(room);
						}
					}
					catch (Exception e)
					{
						logRoomError("RoomLayer update scheduling failed.", e);
					}
				}
			}
		}

		/// <summary>
		/// 메인 스레드에서 요청을 해당 방의 큐로 넘긴다.
		/// (기존: RoomUid가 0이거나 방이 없으면 throw → MainThreadRun이 끝나 전체 게임 정지)
		/// </summary>
		void routeRequest(RoomRequest req)
		{
			if (req is RoomRequest_Enter)
			{
				PreEnterRoom(req as RoomRequest_Enter);
				if (req.NeedRetry)
				{
					// PreEnterRoom이 락을 못 잡은 경우 다시 시도.
					req.NeedRetry = false;
					_requests.Add(req);
					return;
				}
			}

			if (req.i_RoomUid == 0)
			{
				failRequest(req, Protocol.ErrorCode.RoomNotFound, null);
				return;
			}
			Room room = RoomContainer.Instance.FindRoom(req.i_RoomUid);
			if (room == null)
			{
				failRequest(req, Protocol.ErrorCode.RoomNotFound, null);
				return;
			}
			if (IsQuarantined(room))
			{
				failRequest(req, Protocol.ErrorCode.RoomNotFound, null);
				return;
			}
			room.Requests.Add(req);
			var prevState = room.SetTaskStateAnyToWait();
			// Idle->Wait로 전환되었다면 Task추가.
			if (prevState == Room.TaskState.Idle)
				_tasks.Add(room);
		}

		void TaskThreadRun(int strand)
		{
			while (IsOk())
			{
				Room room;
				if (!_tasks.TryTake(out room, 1000))
					continue;

				// 방 하나의 예외가 룸 스레드를 끝내지 않도록 방 단위로 보호한다.
				// (기존: 예외 시 스레드 종료 + 방이 Run 상태로 남아 다시 스케줄되지 않음)
				try
				{
					runRoomTask(room);
				}
				catch (Exception e)
				{
					onRoomFault(room, e);
				}
			}
		}

		void runRoomTask(Room room)
		{
			if (!room.SetTaskStateWaitToRun())
			{
				Console.WriteLine("RoomLayer TaskState error.");
				return;
			}
			if (room.TaskRunning)
			{
				// 같은 방이 두 스레드에서 동시에 실행되려는 경우. 기존에는 throw로 스레드가 죽었다.
				logRoomError($"RoomLayer Task Error. Room[{room.RoomUid}] is already running.", null);
				return;
			}
			room.TaskRunning = true;
			try
			{
				if (IsQuarantined(room))
				{
					drainRequestsWithError(room);
				}
				else
				{
					if (room.NeedUpdate)
						room.OnUpdate();
					room.ExecuteAllRequests();

					for (int i = 0; room.SetTaskStateWaitToRun() && i < 5; i++)
					{
						room.ExecuteAllRequests();
					}
				}
			}
			finally
			{
				room.TaskRunning = false;
			}

			// Idle상태로 전환 시도.
			// 만약 실패한다는 건 작업도중에 room.Requests가 추가된 경우이며, 작업이 진행될 수 있도록 Task를 추가해준다.
			if (!room.SetTaskStateRunToIdle())
			{
				room.SetTaskStateAnyToWait();
				_tasks.Add(room);
			}
		}

		#region 방 단위 예외 처리·격리

		/// <summary>
		/// [임시 기준] 60초 안에 예외가 5번 나면 그 방을 격리한다.
		/// 격리된 방은 갱신하지 않고, 새 요청은 RoomNotFound로 즉시 응답하며, 입장 검색에서 제외된다.
		/// 격리 해제·방 리셋은 아직 없다(운영 도구 필요). 격리 시 진행 중 핸드의 칩 처리는 #13(정산 저널)과 함께 다뤄야 한다.
		/// </summary>
		const int QuarantineFaultCount = 5;
		static readonly TimeSpan QuarantineFaultWindow = TimeSpan.FromSeconds(60);

		class RoomFaultInfo
		{
			public int Count;
			public DateTime WindowStart;
			public bool Quarantined;
		}
		readonly ConcurrentDictionary<int, RoomFaultInfo> _roomFaults = new ConcurrentDictionary<int, RoomFaultInfo>();

		public bool IsQuarantined(Room room)
		{
			return room != null && _roomFaults.TryGetValue(room.RoomUid, out RoomFaultInfo info) && info.Quarantined;
		}

		void onRoomFault(Room room, Exception e)
		{
			logRoomError($"Room[{room?.RoomUid}] task exception.", e);
			if (room == null)
				return;

			var info = _roomFaults.GetOrAdd(room.RoomUid, _ => new RoomFaultInfo() { WindowStart = DateTime.Now });
			lock (info)
			{
				DateTime now = DateTime.Now;
				if (now - info.WindowStart > QuarantineFaultWindow)
				{
					info.WindowStart = now;
					info.Count = 0;
				}
				info.Count++;
				if (!info.Quarantined && info.Count >= QuarantineFaultCount)
				{
					info.Quarantined = true;
					logRoomError($"Room[{room.RoomUid}] QUARANTINED after {info.Count} faults in {QuarantineFaultWindow.TotalSeconds}s.", null);
				}
			}

			// 예외로 Run 상태에 멈춘 방을 다시 스케줄 가능 상태로 돌린다.
			try
			{
				room.TaskRunning = false;
				if (!room.SetTaskStateRunToIdle())
				{
					room.SetTaskStateAnyToWait();
					_tasks.Add(room);
				}
				else if (room.Requests.Count > 0)
				{
					// 대기 중인 요청이 남아 있으면 처리(격리된 방이면 오류 응답)되도록 다시 넣는다.
					if (room.SetTaskStateAnyToWait() == Room.TaskState.Idle)
						_tasks.Add(room);
				}
			}
			catch (Exception e2)
			{
				logRoomError($"Room[{room.RoomUid}] state recovery failed.", e2);
			}
		}

		void drainRequestsWithError(Room room)
		{
			RoomRequest req;
			while (room.Requests.TryTake(out req))
				failRequest(req, Protocol.ErrorCode.RoomNotFound, null);
		}

		/// <summary>
		/// 요청을 오류로 끝내고 요청자에게 콜백을 돌려준다(응답 대기 상태가 풀리도록).
		/// </summary>
		static void failRequest(RoomRequest req, Protocol.ErrorCode code, Exception e)
		{
			if (req == null)
				return;
			try
			{
				if (e != null)
					req.SetError(e);
				req.ErrorCode = code;
				if (req.ErrorDesc == null)
					req.ErrorDesc = code.ToString();
				if (req is RoomRequest_Enter enter && enter.o_ErrorCode == Protocol.ErrorCode.None)
					enter.o_ErrorCode = code;
				if (req.Callback != null)
					req.UserTask?.PostMessage(req.Callback);
			}
			catch (Exception e2)
			{
				Console.WriteLine(e2);
			}
		}

		static void logRoomError(string msg, Exception e)
		{
			string text = e == null ? msg : msg + " " + e;
			Console.WriteLine(text);
			try
			{
				Logger.Instance.WriteError(text);
			}
			catch { } // 로거가 닫힌 상태면 무시
		}

		#endregion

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
					if (IsQuarantined(room))
						room = null;
				}

				// 잘못된 StageId면 방을 찾거나 만들지 않고 오류 처리(routeRequest에서 RoomNotFound 응답).
				if (room == null && !RoomContainer.Instance.IsValidStage(req.i_StageId))
				{
					req.i_RoomUid = 0;
					return;
				}

				if(room == null)
				{
					room = RoomContainer.Instance.SearchRoom(req.i_StageId, req.i_prevRoomIdxForRoomChanging, r =>
					{
						if (IsQuarantined(r))
							return false;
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
				if (room == null)
				{
					req.i_RoomUid = 0;
					return;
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
