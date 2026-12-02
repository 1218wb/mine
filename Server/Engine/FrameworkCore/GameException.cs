using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace Engine.Framework
{
	/// <summary>
	/// 
	/// </summary>
	public class GameException : Exception
	{
		/// <summary>
		/// 
		/// </summary>
		public GameException(int code) { ErrorCode = code; }

		/// <summary>
		/// 
		/// </summary>
		public GameException(int code, string message) : base(message) { ErrorCode = code; }

		/// <summary>
		/// 
		/// </summary>
		public int ErrorCode { get; private set; }
	};
}
