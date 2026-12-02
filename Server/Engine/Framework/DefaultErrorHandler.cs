using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace Engine.Framework
{
	public class DefaultErrorHandler : IErrorHandler
	{
		public void OnError(int errorCode, string errorDesc, string stackInfo)
		{
			Console.WriteLine($"Error: [{errorCode}] {errorDesc}");
			Logger.Instance.WriteError($"Error: [{errorCode}] {errorDesc}");
			Logger.Instance.WriteError($"StackTrace: {stackInfo}");
		}
	}
}
