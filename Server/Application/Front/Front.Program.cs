using Engine.Framework;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace Application.Front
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

			Engine.Framework.Api.StartUp(false);
			Protocol.Api.StartUp();
			Engine.Network.Api.Binder = Protocol.Api.Bind;
			Engine.Network.Api.StartUp();
			Engine.Database.Api.StartUp();
			Api.StartUp();

			while(!Api.IsReady())
				System.Threading.Thread.Sleep(500);

			Application.Front.Api.StartListeningClients();

			Console.WriteLine("---------------- Front Server StartUp ----------------");

			//dummyClient = new DummyClient();
			//Engine.Framework.Api.Add(Engine.Framework.Api.Singleton<DummyClient.Layer>.Instance);

			//dummyClient.Connect("127.0.0.1", 5883);

			bool exit = false;
			while (exit == false)
			{
				var cmd = Console.ReadLine();
				if (string.IsNullOrEmpty(cmd))
				{

				}
				else
				{
					cmd = cmd.ToLower();
					switch (cmd)
					{
						case "exit":
							exit = true;
							break;
					}
				}



				System.Threading.Thread.Sleep(1000);
			}

			Console.WriteLine("----------------- Front Server CleanUp -----------------");
			//RoomServer.Api.CleanUp();
			Api.CleanUp();
			Engine.Database.Api.CleanUp();
			Engine.Network.Api.CleanUp();
			Engine.Framework.Api.CleanUp();

		}
	}
}
