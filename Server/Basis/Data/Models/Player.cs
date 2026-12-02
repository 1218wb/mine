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
	public class Player
	{
		public int Id { get; set; }

		[Index(IsUnique = true)]
		[StringLength(32)]
		[Column(TypeName = "char")]
		public string AccountKey { get; set; }

		[Index]
		[StringLength(32)]
		[Column(TypeName = "char")]
		public string Nickname { get; set; }

		[StringLength(255)]
		public string ProfileJ { get; set; }

		public int Lv { get; set; }
		public int Exp { get; set; }

		public long Money { get; set; }

		public int Ruby { get; set; }

		public DateTime LoginTime { get; set; }

		public int LgTier { get; set; }
		public long LgScore { get; set; }
		public DateTime LgScoreTime { get; set; }

		public int LgTier2 { get; set; }
		public long LgScore2 { get; set; }
		public DateTime LgScoreTime2 { get; set; }
		public long LgReward { get; set; }
		public int LgRank { get; set; }
		public DateTime FreeGiftTime { get; set; }

		public bool IsLgDataResoving { get; set; }

		public string HandCntStatsJ { get; set; }
		public string HandMaxStatsJ { get; set; }

		// Global Mail Status
		public string GMailStatusJ { get; set; }
		public int FriendsNoti { get; set; }
		public int MailNoti { get; set; }

		public int FrGiftsRecv { get; set; }
		public int FrGiftsRecvDay { get; set; }

		public int PurchasingId { get; set; }
	}
}
