using Application.Game.Queries;
using Basis.Data;
using Basis.Data.Models;
using Engine.Framework;
using Newtonsoft.Json;
using System;
using System.Collections.Generic;
using static Engine.Database.Driver;

namespace Application.Game.Schedulers
{
	public class ZombiCheckScheduler : Engine.Framework.Scheduler
	{
		public ZombiCheckScheduler()
		{
		}

		protected override void OnUpdate()
		{
			TcpAgent.DisconnectZombiTcps();
		}		
	}
}
