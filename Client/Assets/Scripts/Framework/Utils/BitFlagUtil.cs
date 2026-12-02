using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace Framework.Utils
{
	public static class BitFlagUtil
	{
		public static bool HasFlag(this int flags, Enum flag)
		{
			return (((uint)flags) & Convert.ToUInt32(flag)) != 0;
		}
		//public static void ToggleFlag(this ref int flags, Enum flag)
		//{
		//	flags = (int)(((uint)flags) ^ Convert.ToUInt32(flag));
		//}
		public static int ToggleFlag(this int flags, Enum flag)
		{
			return (int)(((uint)flags) ^ Convert.ToUInt32(flag));
		}
	}
}
