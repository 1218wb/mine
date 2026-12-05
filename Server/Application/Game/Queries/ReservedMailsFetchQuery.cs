namespace Application.Game.Queries
{
	using Basis.Data.Models;
	using Engine.Database;
	using Engine.Framework.Utils;
	using System;

	public class ReservedMailsFetchQuery : Engine.Database.Driver.Query
	{
		public ReservedMailsFetchQuery() : base(Engine.Database.Driver.QueryFlags.NoTransaction)
		{

		}

		public Mail i_ReservedMail;

		public override void Execute()
		{

			var mySql = Engine.Database.Driver.GetSession("Game") as Engine.Database.Sessions.MySql;
			var command = mySql.CreateCommand();

			// 이 영역만 Transaction을 건다.
			try
			{
				mySql.BeginTransaction();

				command.CommandText = $@"UPDATE ReservedMails SET state = 2  WHERE id = {i_ReservedMail.Id} AND state=1";
				int ret = command.ExecuteNonQuery();
				if (ret == 0)
				{
					SetError((int)Protocol.ErrorCode.DbQueryFail, command.CommandText);
					return;
				}

				var src = i_ReservedMail;

				// 전체 메일인가 특정 대상인가
				string targetTable = (src.Recipient == 0) ? "GlobalMails" : "Mails";

				command.SetSql($@"INSERT INTO {targetTable} (SendTime, State, Sender, Recipient, Msg, RewardType, RewardCnt) VALUES (@sendTime, 0, {src.Sender}, {src.Recipient}, @msg, {src.RewardType}, {src.RewardCnt})")
					.AddStr("@sendTime", src.SendTime.ToSqlString())
					.AddStr("@msg", src.Msg);
				ret = command.ExecuteNonQuery();
				if (ret == 0)
				{
					SetError((int)Protocol.ErrorCode.DbQueryFail, command.CommandText);
					return;
				}

				mySql.Commit();
			}
			catch(Exception e)
			{
				mySql.Rollback();
				SetException(e);
				return;
			}
			
			// 대상의 메일 노티 증가 (트랜젝션 없이 실행)
			if(i_ReservedMail.Recipient != 0)
			{
				command.CommandText = $"UPDATE players SET MailNoti=MailNoti+1 WHERE id={i_ReservedMail.Recipient}";
				command.ExecuteNonQuery();
			}
		}
	}
}
