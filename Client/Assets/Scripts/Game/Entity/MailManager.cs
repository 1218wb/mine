using Basis.CDB;
using Protocol.Entities;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace Game.Entity
{
	public class MailManager
	{
		static MailManager _instance;
		public static MailManager Instance
		{
			get
			{
				if (_instance == null)
					_instance = new MailManager();
				return _instance;
			}
		}

		public int NotiCnt { get; private set; }

		public List<Mail> PersonalMails { get; private set; } = new List<Mail>();
		public List<Mail> GlobalMails { get; private set; } = new List<Mail>();

		public MailManager()
		{
			GameEvents.OnLazyUpdate -= onLazyUpdate;
			GameEvents.OnLazyUpdate += onLazyUpdate;
		}

		public void OnLogin(Protocol.Actions.Login msg)
		{
			NotiCnt = msg.GlobalMailCnt + msg.PersonalMailCnt;

			GameEvents.OnMailsModified();
		}

		public void OnRespMailStatus(Protocol.Actions.GetMailStatus msg)
		{
			PersonalMails.Clear();
			PersonalMails.AddRange(msg.PersonalMails);
			GlobalMails.Clear();
			GlobalMails.AddRange(msg.GlobalMails);
			NotiCnt = calcValidMailCount();

			GameEvents.OnMailsModified();
		}

		public void OnResp_ConsumeMail(Protocol.Actions.ConsumeMail msg)
		{
			if (msg.IsGlobalMail)
			{
				var mail = GlobalMails.Find(m => m.Id == msg.Id);
				if (mail != null) GlobalMails.Remove(mail);
			}
			else
			{
				var mail = PersonalMails.Find(m => m.Id == msg.Id);
				if (mail != null) PersonalMails.Remove(mail);
			}
			NotiCnt = calcValidMailCount();

			GameEvents.OnMailsModified();
		}

		int calcValidMailCount()
		{
			int count = 0;
			DateTime timeFrom = ServerClock.Time - TimeSpan.FromDays(MiscCDB.Instance.MailExpirationDays);
			foreach (var mail in PersonalMails)
				if (mail.SendTime >= timeFrom.Ticks)
					count++;
			foreach (var mail in GlobalMails)
				if (mail.SendTime >= timeFrom.Ticks)
					count++;
			return count;
		}

		void onLazyUpdate(LazyUpdateType type)
		{
			if(type == LazyUpdateType.Every1m)
			{
				if (PersonalMails.Count > 0 || GlobalMails.Count > 0)
				{
					int newNotiCnt = calcValidMailCount();
					if (NotiCnt != newNotiCnt)
					{
						NotiCnt = newNotiCnt;
						GameEvents.OnMailsModified();
					}
				}
			}
		}
	}
}
