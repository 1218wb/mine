using Engine.Database;
using MySql.Data.MySqlClient;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace Application.Game.Queries
{
	//public class CreateAccount : StoredProcedureQuery
	//{
	//	public string i_loginId;
	//	public string i_nickName;
	//	public decimal i_chip;
	//	public int i_ruby;

	//	public int o_id;

	//	public override string CommandName { get { return "CreateAccount"; } }

	//	protected override void SetParameters(MySqlParameterCollection parameters)
	//	{
	//		parameters.AddInputValue("i_loginId", i_loginId);
	//		parameters.AddInputValue("i_nickName", i_nickName);
	//		parameters.AddInputValue("i_money", i_chip);
	//		parameters.AddInputValue("i_ruby", i_ruby);
	//		parameters.AddOutput("o_id", MySqlDbType.Int32);
	//	}

	//	protected override void GetOutput(MySqlParameterCollection parameters)
	//	{
	//		o_id = (int)parameters["o_id"].Value;
	//	}
	//}
}
