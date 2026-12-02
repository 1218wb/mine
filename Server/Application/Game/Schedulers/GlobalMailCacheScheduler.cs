using Application.Game.Queries;
using Basis.CDB;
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
	public class GlobalMailCacheScheduler : Engine.Framework.Scheduler
	{
		DateTime? _prevCheckTime;

		public List<MailWithLocalTexts> GlobalMails { get; private set; } = new List<MailWithLocalTexts>();
		bool _isFirst = true;

		public class ResultContext : IResultContext
		{
			public bool IsFirst;
		}

		public GlobalMailCacheScheduler()
		{
			_prevCheckTime = new DateTime(1);
		}

		protected override void OnUpdate()
		{
			DateTime? modTime = SnippetsContainer.Instance.Snippets.Find(s => s.Id == SnippetIDs.GlobalMailsModTime)?.TimeVal;
			if (_prevCheckTime != modTime)
			{
				_prevCheckTime = modTime;

				DateTime expireTime = ServerClock.Time - (TimeSpan.FromDays(MiscCDB.Instance.MailExpirationDays) + TimeSpan.FromSeconds(10));
				GetGlobalMailsQuery query = new GetGlobalMailsQuery() { i_TimeFrom = expireTime };
				query.ExecuteAsync(Engine.Framework.Api.EH, () =>
				{
					GlobalMails = query.o_Mails;
					InvokeResultCallback(new ResultContext() { IsFirst = _isFirst });
					_isFirst = false;
				});
			}
		}

	}
}
