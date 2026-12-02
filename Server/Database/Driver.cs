#define SINGLE_QUEUE

using System;
using System.Collections;
using System.Collections.Generic;
using System.Collections.Concurrent;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using System.Threading;
using System.IO;
using Engine.Framework;
using static Engine.Framework.Api;
using System.Diagnostics;


namespace Engine.Database
{
	public class Driver
	{
		static public ConcurrentDictionary<string, float> Benchmark_QueryTimeDic = new ConcurrentDictionary<string, float>();
		static public float Benchmark_MaxPureQueryTime;
		static public float Benchmark_MaxQueryTime;
		static public float Benchmark_MaxQueryTimeOn1Min;
		static public float Benchmark_MaxQueryTimeOn10Min;
		static public DateTime Benchmark_1MinTime= DateTime.Now;
		static public DateTime Benchmark_10MinTime = DateTime.Now;

		public interface ISession : IDisposable
		{
			void Initialize();
			void BeginTransaction();
			void Commit();
			void Rollback();
			void Open();
			void Close();
			void CopyFrom(ISession value);
		}

		[System.Flags]
		public enum QueryFlags
		{
			NoTransaction = 1 << 0
		}

		public class Query
		{
			public Query(QueryFlags flags = 0)
			{
				OverrideExecute = Execute;
				Flags = flags;
			}
			public Query(string name, QueryFlags flags = 0)
			{
				OverrideExecute = Execute;
				Flags = flags;
				_name = name;
			}

			public string Name
			{
				get
				{
					if (_name == null)
						return GetType().Name;
					return _name;
				}
			}
			public DateTime ReqStartTime;

			public Api.ResultSet ResultSet = null;
			public int RecordsAffected { get; set; }
			public Engine.Framework.Callback ResponseCallBack { get; set; }
			//public Engine.Framework.ErrorCallback ErrorCallBack { get; set; }
			public virtual string Host { get; }


			public Engine.Framework.Callback OverrideExecute { get; set; }

			
			public QueryFlags Flags { get; protected set; }
			public bool HasError { get { return Error != 0; } }
			public int Error { get; protected set; }
			public string ErrorDesc { get; protected set; }
			public string StackInfo { get; protected set; }
			public System.Exception Exception { get; protected set; }
			public IErrorHandler ErrorHandler { get; protected set; }

			public void SetError(int error, string desc = null)
			{
				this.Error = error;
				this.ErrorDesc = desc;
			}
			public void SetException(Exception e)
			{
				SetResult(e);
			}

			internal protected virtual void SetResult(int result)
			{
				this.Error = result;
				TCS?.SetResult(result);
			}
			internal protected virtual void SetResult(Exception e)
			{
				this.Exception = e;
				if (e is Framework.GameException)
					this.Error = ((Framework.GameException)e).ErrorCode;
				else
					this.Error = -1;
				this.ErrorDesc = e.Message;
				this.StackInfo = e.StackTrace;
				TCS?.SetException(e);

			}
			public virtual void Execute() { }

			global::System.Threading.Tasks.TaskCompletionSource<int> TCS = null;
			public virtual global::System.Threading.Tasks.Task<int> ExecuteAwaitable()
			{
				TCS = new global::System.Threading.Tasks.TaskCompletionSource<int>();
				ResponseCallBack = null;
				Engine.Database.Driver.Instance.Request(this);
				return TCS.Task;
			}

			public virtual void ExecuteAsync(Engine.Framework.IErrorHandler errorHandler, Engine.Framework.Callback callback = null)
			{
				ErrorHandler = errorHandler;
				if (callback != null) { ResponseCallBack = callback; }
				Engine.Database.Driver.Instance.Request(this);
			}

			public virtual IEnumerable<string> GetHost()
			{
				yield break;
			}

			private string _name;

		}
		public static Driver Instance = new Engine.Database.Driver();


