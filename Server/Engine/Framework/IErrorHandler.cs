using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace Engine.Framework
{
	public interface IErrorHandler
	{
		void OnError(int errorCode, string errorDesc, string stackInfo);
	}
}
