using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using MySql.Data.EntityFramework;

namespace Basis.Data.Models
{
	public enum PurchaseState
	{
		None = 0,
		Begin = 1,
		HasReceipt = 2,
		RewardsCompleted = 3,
		Cancelled = 4,
	}

	public class Purchase
	{
		public int Id { get; set; }

		public int PlayerId { get; set; }

		public int SheetId { get; set; }

		public string ProductId { get; set; }

		public int State { get; set; } // enum PurchaseState

		public string Receipt { get; set; }
	}
}
