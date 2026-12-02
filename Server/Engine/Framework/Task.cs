using System;
using System.Collections.Concurrent;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading;
using System.Threading.Tasks;

namespace Engine.Framework
{
	public class Task
	{
		public int UID
		{
			get => uid;
			set
			{
				uid = value;
				Strand = value;
			}
		}

		public int Strand { get; private set; }
		
		
		public int uid = 0;
		public Task(Layer layer)
		{
			this.layer = layer;
			int next = Layer.NextRand();
			//FIXME: 불균형
			Strand = (int)(next % Engine.Framework.Api.ThreadCount);
}
		internal enum State
		{
			IDLE = 0,
			WAIT,
			RUN,
			RUN_LOCK,
			CLOSING,
			CLOSE,
		}
		protected internal int post = 0;
		protected int state = (int)State.IDLE;
		internal bool interrupted = false;
		internal Layer layer;
		//public delegate void Callback();
		internal class MsgContext
		{
			public long startTick;
			public int seq;
			public DateTime time;
			public Callback callback;
		}
		internal ConcurrentQueue<MsgContext> messages = new ConcurrentQueue<MsgContext>();

		internal protected virtual void OnClose()
		{

		}

		public bool IsClose()
		{
			if (state == (int)State.CLOSING || state == (int)State.CLOSE)
			{
				return true;
			}
			return false;
		}

		protected internal virtual void OnUpdate()
		{
		}

		public void Update()
		{
			Task.MsgContext mc = new MsgContext();
			mc.callback = this.OnUpdate;
			mc.time = DateTime.Now;
			//messages.Enqueue(this.OnUpdate);
			messages.Enqueue(mc);

			if (ToWait())
			{
				layer.Post(this);
			}
		}
		public void Close()
		{

			if (Interlocked.Exchange(ref state, (int)State.CLOSE) == (int)State.CLOSE) { return; }
			this.Interrupt();
			layer.Close(this);

			//Engine.Framework.Layers.Entity.Close(this);

		}

		public void Interrupt()
		{
			interrupted = true;
		}

		internal bool ToRun()
		{
			Interlocked.Exchange(ref post, 0);
			if (Interlocked.CompareExchange(ref state, (int)State.RUN, (int)State.WAIT) == (int)State.WAIT)
			{
				return true;
			}
			return false;
		}
		internal bool ToRunLock()
		{
			Interlocked.Exchange(ref post, 0);
			if (Interlocked.CompareExchange(ref state, (int)State.RUN_LOCK, (int)State.RUN) == (int)State.RUN)
			{
				return true;
			}
			return false;
		}
		internal bool ToRunUnlock()
		{
			Interlocked.Exchange(ref post, 0);
			if (Interlocked.CompareExchange(ref state, (int)State.RUN, (int)State.RUN_LOCK) == (int)State.RUN_LOCK)
			{
				return true;
			}
			return false;
		}
		internal bool ToWait()
		{

			Interlocked.Increment(ref post);
			if (Interlocked.CompareExchange(ref state, (int)State.WAIT, (int)State.IDLE) == (int)State.IDLE)
			{
				return true;
			}

			return false;
		}
		internal bool ToIdle()
		{
			if (Interlocked.CompareExchange(ref state, (int)State.IDLE, (int)State.RUN) == (int)State.RUN)
			{
				return true;
			}
			return false;
		}

		public bool PostMessage(Callback callback, long debugTicks=0)
		{
			if (callback == null) { return false; }
			if (state == (int)State.CLOSE) { return false; }

			Task.MsgContext mc = new MsgContext();
			mc.callback = callback;
			mc.startTick = debugTicks;
			mc.time = DateTime.Now;
			messages.Enqueue(mc);
			//messages.Enqueue(callback);

			//if (ToWait())
			{
				layer.Post(this);
			}
			return true;
		}

		internal protected virtual void OnException(Exception e)
		{
			Console.WriteLine(e);
			Console.WriteLine(e.InnerException);
		}

		protected internal bool IsPost()
		{
			return (post > 0) || (messages.Count > 0);
		}

	}

}
