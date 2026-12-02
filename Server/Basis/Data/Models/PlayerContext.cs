using Basis.Data.Models;
using System;
using System.Collections.Generic;
using System.Data.Entity;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace Basis.Data.DbContexts
{

	class PlayerContext : DbContext
	{
		public DbSet<Player> Accounts { get; set; }

		protected override void OnModelCreating(DbModelBuilder modelBuilder)
		{
			modelBuilder.Conventions.Add(new Basis.Data.DecimalPrecisionAttributeConvention());
		}
	}
}
