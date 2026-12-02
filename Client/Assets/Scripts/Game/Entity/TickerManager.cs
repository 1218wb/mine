using Protocol.Entities;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace Game.Entity
{
	public class TickerManager
	{
		static TickerManager _instance;
		public static TickerManager Instance
		{
			get
			{
				if (_instance == null)
					_instance = new TickerManager();
				return _instance;
			}
		}

		public TickerStatus Status { get; private set; }

		bool _isActivated = false;

		public TickerManager()
		{
			Status = new TickerStatus() { };

			GameEvents.OnLazyUpdate += OnLazyUpdate;
		}

		public void OnLogin(Protocol.Actions.Login msg)
		{
			Status = msg.TickerStatus ?? new TickerStatus();
			//Status.TimeFrom = (ServerClock.Time + TimeSpan.FromSeconds(4)).Ticks;
			//Status.TimeTo = (ServerClock.Time + TimeSpan.FromSeconds(5000)).Ticks;
			//Status.Message = "안녕하세요. 티커 메시지 입니다. 감사합니다. ";
		}

		public void OnSyncTickerInfo(Protocol.Sync.TickerInfo msg)
		{
			this.Status = msg.TickerStatus ?? new TickerStatus();
		}

		void OnLazyUpdate(LazyUpdateType lazyType)
		{
			if (lazyType == LazyUpdateType.Every1s)
			{
				long curTime = ServerClock.Time.Ticks;
				bool isTimeToActivate = Status.TimeFrom != 0 && Status.TimeFrom <= curTime && curTime <= Status.TimeTo && !string.IsNullOrEmpty(Status.Message);
				if (_isActivated != isTimeToActivate)
				{
					_isActivated = isTimeToActivate;
					GameEvents.OnTickerModified();
				}
			}
		}
	}
}
