using System;
using System.Collections.Concurrent;
using System.Collections.Generic;
using System.Diagnostics;
using System.Linq;
using System.Text;
using System.Threading;
using System.Threading.Tasks;

namespace Engine.Framework
{
	public class Layer
	{
		static int uidGen = 0;
		int uid;

		public static int CurrentStrand { get => currentStrand.Value; }
		internal static ThreadLocal<int> currentStrand = new ThreadLocal<int>();
		public static ThreadLocal<float> currentElapsed = new ThreadLocal<float>();
		public static ThreadLocal<int> currentMsgLoop = new ThreadLocal<int>();
		public static ThreadLocal<string> currentDebug = new ThreadLocal<string>();
		internal ConcurrentDictionary<int, ConcurrentQueue<Task>> _entities = new ConcurrentDictionary<int, ConcurrentQueue<Task>>();
		internal ConcurrentDictionary<int, ConcurrentQueue<Task>> _waitClose = new ConcurrentDictionary<int, ConcurrentQueue<Task>>();


		internal static ParallelOptions options = new ParallelOptions() { MaxDegreeOfParallelism = Engine.Framework.Api.ThreadCount };
		public Layer()
		{
			int nextUid = Interlocked.Increment(ref Layer.uidGen);
			uid = nextUid;

			if (options.MaxDegreeOfParallelism != Engine.Framework.Api.ThreadCount)
			{
				options = new ParallelOptions() { MaxDegreeOfParallelism = Engine.Framework.Api.ThreadCount };
			}

			for (int i = 0; i < Engine.Framework.Api.ThreadCount; ++i)
			{
				_entities.TryAdd(i, new ConcurrentQueue<Task>());
				_waitClose.TryAdd(i, new ConcurrentQueue<Task>());
			}
		}

		public virtual int OnUpdate(LayerUpdateTP tp) { return 0; }
		public static ThreadLocal<Task> CurrentTask = new ThreadLocal<Task>();
		public float Benchmark_LayerUpdateTime = 0;

		public DateTime[] LastStrandRunTimes = null;
		public float[] Benchmark_LastStrandRunTimes = null;
		public int[] Benchmark_LastStrandMsgCnt = null;
		internal virtual int Update(LayerUpdateTP tp)
		{
			if (LastStrandRunTimes == null)
			{
				LastStrandRunTimes = new DateTime[Api.ThreadCount];
				Benchmark_LastStrandRunTimes = new float[Api.ThreadCount];
				Benchmark_LastStrandMsgCnt = new int[Api.ThreadCount];
				for (int i = 0; i < Api.ThreadCount; i++)
					LastStrandRunTimes[i] = DateTime.Now;
					
			}
			DateTime curTime = DateTime.Now;

			Stopwatch sw = new Stopwatch();
			sw.Start();

			int remainTask = OnUpdate(tp);

			Parallel.ForEach(_waitClose, options, (tasks) =>
			{
				Task task = null;
				int max = tasks.Value.Count;
				while (max > 0)
				{
					--max;
					if (tasks.Value.TryDequeue(out task) == false)
					{
						break;
					}
					
					if (task.Strand != tasks.Key)
					{
						Close(task);
						
						continue;
					}

					Layer.currentStrand.Value = tasks.Key;

					CurrentTask.Value = task;

					try
					{
						task.OnClose();
					}
					catch (Exception e)
					{
						Console.WriteLine(e);
					}
					finally
					{
						CurrentTask.Value = null;
					}

				}

				if (tasks.Value.Count > 0)
				{
					Interlocked.Increment(ref remainTask);
				}


			});

			var tasksArray = _entities.ToArray();
			foreach(var tasksKV in tasksArray)
			{
				var tasks = tasksKV.Value.ToArray();
				foreach (var task in tasks)
				{
					foreach (var msgCtx in task.messages)
					{
						msgCtx.seq++;
					}
				}
			}

			Parallel.ForEach(_entities, options, (tasksKV) => {


				Task task = null;

				int curStrand = tasksKV.Key;
				ConcurrentQueue<Task> curTaskQ = tasksKV.Value;

				int max = curTaskQ.Count;

				bool benchmarkFlag = true;

				while (max > 0)
				{
					--max;
					if (curTaskQ.TryDequeue(out task) == false)
					{
						if (this.GetType().Name == "UserLayer")
							Console.WriteLine("Break1");
						break;
					}

					if (benchmarkFlag)
					{
						benchmarkFlag = false;

						Benchmark_LastStrandRunTimes[curStrand] = (float)(curTime - LastStrandRunTimes[curStrand]).TotalSeconds;
						LastStrandRunTimes[curStrand] = curTime;
						Benchmark_LastStrandMsgCnt[curStrand] = task.messages.Count;
					}
					else
					{
						if (Benchmark_LastStrandMsgCnt[curStrand] < task.messages.Count)
							Benchmark_LastStrandMsgCnt[curStrand] = task.messages.Count;
					}

					Layer.currentStrand.Value = curStrand;
					task.interrupted = false;
					//if (task.ToRun())
					{
						CurrentTask.Value = task;
						try
						{
							for (int c = 0; task.messages.Count > 0 && c < 5 && task.interrupted == false && task.Strand == curStrand; ++c)
							{
								//Engine.Framework.Callback callback = null;
								Task.MsgContext mc;
								//if (task.messages.TryDequeue(out callback) == false) { break; }
								if (task.messages.TryDequeue(out mc) == false)
								{
									if (this.GetType().Name == "UserLayer")
										Console.WriteLine("msg deque fail.");
									break;
								}
								var callback = mc.callback;
								try
								{
									Layer.currentElapsed.Value = (float)(DateTime.Now - mc.time).TotalSeconds;
									Layer.currentMsgLoop.Value = mc.seq;
									Layer.currentDebug.Value = $"currSt:{currentStrand}";
									callback();
								}
								catch (Exception e)
								{
									task.OnException(e);

								}

							}

						}
						catch (Exception ee)
						{
							Console.WriteLine(ee);
						}
						finally
						{
							CurrentTask.Value = null;
						}

						task.interrupted = false;
						//task.ToIdle();
						//if (task.IsPost())
						//{
						//	if (task.ToWait())
						//	{
						//		Post(task);
						//	}
						//}
					}
					//else
					//{
					//	if (this.GetType().Name == "UserLayer")
					//		Console.WriteLine("ToRun false.");
					//}
				}

				if (tasksKV.Value.Count > 0)
				{
					Interlocked.Increment(ref remainTask);
				}


			});

			sw.Stop();
			Benchmark_LayerUpdateTime = (float)sw.Elapsed.TotalSeconds;

			return remainTask;
		}
		internal void Post(Task e)
		{

			ConcurrentQueue<Task> tasks = null;

			if (_entities.TryGetValue(e.Strand, out tasks) == false)
			{
				return;
			}

			tasks.Enqueue(e);
		}

		internal void Close(Task entity)
		{
			ConcurrentQueue<Task> tasks = null;
			if (_waitClose.TryGetValue(entity.Strand, out tasks) == false)
			{
				return;
			}
		}

		internal void Close()
		{
		}

		static int rand;
		public static int NextRand()
		{
			return Interlocked.Increment(ref rand);
		}
	}


}
