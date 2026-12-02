using Engine.Framework;
using League.Entities;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace League
{
	public class LeagueLayer : Engine.Framework.Layer
	{
		int _curDayNo;

		LeagueContainer _leagueContainer = new LeagueContainer();

		Engine.Framework.Task _requestTask;

		public LeagueLayer()
		{
			_curDayNo = League.Api.GetLeagueDayNo();
			_leagueContainer.Init(_curDayNo);

			

			_requestTask = new Engine.Framework.Task(this);
		}

		public void OnRequest(LeagueRequest req)
		{
			_requestTask.PostMessage(() =>
			{
				req.OnExecute();
				req.ResponseCallBack?.Invoke();
			});
		}


		public override int OnUpdate(LayerUpdateTP tp)
		{
			checkDayNoAndTrySettlement();

			_leagueContainer.IncReqSeq();

			return 0;
		}

		void checkDayNoAndTrySettlement()
		{
			int newDayNo = League.Api.GetLeagueDayNo();
			if (newDayNo != _curDayNo)
			{
				_curDayNo = newDayNo;
				_leagueContainer.StartSettlement(newDayNo);
			}
		}
	}
}
