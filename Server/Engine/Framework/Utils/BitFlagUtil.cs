using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace Engine.Framework.Utils
{
	public static class BitFlagUtil
	{
		public static bool HasFlag(this int flags, Enum flag)
		{
			return (((uint)flags) & Convert.ToUInt32(flag)) != 0;
		}
	}
}
