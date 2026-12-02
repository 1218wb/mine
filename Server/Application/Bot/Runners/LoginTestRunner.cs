using Basis.CDB;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace Bot.Runners
{
	class LoginTestRunner : TestRunner
	{
		public override void InitClient(TaskEntry entry)
		{
			base.InitClient(entry);
		}

		public async override Task TestOnce(TaskEntry entry)
		{
			await entry.Client.LoginAsync();
			
			await Task.Delay(2000);

			entry.Client.Disconnect();
		}
	}
}
