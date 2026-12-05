using Engine.Framework;
using Engine.Framework.Utils;
using System;
using System.Diagnostics;
using System.IO;
using System.Threading;

namespace Application.StandAlone
{
	class Program
	{
		//static DummyClient dummyClient;
		public static void MyHandler(object sender, UnhandledExceptionEventArgs args)
		{
			Exception e = (Exception)args.ExceptionObject;

			//Console.WriteLine(e.ToString());
			Logger.Instance.WriteError($"UnhandleException: {e.Message}");
			Logger.Instance.WriteError($"StackTrace: {e.StackTrace}");
			Logger.Instance.WriteError($"Runtime terminating: {args.IsTerminating}");
		}

		static string recentCmdSaveFile = ".RecentCmd.txt";

		static void Main(string[] args)
		{
			AppDomain currentDomain = AppDomain.CurrentDomain;
			currentDomain.UnhandledException += new UnhandledExceptionEventHandler(MyHandler);

#if DEBUG
			//Engine.Framework.Api.ForceUseOneCPU();
#endif
			
			//string encrypted = Engine.Framework.Api.DesEncrypt("?", "!tora33$");

			string dir = Directory.GetCurrentDirectory();
			//Game.Api.LoadConfig();
			//Engine.Framework.Api.Config = Application.Game.Api.Config;
			//Basis.Metadata.Api.StartUp();
			int rmsBlockSize = 1024 * 4;
			int rmsLargeBufferSize = rmsBlockSize * 10;
			int maxBufferSize = rmsLargeBufferSize * 10;
			Engine.Framework.Api.SetRmsMgrParams(rmsBlockSize, rmsLargeBufferSize, maxBufferSize);
			Engine.Framework.Api.StartUp(false);
			Basis.CDB.Api.StartUp();
			Protocol.Api.StartUp();
			Engine.Network.Api.Binder = Protocol.Api.Bind;
			Engine.Network.Api.StartUp();
			Engine.Database.Api.StartUp();
			//--Engine.Database.Api.StartUp();
			//--LoadMiscServer.Ins.LoadFromDB();
			
			Application.Game.Api.StartUp();

			League.Api.StartUp();

			System.Threading.Thread.Sleep(1000);

			while (!League.Api.IsReady() || !Game.Api.IsReady())
				System.Threading.Thread.Sleep(100);

			Application.Game.Api.StartListeningClients();

			//Engine.Framework.Api.StartLayerUpdating();

			Console.WriteLine("---------------- Game Server StartUp ----------------");

			//dummyClient = new DummyClient();
			//Engine.Framework.Api.Add(Engine.Framework.Api.Singleton<DummyClient.Layer>.Instance);

			//dummyClient.Connect("127.0.0.1", 5883);

			bool exit = false;


			while (exit == false)
			{
				Console.Write("> ");
				var input = Console.ReadLine();
				// 콘솔 입력이 없는 환경(백그라운드 실행, 서비스 등)에서는 ReadLine이 null을 반환한다. 서버는 계속 실행한다.
				if (input == null)
				{
					System.Threading.Thread.Sleep(1000);
					continue;
				}
				var cmdLine = input.Trim();
				if (string.IsNullOrEmpty(cmdLine))
					continue;

				if (cmdLine == "!!")
				{
					string recentCmd = File.Exists(recentCmdSaveFile) ? File.ReadAllText(recentCmdSaveFile) : string.Empty;
					if (recentCmd == string.Empty)
						continue;
					Console.WriteLine("> " + recentCmd);
					cmdLine = recentCmd;
				}
				else
				{
					File.WriteAllText(recentCmdSaveFile, cmdLine);
				}


				switch (cmdLine)
				{
					case "exit":
						exit = true;
						break;
					case "!!":

					default:
						Game.Api.ExecuteCmd(cmdLine);
						break;
				}
				System.Threading.Thread.Sleep(100);
			}

			Console.WriteLine("----------------- Game Server Exiting ... -----------------");
			Application.Game.Api.StopListeningClients();
			Application.Game.Api.KickAllUsers();
			League.Api.CleanUp();
			RoomServer.Api.CleanUp();
			Application.Game.Api.CleanUp();
			Engine.Database.Api.CleanUp();
			Engine.Network.Api.CleanUp();
			Engine.Framework.Api.CleanUp();

			//Protocol.Messages.Person person = new Protocol.Messages.Person();
			//person.Id = 123;

			//var stream = new MemoryStream();
			//person.WriteTo(stream);
			//stream.Position = 0;
			//Protocol.Messages.Person person2 = CSharp.Api.Deserialize(100, stream) as Protocol.Messages.Person;
			//Console.WriteLine($"Person2.id: {person2.Id}");
			//Console.ReadKey();

		}
		
		
	}
}
