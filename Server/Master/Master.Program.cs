using Engine.Framework;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace App.Master
{
	class Program
	{
		public static void MyHandler(object sender, UnhandledExceptionEventArgs args)
		{
			Exception e = (Exception)args.ExceptionObject;

			//Console.WriteLine(e.ToString());
			Logger.Instance.WriteError($"UnhandleException: {e.Message}");
			Logger.Instance.WriteError($"StackTrace: {e.StackTrace}");
			Logger.Instance.WriteError($"Runtime terminating: {args.IsTerminating}");
		}

		static void Main(string[] args)
		{
			AppDomain currentDomain = AppDomain.CurrentDomain;
			currentDomain.UnhandledException += new UnhandledExceptionEventHandler(MyHandler);

			Master.Api.StartUp();
		}
	}
}
