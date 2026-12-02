using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace League
{
	class Program
	{
		public static void MyHandler(object sender, UnhandledExceptionEventArgs args)
		{
			Exception e = (Exception)args.ExceptionObject;

			Console.WriteLine(e.ToString());
			//Logger.Ins.WriteError($"UnhandleException: {e.Message}");
			//Logger.Ins.WriteError($"Runtime terminating: {args.IsTerminating}");
		}

		static void Main(string[] args)
		{
			AppDomain currentDomain = AppDomain.CurrentDomain;
			currentDomain.UnhandledException += new UnhandledExceptionEventHandler(MyHandler);


		}
	}
}
