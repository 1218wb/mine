using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace Game.Util
{
	public static class PlayerUtil
	{
		static readonly char[] codeKeys = { '2', '3', '4', '6', '7', '9', 'A', 'C', 'D', 'E', 'F', 'G', 'H', 'J', 'K', 'L', 'M', 'N', 'P', 'Q', 'R', 'T', 'U', 'V', 'W', 'X', 'Y', 'Z' };
		//static readonly char[] codeKeys = { '0', '1', '2', '3', '4', '5', '6', '7', '8', '9', 'a', 'b', 'c', 'd', 'e', 'f' };

		public static string IdToCode(int id)
		{
			int BASE = codeKeys.Length;
			List<char> result = new List<char>(10);
			do
			{
				int mod = id % BASE;
				id = id / BASE;
				result.Insert(0, codeKeys[mod]);
			}
			while (id != 0);

			return new string(result.ToArray());
		}

		public static int CodeToId(string code)
		{
			if (string.IsNullOrEmpty(code))
				return -1;
			int id = 0;
			for (int i = code.Length - 1, BASE = 1;
				i >= 0;
				--i, BASE *= codeKeys.Length)
			{
				int idx = Array.IndexOf(codeKeys, code[i]);
				if (id == -1)
					return -1;
				id += idx * BASE;
			}
			return id;
		}
	}
}
