using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace Bot
{
	public class TaskEntry
	{
		public int EntryIndex;
		public int RepeatNo;
		public BotClientTask Client;
		public WeakReference<BotClientTask> TaskRef;
		public string ErrorString;
		public string StackTrace;
		public Task Task;
	}
}