		public class NotFoundProcedure : Exception
		{
			public NotFoundProcedure(string value) { Name = value; }
			private string Name;
			public override string Message
			{
				get
				{
					return "NotFoundProcedure " + Name;
				}
			}
		};

		//public class ResultError : Exception
		//{
		//	public ResultError(int code) { ErrorCode = code; }
		//	public int ErrorCode { get; private set; }
		//};

#if SINGLE_QUEUE
		private BlockingCollection<Query> queries;
#else
		private BlockingCollection<Query>[] queries;
#endif
		//private static ConcurrentQueue<Query>[] responses;
		private int process = 0;
		private Thread[] threads;
		private bool isOpen = false;

		static protected Dictionary<string, ISession> sessions = new Dictionary<string, ISession>();

		static protected ISession[] arrSessions;
		static public int SessionCount { get { return sessions.Count; } }
		static public int[] Benchmark_QueryCounts;
		//static public int[] Benchmark_ResponseCounts;
		static public void AddSession<T>(string db, T value) where T : ISession
		{

			ISession session;
			if (sessions.TryGetValue(db, out session) == true)
			{
				session.CopyFrom(value);
			}
			else
			{
				sessions.Add(db, value);
			}

			arrSessions = sessions.Values.ToArray();

		}

		static internal void DisposeSessions()
		{
			foreach (var s in arrSessions)
			{
				try
				{
					s.Dispose();

				}
				catch (Exception e)
				{
					Console.WriteLine("Dispose Sessions Exception !!!!!!\n" + e);

				}
			}
		}

		static public void BeginTransaction()
		{
			foreach (var s in arrSessions)
			{
				try
				{
					s.Open();
					s.BeginTransaction();
				}
				catch (Exception e)
				{
					Console.WriteLine("Begin Sessions Exception !!!!!!\n" + e);
					throw;
				}

			}
		}
		static public void CommitSessions()
		{
			foreach (var s in arrSessions)
			{
				try
				{
					s.Commit();
				}
				catch (Exception e)
				{
					Console.WriteLine("Commit Sessions Exception !!!!!!\n" + e);
					throw;
				}

			}
		}

		static public void RollbackSessions()
		{
			foreach (var s in arrSessions)
			{
				try
				{
					s.Rollback();
				}
				catch (Exception e)
				{
					Console.WriteLine("Rollback Sessions Exception !!!!!!\n" + e);
				}
			}
		}

		static public ISession GetSession(string db)
		{
			ISession session;
			if (sessions.TryGetValue(db, out session) == true)
			{
				return session;
			}
			return null;
		}

		public void Run()
		{

			if (isOpen == true) return;

			isOpen = true;


			foreach (var e in sessions)
			{
				e.Value.Initialize();
			}

			threads = new Thread[Engine.Framework.Api.ThreadCount];
#if SINGLE_QUEUE
			Benchmark_QueryCounts = new int[1];
			queries = new BlockingCollection<Query>();
#else
			Benchmark_QueryCounts = new int[Engine.Framework.Api.ThreadCount];
			queries = new BlockingCollection<Query>[Engine.Framework.Api.ThreadCount];
#endif
			//responses = new ConcurrentQueue<Query>[Engine.Framework.Api.ThreadCount];
			//Benchmark_ResponseCounts = new int[Engine.Framework.Api.ThreadCount];

			for (int i = 0; i < Engine.Framework.Api.ThreadCount; ++i)
			{
				int strand = i;
#if SINGLE_QUEUE
#else
				queries[strand] = new BlockingCollection<Query>();
#endif
				//responses[strand] = new ConcurrentQueue<Query>();

				threads[strand] = new Thread(() =>
				{
					try
					{
						Poll(strand);
					}
					catch (Exception e)
					{
						Console.WriteLine(e);
					}
				});
				threads[strand].Name = "DB.Worker" + (strand + 1);
				threads[strand].Start();

			}

		}

		virtual protected bool IsOk()
		{
			return isOpen || (process > 0);
		}

