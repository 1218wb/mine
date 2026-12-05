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
using Engine.Framework.Utils;

namespace Application.Game.Entities
{
	public partial class UserTask
	{
		public void OnMessage(INotifier notifier, ConsumeMail msg)
		{
			// 레이턴시 고려하여 10초 여유 더준다.
			DateTime mailTimeFrom = ServerClock.Time - (TimeSpan.FromDays(MiscCDB.Instance.MailExpirationDays) + TimeSpan.FromSeconds(10));


			if (msg.IsGlobalMail)
			{
				PlayerGlobalMailStatus gmailStatus = JsonConvert.DeserializeObject<PlayerGlobalMailStatus>(Player.GMailStatusJ);
				if (gmailStatus.IDs == null)
					gmailStatus.IDs = new int[0];

				var gmails = Singleton<Schedulers.GlobalMailCacheScheduler>.Instance.GlobalMails;
				var gmail = gmails.Find(g => g.Id == msg.Id);
				if(gmail == null)
				{
					msg.ErrorCode = (int)Protocol.ErrorCode.InvalidId;
					notifier.Response(msg);
					return;
				}
				if (gmail.SendTime < mailTimeFrom)
				{
					msg.ErrorCode = (int)Protocol.ErrorCode.TimeExpired;
					notifier.Response(msg);
					return;
				}
				if(gmail.Id <= gmailStatus.Base || gmailStatus.IDs.Contains(gmail.Id))
				{
					msg.ErrorCode = (int)Protocol.ErrorCode.AlreadyAccepted;
					notifier.Response(msg);
					return;
				}
				Reward reward = new Reward() { Type = gmail.RewardType, Cnt = gmail.RewardCnt };

				gmailStatus.IDs = gmailStatus.IDs.Add(gmail.Id); // 받은 ID 추가.

				OptimizeGlobalMailStatus(gmailStatus); // 축소.
				string newGmailStatusJ = JsonConvert.SerializeObject(gmailStatus);
				// 보상 지급 및 GlobalMailStatus 갱신
				UpdateMoneyQuery moneyQuery = new UpdateMoneyQuery()
				{
					i_PlayerUid = Player.Id,
					i_MoneyDelta = reward.Cnt,
					i_GMailStatusJ = newGmailStatusJ,
					// 연타 시 응답 전 같은 전체메일을 두 번 받지 못하게, DB의 상태가 판단 시점과 같을 때만 갱신(낙관적 잠금)
					i_RequireGMailStatusJ = Player.GMailStatusJ
				};
				moneyQuery.ExecuteAsync(this, () =>
				{
					Player.GMailStatusJ = newGmailStatusJ;
					syncAndResponse(notifier, msg, reward);
				});
					
			}
			else // 개별 메일인 경우
			{
				Reward reward = null;
				Driver.Query query = new Driver.Query();
				query.OverrideExecute = () =>
				{
					// 메일 확인 및 삭제
					ConsumeMailQuery consumeQuery = new ConsumeMailQuery() { i_MailId = msg.Id, i_PlayerId = Player.Id, i_TimeFrom = mailTimeFrom };
					consumeQuery.Execute();

					if (consumeQuery.o_ErrorCode != 0)
					{
						query.SetError((int)consumeQuery.o_ErrorCode);
						return;
					}
					reward = consumeQuery.o_Reward;
					// 보상지급
					UpdateMoneyQuery moneyQuery = new UpdateMoneyQuery() { i_PlayerUid = Player.Id, i_MoneyDelta = reward.Cnt, i_PersonalMailCntDelta=-1 };
					moneyQuery.Execute();
				};
				query.ExecuteAsync(this, () => 
				{
					syncAndResponse(notifier, msg, reward);
				});
			}
		}

		void syncAndResponse(INotifier notifier, ConsumeMail msg, Reward reward)
		{
			if (reward.Cnt > 0)
			{
				Player.Money += reward.Cnt;
				var wealthInfo = new Protocol.Sync.WealthInfo() { WealthStatus = BuildWealthStatus() };
				notifier.Notify(wealthInfo);
			}
			msg.Reward = reward;
			notifier.Response(msg);
		}
	}
}