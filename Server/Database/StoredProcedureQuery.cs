using Engine.Framework;
using MySql.Data.MySqlClient;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using static Engine.Database.Driver;

namespace Engine.Database
{
	public class StoredProcedureQuery : Engine.Database.Driver.Query
	{
		public override string Host { get { return "Game"; } }
		public virtual string CommandName { get { return "CommandName"; } }

		public StoredProcedureQuery(QueryFlags flags = 0)
			:base(flags)
		{
		}

		public StoredProcedureQuery(string name, QueryFlags flags = 0)
			:base(name, flags)
		{
		}

		protected virtual void SetParameters(MySqlParameterCollection parameters)
		{
		}

		protected virtual void GetOutput(MySqlParameterCollection parameters)
		{
		}

		public override void Execute()
		{
			var session = Engine.Database.Driver.GetSession(Host) as Engine.Database.Sessions.MySql;
			session.Open();
			var command = (session as Engine.Database.Sessions.MySql).CreateCommand(CommandName, System.Data.CommandType.StoredProcedure);

			SetParameters(command.Parameters);

			try
			{
				using (var reader = command.ExecuteReader())
				{
					RecordsAffected = reader.RecordsAffected;
					do
					{
						Engine.Database.Api.ResultSet.Cursor cursor = null;
						if (reader.FieldCount > 0)
						{
							if (ResultSet == null)
							{
								ResultSet = new Engine.Database.Api.ResultSet();
							}
							cursor = ResultSet.AddCursor();
						}
						if (reader.HasRows)
						{
							while (reader.Read())
							{
								var row = cursor.AddRow();
								for (int i = 0; i < reader.FieldCount; ++i)
								{
									row.AddColumn(reader.GetValue(i));
								}
							}
						}
					}
					while (reader.NextResult());
				}
			}
			catch { throw; }
			finally { if (ResultSet == null) { ResultSet = Engine.Framework.Singleton<Engine.Database.Api.ResultSet>.Instance; } }

			GetOutput(command.Parameters);

		}
		public override System.Collections.Generic.IEnumerable<string> GetHost()
		{
			yield return Host;
			yield break;
		}
	}

	public static class MySqlParameterCollectionExtentions
	{
		public static void AddInputValue(this MySqlParameterCollection parameters, string name, object o)
		{
			parameters.AddWithValue(name, o).Direction = System.Data.ParameterDirection.Input;
		}
		public static void AddOutput(this MySqlParameterCollection parameters, string name, MySqlDbType type)
		{
			parameters.Add(name, type).Direction = System.Data.ParameterDirection.Output;
		}
	}
}
