using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace Basis.Data.Models
{
	public class WhiteUser
	{
		public int Id { get; set; }

		public string Name { get; set; }
		public string GroupName { get; set; }
		public string DeviceId { get; set; }
		public bool Enabled { get; set; }
	}
}
