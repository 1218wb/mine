using Basis.Data.Models;
using Engine.Database;
using Engine.Framework;
using Protocol.Entities;
using Protocol.Actions;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using RoomServer;
using RoomServer.HoldemLogic;
using Application.Game.Queries;
using Basis.CDB;
using Newtonsoft.Json;

namespace Application.Game.Entities
{
	public partial class UserTask
	{
		public void OnMessage(INotifier notifier, GetMailStatus msg)
		{
			DateTime mailTimeFrom = ServerClock.Time - TimeSpan.FromDays(MiscCDB.Instance.MailExpirationDays);

			// 개인 메일
			PlayerProfile profile = JsonConvert.DeserializeObject<PlayerProfile>(Player.ProfileJ);
			GetPersonalMailsQuery pmailQuery = new GetPersonalMailsQuery() { i_PlayerId = Player.Id, i_LangType = profile.Lang, i_TimeFrom = mailTimeFrom };
			pmailQuery.ExecuteAsync(this, () =>
			{
				foreach (var mail in pmailQuery.o_Mails)
					msg.PersonalMails.Add(ToProto(mail));

				// 전체 메일
				PlayerGlobalMailStatus gmailStatus = JsonConvert.DeserializeObject<PlayerGlobalMailStatus>(Player.GMailStatusJ);
				var gmails = Singleton<Schedulers.GlobalMailCacheScheduler>.Instance.GlobalMails;
				// 유효한 메일을 추린다.
				foreach (var gmail in gmails)
				{
					// Base ID 이하이면 이미 받은 메일.
					// IDs는 받은 메일들.
					if (gmailStatus.Base < gmail.Id && (gmailStatus.IDs == null || !gmailStatus.IDs.Contains(gmail.Id)))
						if (gmail.SendTime >= mailTimeFrom)
							msg.GlobalMails.Add(ToProto(gmail, (Const.LangType)profile.Lang));
				}

				notifier.Response(msg);
			});
		}

		Protocol.Entities.Mail ToProto(Basis.Data.Models.Mail mail)
		{
			return new Protocol.Entities.Mail()
			{
				Id = mail.Id,
				SendTime = mail.SendTime.Ticks,
				Sender = mail.Sender,
				Recipient = mail.Recipient,
				Msg = mail.Msg,
				RewardType = mail.RewardType,
				RewardCnt = mail.RewardCnt,
			};
		}

		Protocol.Entities.Mail ToProto(Basis.Data.Models.MailWithLocalTexts mail, Const.LangType langType)
		{
			string msg = null;
			switch(langType)
			{
				case Const.LangType.ENG:
					msg = mail.Msg_EN;
					break;
				case Const.LangType.KOR:
					msg = mail.Msg_KO;
					break;
				case Const.LangType.ARA:
					msg = mail.Msg_AR;
					break;
			}
			if (msg == null)
				msg = mail.Msg;

			return new Protocol.Entities.Mail()
			{
				Id = mail.Id,
				SendTime = mail.SendTime.Ticks,
				Sender = mail.Sender,
				Recipient = mail.Recipient,
				Msg = msg,
				RewardType = mail.RewardType,
				RewardCnt = mail.RewardCnt,
			};
		}
		
	}
}