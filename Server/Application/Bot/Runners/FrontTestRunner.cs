using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace Bot.Runners
{
	class FrontTestRunner : TestRunner
	{
		public override void InitClient(TaskEntry entry)
		{
			entry.Client.IsFrontClient = true;
		}
		public async override Task TestOnce(TaskEntry entry)
		{
			await entry.Client.ContactFrontAsync();
			//await Task.Delay(60000);
			//entry.Client.Disconnect();
		}
	}

	

}
