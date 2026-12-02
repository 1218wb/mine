using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace Basis.Data.Models
{
	public class VersionDef
	{
		public int Id { get; set; }

		public int ClientVer { get; set; }
		// 1:PlayStore, 2:AppStore
		public int MarketType { get; set; }
		// 마켓 링크
		//public string ClientUrl { get; set; }

		//public string BundleUrl { get; set; }

		public string BundleId { get; set; }

		public string TestBundleId { get; set; }

		public int ServerId { get; set; }

		//public string ServerAddress { get; set; }
	}

	public class ServerDef
	{
		public int Id { get; set; }

		public string Name { get; set; }

		public string Address { get; set; }
	}
}
