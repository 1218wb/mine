using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using System.IO;
using MySql.Data;
using MySql.Data.MySqlClient;
using System.Threading;
using System.Data;
using System.Collections;
using Engine.Framework;

namespace Engine.Database.Sessions
{
	public sealed class MySql : Driver.ISession
	{
		//  public class Session : Driver.Session {
		public string Name { get; set; }
		public string Id { get; set; }
		public string Pw { get; set; }
		public string Ip { get; set; }
		public string Port { get; set; }
		public string Db { get; set; }
		public ThreadLocal<MySqlConnection> Connection = new ThreadLocal<MySqlConnection>();
		public ThreadLocal<MySqlTransaction> Transaction = new ThreadLocal<MySqlTransaction>();
		public ThreadLocal<MySqlCommand> Command = new ThreadLocal<MySqlCommand>();
		private string connectionStringValue;

		public MySqlCommand CreateCommand(string text, CommandType type)
		{
			if (Connection.Value == null)
			{
				Open();
			}

			if (Command.Value == null)
			{
				Command.Value = Connection.Value.CreateCommand();
				Command.Value.Transaction = Transaction.Value;
			}

			Command.Value.CommandText = text;
			Command.Value.CommandType = type;
			Command.Value.Parameters.Clear();

			return Command.Value;
		}

		public MySqlCommand CreateCommand()
		{
			if (Connection.Value == null)
			{
				Open();
			}
			if (Command.Value == null)
			{
				Command.Value = Connection.Value.CreateCommand();
				Command.Value.Transaction = Transaction.Value;
			}

			Command.Value.CommandType = CommandType.Text;
			Command.Value.CommandText = "";
			Command.Value.Parameters.Clear();

			return Command.Value;
		}

		public void BeginTransaction()
		{
			if (Transaction.Value == null)
			{
				Transaction.Value = Connection.Value.BeginTransaction();

			}

			if (Command.Value != null)
			{
				Command.Value.Transaction = Transaction.Value;
			}
		}

		public void Commit()
		{
			Transaction.Value?.Commit();
			Transaction.Value = null;
		}

		public void Rollback()
		{
			Transaction.Value?.Rollback();
			Transaction.Value = null;
		}

		public void Initialize()
		{
			MySqlConnectionStringBuilder connectionString = new MySqlConnectionStringBuilder();

			connectionString.UserID = Id;
			connectionString.Password = Pw;
			connectionString.Server = Ip;
			connectionString.Port = Convert.ToUInt32(Port);
			connectionString.Database = Db;
			connectionString.Pooling = true;
			connectionString.AllowZeroDateTime = true;
			// MySQL 8.x는 "utf8"을 utf8mb3로 보고하는데 MySql.Data 8.0.17이 이를 지원하지 않는다. 테이블도 utf8mb4이므로 맞춘다.
			connectionString.CharacterSet = "utf8mb4";
			connectionString.CheckParameters = false;
			connectionString.UseCompression = false;
			connectionString.ConnectionTimeout = 5;
			connectionString.MinimumPoolSize = (uint)Engine.Framework.Api.ThreadCount;
			connectionString.MaximumPoolSize = (uint)(Engine.Framework.Api.ThreadCount * Database.Driver.SessionCount * 2 + 1);
			connectionString.AllowPublicKeyRetrieval = true;
			//#if Review
			connectionString.SslMode = MySqlSslMode.Required;
			//#endif
			connectionStringValue = connectionString.GetConnectionString(true);
		}

		public void Open()
		{
			if (Connection.Value == null)
			{
				Connection.Value = new MySqlConnection(connectionStringValue);
				Connection.Value.Open();
				//Logger.Instance.WriteInfo("MySqlConnection Opened.");
			}

		}

		public void Dispose()
		{

			Command.Value?.Dispose();
			Command.Value = null;

			Transaction.Value?.Dispose();
			Transaction.Value = null;

			//Connection.Value?.Dispose();
			if (Connection.Value != null)
			{
				//Connection.Value.Close();
				Connection.Value.Dispose();
				//Logger.Instance.WriteInfo("MySqlConnection Closed.");
			}
			Connection.Value = null;


		}

		public void Close()
		{
			try
			{

				Rollback();
				Connection.Value?.Close();
			}
			catch (Exception ex)
			{
				Console.WriteLine("Driver Level Rollback Exception " + ex);
			}

		}

		public void CopyFrom(Driver.ISession value)
		{

			var rhs = value as MySql;
			if (rhs == null) { return; }

			Name = rhs.Name;
			Id = rhs.Id;
			Pw = rhs.Pw;
			Ip = rhs.Ip;
			Port = rhs.Port;
			Db = rhs.Db;

		}

	}
}