		public void Request(Query query)
		{
			query.ReqStartTime = DateTime.Now;
#if SINGLE_QUEUE
			queries.Add(query);
#else
			queries[Engine.Framework.Layer.CurrentStrand].Add(query);
#endif
		}

		public void Close()
		{
			isOpen = false;

			for (int i = 0; i < Engine.Framework.Api.ThreadCount; ++i)
			{

				threads[i].Join();

			}

		}

		protected bool Pop(int strand, out Query query)
		{
#if SINGLE_QUEUE
			return queries.TryTake(out query, 1000);
#else
			return queries[strand].TryTake(out query, 1000);
#endif
		}

		protected void Poll(int strand)
		{
			var task = new Engine.Framework.Task(Singleton<Database.Api.Layer>.Instance);
			task.UID = strand;
			while (IsOk())
			{
				
				Query query = null;
				while (Pop(strand, out query) == true)
				{
#if SINGLE_QUEUE
					Benchmark_QueryCounts[0] = queries.Count + 1;
#else
					Benchmark_QueryCounts[strand] = queries[strand].Count+1;
#endif
					//Benchmark_ResponseCounts[strand] = responses[strand].Count+1;

					try
					{
						query.SetResult(0);

						if (!query.Flags.HasFlag(QueryFlags.NoTransaction))
						{
							BeginTransaction();
						}
						Stopwatch sw = new Stopwatch();
						sw.Start();
						query.OverrideExecute();
						sw.Stop();
						float elapsedTime = (float)sw.Elapsed.TotalSeconds;
						if (Driver.Benchmark_MaxPureQueryTime < elapsedTime)
							Driver.Benchmark_MaxPureQueryTime = elapsedTime;
						Driver.Benchmark_QueryTimeDic[query.Name] = elapsedTime;

						if (!query.Flags.HasFlag(QueryFlags.NoTransaction))
						{
							if (query.Error == 0)
								CommitSessions();
							else
								RollbackSessions();
						}
					}
					catch (Exception e)
					{
						Debug.WriteLine(e.Message);
						if (!query.Flags.HasFlag(QueryFlags.NoTransaction))
							RollbackSessions();
						query.SetResult(e);
					}
					finally
					{
						var curTime = DateTime.Now;
						var elapsedTime = (float)(curTime - query.ReqStartTime).TotalSeconds;
						if (Driver.Benchmark_MaxQueryTime < elapsedTime)
							Driver.Benchmark_MaxQueryTime = elapsedTime;
						if (Driver.Benchmark_MaxQueryTimeOn1Min < elapsedTime)
							Driver.Benchmark_MaxQueryTimeOn1Min = elapsedTime;
						if (Driver.Benchmark_MaxQueryTimeOn10Min < elapsedTime)
							Driver.Benchmark_MaxQueryTimeOn10Min = elapsedTime;

						if (Driver.Benchmark_1MinTime.Minute != curTime.Minute)
						{
							if (Driver.Benchmark_10MinTime.Minute%10 != curTime.Minute%10)
							{
								Driver.Benchmark_10MinTime = curTime;
								Driver.Benchmark_MaxQueryTimeOn10Min = 0;
							}
							Driver.Benchmark_1MinTime = curTime;
							Driver.Benchmark_MaxQueryTimeOn1Min = 0;
							Driver.Benchmark_MaxPureQueryTime = 0;
						}
						DisposeSessions();
						if (query.Error == 0 || query.ErrorHandler == null)
							task.PostMessage(query.ResponseCallBack);
						else
						{
							Query q = query; // loop에 의해 query는 null이 되므로.
							task.PostMessage(() =>
							{
								q.ErrorHandler.OnError(q.Error, q.ErrorDesc, q.StackInfo);
							});
						}

					}
				}

			}


		}


		public uint GetQueryCount()
		{
#if SINGLE_QUEUE
			return (uint)queries.Count;
#else

			uint count = 0;
			foreach (var p in queries)
			{
				count += (uint)p.Count;
			}

			return count;
#endif
		}
	}
}
