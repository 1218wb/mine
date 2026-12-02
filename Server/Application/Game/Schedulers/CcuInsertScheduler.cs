using Application.Game.Entities;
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
	// 1분마다 동접 테이블에 현재 유저수 기록
	public class CcuInsertScheduler : Engine.Framework.Scheduler
	{
		public CcuInsertScheduler()
		{
		}

		protected override void OnUpdate()
		{
			int userCount = 0;
			lock (UserTask._loginUsers)
			{
				userCount = UserTask._loginUsers.Count;
			}

			var query = new CcuInsertQuery();
			DateTime korTime = DateTime.UtcNow + TimeSpan.FromHours(9);
			
			query.i_Id = korTime.Year * 10000 + korTime.Month * 100 + korTime.Day;
			query.i_MinuteIdx = korTime.Hour * 60 + korTime.Minute;
			query.i_UserCnt = userCount;

			query.ExecuteAsync(Engine.Framework.Api.EH, () =>
			{
			});
		}		
	}
}
