namespace Basis.Data.Migrations
{
	using MySql.Data.EntityFramework;
	using System;
	using System.Data.Entity;
	using System.Data.Entity.Migrations;
	using System.Data.Entity.Migrations.Model;
	using System.Data.Entity.Migrations.Sql;
	using System.Linq;

	internal sealed class Configuration : DbMigrationsConfiguration<Basis.Data.DbContexts.PlayerContext>
	{
		public Configuration()
		{
			AutomaticMigrationsEnabled = true;
			SetSqlGenerator("MySql.Data.MySqlClient", new myMigrationSQLGenerator());
		}

		protected override void Seed(Basis.Data.DbContexts.PlayerContext context)
		{
			//  This method will be called after migrating to the latest version.

			//  You can use the DbSet<T>.AddOrUpdate() helper extension method 
			//  to avoid creating duplicate seed data.
		}
	}



	public class myMigrationSQLGenerator : MySqlMigrationSqlGenerator
	{
		private string TrimSchemaPrefix(string table)
		{
			if (table.StartsWith("dbo."))
				return table.Replace("dbo.", "");
			return table;
		}

		protected override MigrationStatement Generate(CreateIndexOperation op)
		{
			var u = new MigrationStatement();
			string unique = (op.IsUnique ? "UNIQUE" : ""), columns = "";
			foreach (var col in op.Columns)
			{
				columns += ($"`{col}` DESC{(op.Columns.IndexOf(col) < op.Columns.Count - 1 ? ", " : "")}");
			}
			u.Sql = $"CREATE {unique} INDEX `{op.Name}` ON `{TrimSchemaPrefix(op.Table)}` ({columns}) USING BTREE";
			return u;
		}
	}

}
