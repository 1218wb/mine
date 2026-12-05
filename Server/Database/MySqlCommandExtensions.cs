using MySql.Data.MySqlClient;
using System;

namespace Engine.Database
{
	/// <summary>
	/// MySqlCommand 파라미터 바인딩 보조.
	/// 세션의 MySqlCommand는 스레드별로 재사용되므로, 같은 command에 SQL을 다시 지정할 때는
	/// 반드시 SetSql로 이전 파라미터를 비운 뒤 AddParam/AddStr로 값을 바인딩한다.
	/// 외부 입력(닉네임, 디바이스ID, 영수증, 상품ID 등)을 SQL 문자열에 직접 넣지 않는다.
	/// </summary>
	public static class MySqlCommandExtensions
	{
		public static MySqlCommand SetSql(this MySqlCommand command, string sql)
		{
			command.CommandText = sql;
			command.Parameters.Clear();
			return command;
		}

		public static MySqlCommand AddParam(this MySqlCommand command, string name, object value)
		{
			command.Parameters.AddWithValue(name, value ?? DBNull.Value);
			return command;
		}

		/// <summary>
		/// 문자열 파라미터. 기존 문자열 보간 SQL에서 null이 ''로 들어가던 동작을 유지하기 위해 null은 빈 문자열로 바꾼다.
		/// </summary>
		public static MySqlCommand AddStr(this MySqlCommand command, string name, string value)
		{
			command.Parameters.AddWithValue(name, value ?? string.Empty);
			return command;
		}
	}
}
