using Application.Game.Queries;
using Basis.Data;
using Basis.Data.Models;
using Engine.Framework;
using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using static Engine.Database.Driver;

namespace Application.Game.Schedulers
{
	public class ReservedMailFetchScheduler : Engine.Framework.Scheduler
	{
		DateTime _prevCheckTime;
		DateTime _prevCheckTime2;
		bool _isFirst = true;

		List<Mail> _globalMails = new List<Mail>();

		public ReservedMailFetchScheduler()
		{
			_prevCheckTime = new DateTime(0);
		}

		protected override void OnUpdate()
		{
			DateTime nowTime = ServerClock.Time;

			// 1분마다 예약된 메일들 중 실행대상 수집
			DateTime resMailsLastModTime = SnippetsContainer.Instance.ModTimes.ReservedMails;
			if (_prevCheckTime.Minute != nowTime.Minute && (_isFirst || _prevCheckTime2 != resMailsLastModTime))
			{
				_isFirst = false;
				_prevCheckTime = nowTime;
				_prevCheckTime2 = resMailsLastModTime;

				doFetch();
			}
		}

		void doFetch()
		{
			GetReservedMailsQuery query = new GetReservedMailsQuery();
			query.i_curTime = ServerClock.Time;
			query.Execute();
			var reservedMails = query.o_Mails;

			bool hasGlobalMails = false;

			foreach(var mail in reservedMails)
			{
				ReservedMailsFetchQuery runQuery = new ReservedMailsFetchQuery() { i_ReservedMail = mail };
				if (mail.Recipient == 0)
					hasGlobalMails = true;

				bool isLast = mail == reservedMails.Last();

				runQuery.ExecuteAsync(Engine.Framework.Api.EH, (isLast && hasGlobalMails) ? 
					() => {
						SetSnippetQuery setSnippetQuery = new SetSnippetQuery() { i_Id = SnippetIDs.GlobalMailsModTime, i_TimestampAuto = true };
						setSnippetQuery.ExecuteAsync(Engine.Framework.Api.EH);
					
					}
					: (Engine.Framework.Callback)null
				);
				
			}
		}
	}
}
