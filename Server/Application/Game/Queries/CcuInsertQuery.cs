using Basis.Data.Models;
using Engine.Framework;
using MySql.Data.MySqlClient;
using System;
using System.Collections.Generic;
using System.Data;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace Application.Game.Queries
{
	/// <summary>
	/// 동접 테이블에 현재 유저수 등록
	/// </summary>
	public class CcuInsertQuery : Engine.Database.StoredProcedureQuery
	{
		public CcuInsertQuery()
			:base(Engine.Database.Driver.QueryFlags.NoTransaction)
		{
		}

		public override string CommandName { get { return "CcuInsert"; } }

		protected override void SetParameters(MySqlParameterCollection parameters)
		{
			parameters.AddWithValue("i_Id", i_Id);
			parameters.AddWithValue("i_MinuteIdx", i_MinuteIdx);
			parameters.AddWithValue("i_UserCnt", i_UserCnt);
		}

		public int i_Id;
		public int i_MinuteIdx;
		public int i_UserCnt;
	}
}
