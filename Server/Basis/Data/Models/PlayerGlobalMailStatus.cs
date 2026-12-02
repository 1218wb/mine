using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace Basis.Data.Models
{
	public class PlayerGlobalMailStatus
	{
		// Base값 이하의 ID들은 모두 수령한 것.
		public int Base;

		// 수령한 메일ID목록.
		public int[] IDs;
	}
}
