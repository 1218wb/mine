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
	public delegate void Callback();
	/// <summary>
	/// 
	/// </summary>
	/// <param name="errorCode"></param>
	/// <param name="errorDesc"></param>
	public delegate void ErrorCallback(int errorCode, string errorDesc);
}
