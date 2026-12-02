using Engine.Framework;
using Engine.Framework.Utils;
using League.Entities;
using System;
using System.Collections.Concurrent;
using System.Collections.Generic;
using System.Diagnostics;
using System.Linq;
using System.Text;
using System.Threading;
using System.Threading.Tasks;

//namespace League
//{
//	public class LeagueServer
//	{
//		public static LeagueServer Instance { get; private set; }

//		public static void CreateInstance()
//		{
//			LeagueServer.Instance = new LeagueServer();
//			LeagueServer.Instance.Run();
//		}

//		public class Request
//		{
//			public Request()
//			{
//				OverrideExecute = Execute;
//			}
//			public Engine.Framework.Callback ResponseCallBack { get; set; }

//			public virtual void Execute() { }
//			public virtual void ExecuteAsync(Engine.Framework.Callback callback = null)
//			{
//				if (callback != null) { ResponseCallBack = callback; }
//				LeagueServer.Instance.DoRequest(this);
//			}
//			public int Error { get; protected set; }
//			public System.Exception Exception { get; protected set; }
//			public Engine.Framework.Callback OverrideExecute { get; set; }

//			public void SetError(int error)
//			{
//				this.Error = error;
//			}

//			internal protected virtual void SetResult(int result)
//			{
//				this.Error = result;
//				//TCS?.SetResult(result);
//			}
//			internal protected virtual void SetResult(Exception e)
//			{
//				this.Exception = e;
//				if (e is Engine.Framework.ServerError)
//					this.Error = ((Engine.Framework.ServerError)e).ErrorCode;
//				else
//					this.Error = -1;
//				//TCS?.SetException(e);
//			}
//		}

//		Thread _thread;
//		bool _isOpen;
//		BlockingCollection<Request> _requests;

//		LeagueContainer _leagueContainer = new LeagueContainer();

//		int _curDayNo;

//		void Run()
//		{
//			_curDayNo = League.Api.GetLeagueDayNo();

//			_leagueContainer.Init(_curDayNo);

//			_requests = new BlockingCollection<Request>();

//			_leagueContainer.RestoreLeaguePlayers();

//			_thread = new Thread(() =>
//			{
//				try
//				{
//					onRun();
//				}
//				catch (Exception e)
//				{
//					Console.WriteLine(e);
//				}
//			});
//			_thread.Name = "League.Server";
//			_thread.Start();

//			if (_leagueContainer.State != LeagueContainer.States.Normal)
//			{
//				Console.WriteLine("League Calculating in progress...");
//				while (_leagueContainer.State != LeagueContainer.States.Normal)
//				{
//					System.Threading.Thread.Sleep(100);
//				}
//				Console.WriteLine("LeagueServer has finished paying rewards.");
//			}
//		}

//		public void Shutdown()
//		{
//			_isOpen = false;
//			_thread?.Join();
//		}

//		public bool IsReady()
//		{
//			return _isOpen;
//		}

//		public bool IsOk()
//		{
//			return _isOpen;
//		}




//		protected bool Pop(int strand, int timeoutMsec, out Request request)
//		{
//			return _requests.TryTake(out request, timeoutMsec);
//		}

//		void onRun()
//		{
//			_isOpen = true;

//			var task = new Engine.Framework.Task(Engine.Framework.Singleton<LeagueServer.Layer>.Instance);
//			task.UID = 0;
//			while (IsOk())
//			{
//				checkDayNoAndTrySettlement();

//				Request request = null;
//				while (Pop(0, 1000, out request) == true)
//				{
//					try
//					{
//						checkDayNoAndTrySettlement();

//						request.SetResult(0);

//						_leagueContainer.IncReqSeq();

//						request.OverrideExecute();
//						//if (request.Error == 0)
//						//	CommitSessions();
//						//else
//						//	RollbackSessions();
//					}
//					catch (Exception e)
//					{
//						Debug.WriteLine(e.Message);
//						//RollbackSessions();
//						request.SetResult(e);
//					}
//					finally
//					{
//						//DisposeSessions();
//						task.PostMessage(request.ResponseCallBack);

//					}
//				}
//				System.Threading.Thread.Sleep(1);


//			}
//		}

//		void checkDayNoAndTrySettlement()
//		{
//			int newDayNo = League.Api.GetLeagueDayNo();
//			if (newDayNo != _curDayNo)
//			{
//				_curDayNo = newDayNo;
//				_leagueContainer.StartSettlement(newDayNo);
//			}
//		}

//		public void DoRequest(Request req)
//		{
//			_requests.Add(req);
//		}


//		//List<Zone> _settlingZones = new List<Zone>();


//	}
//}
