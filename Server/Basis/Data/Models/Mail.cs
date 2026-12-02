using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace Basis.Data.Models
{
	public class Mail
	{
		public int Id { get; set; }

		public DateTime SendTime { get; set; }

		public int State { get; set; }

		public int Sender { get; set; }

		public int Recipient { get; set; }

		public string Msg { get; set; }

		public int RewardType { get; set; }

		public long RewardCnt { get; set; }

	}

	public class MailWithLocalTexts : Mail
	{
		public string Msg_EN { get; set; }
		public string Msg_KO { get; set; }
		public string Msg_AR { get; set; }
	}

}
