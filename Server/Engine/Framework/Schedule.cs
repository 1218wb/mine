using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace Engine.Framework
{
	public class Scheduler : Engine.Framework.Task
	{
		ResultCb _onResult;

		public Scheduler() : base(Engine.Framework.Singleton<ScheduleLayer>.Instance)
		{
		}

		public interface IResultContext
		{
		}

		public delegate void ResultCb(IResultContext ctx);

		//new public bool PostMessage(Callback callback)
		//{
		//    return false;
		//}

		protected void InvokeResultCallback(IResultContext ctx)
		{
			if (_onResult != null)
				_onResult(ctx);
		}

		/// <summary>
		/// 
		/// </summary>
		/// <param name="second">스케쥴 간격</param>
		/// <param name="runFirst">지금 바로 실행하고 스케쥴링될 것인가</param>
		/// <param name="onResult">스케쥴 작업시(OnUpdate) 그 결과를 리턴받는 콜백</param>
		public void Run(int second, bool runFirst = false, ResultCb onResult = null)
		{
			if (runFirst)
				Next = DateTime.UtcNow.Ticks;
			else
				Next = DateTime.UtcNow.AddSeconds(second).Ticks;

			interval = second * 1000;

			_onResult = onResult;

			if (ToWait())
			{
				layer.Post(this);
			}
		}

		internal int interval = 0;
		internal long Next = 0;
	}
}
