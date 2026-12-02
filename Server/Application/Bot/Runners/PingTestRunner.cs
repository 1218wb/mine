using Basis.CDB;
using Protocol.Entities;
using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Linq;
using System.Text;
using System.Threading;
using System.Threading.Tasks;

namespace Bot.Runners
{
	class PingTestRunner : TestRunner
	{
		[TestArg(Default = 10)]
		int WaitSeconds = 10;

		Random _random = new Random();

		public override void InitClient(TaskEntry entry)
		{
			base.InitClient(entry);

		}

		public async override Task TestOnce(TaskEntry entry)
		{
			await entry.Client.LoginAsync();
			var client = entry.Client;

			await Delay(1000);

			for (int i = 0; i < 100000; i++)
			{
				await entry.Client.SendPingAsync();

				await Delay(Math.Max(1, WaitSeconds) * 1000);
			}

			client.Disconnect();
		}

		bool CanDoHandAction(Seat seat)
		{
			
			if (seat != null && !seat.HasFold && seat.IsWorker && seat.Money > 0)
				return true;
			return false;
		}
		
	}
}
