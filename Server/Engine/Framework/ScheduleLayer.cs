using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace Engine.Framework
{
	internal class ScheduleLayer : Engine.Framework.Layer
	{
		public override int OnUpdate(LayerUpdateTP tp)
		{
			return base.OnUpdate(tp);
		}

		internal override int Update(LayerUpdateTP tp)
		{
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
			});

			long now = DateTime.UtcNow.Ticks;
			Parallel.ForEach(_entities, options, (tasks) => {


				Task task = null;

				int max = tasks.Value.Count;
				while (max > 0)
				{
					--max;
					if (tasks.Value.TryDequeue(out task) == false)
					{
						break;
					}

					Scheduler scheduler = task as Scheduler;
					if (scheduler == null) continue;

					if (scheduler.Next > now)
					{
						Post(task);
						continue;
					}

					scheduler.Next = DateTime.UtcNow.AddMilliseconds(scheduler.interval).Ticks;
					Layer.currentStrand.Value = tasks.Key;
					CurrentTask.Value = task;
					if (task.ToRun())
					{
						task.OnUpdate();

						try
						{
							for (int c = 0; task.messages.Count > 0 && c < 5 && task.interrupted == false && task.Strand == tasks.Key; ++c)
							{
								
								if (task.messages.TryDequeue(out Task.MsgContext mc) == false) { break; }
								var callback = mc.callback;
								//if (task.messages.TryDequeue(out Callback callback) == false) { break; }
								try
								{
									callback();
								}
								catch (Exception e)
								{
									task.OnException(e);
								}
							}
						}
						catch (Exception e)
						{
							Console.WriteLine(e);
						}

						if (task.ToIdle())
						{
							if (task.ToWait())
							{
								Post(task);
							}
						}
					}


				}
			});

			return 0;
		}
	}
}
