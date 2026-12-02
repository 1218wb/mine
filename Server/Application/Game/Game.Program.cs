using Engine.Framework;
using System;

namespace Application.Game
{
	public partial class DummyClient : Engine.Network.Rpc.Stub
	{
		public class Layer : Engine.Framework.Layer { }

		public DummyClient() : base(Engine.Framework.Singleton<DummyClient.Layer>.Instance, true)
		{
		}

		protected override void onConnect(bool ret)
		{
			base.onConnect(ret);
			if (ret == false)
				return;
		}

		public void OnMessage(Engine.Framework.INotifier notifier, Protocol.Actions.Encript msg)
		{
			Console.WriteLine($"OnMessage<Encypt>({msg.IV},{msg.Key})");
		}
	}

	class Program
	{
		//static DummyClient dummyClient;
		public static void MyHandler(object sender, UnhandledExceptionEventArgs args)
		{
			Exception e = (Exception)args.ExceptionObject;

			Console.WriteLine(e.ToString());
			Logger.Instance.WriteError($"UnhandleException: {e.Message}");
			Logger.Instance.WriteError($"StackTrace: {e.StackTrace}");
			Logger.Instance.WriteError($"Runtime terminating: {args.IsTerminating}");
		}

		static void Main(string[] args)
		{
			AppDomain currentDomain = AppDomain.CurrentDomain;
			currentDomain.UnhandledException += new UnhandledExceptionEventHandler(MyHandler);

			//Basis.CDB.Api.LoadConfig();
			//Api.LoadConfig();
			//Engine.Framework.Api.Config = Basis.CDB.Config;

			//Basis.Metadata.Api.StartUp();

			Engine.Framework.Api.StartUp(false);
			Basis.CDB.Api.StartUp();
			Protocol.Api.StartUp();
			Engine.Network.Api.Binder = Protocol.Api.Bind;
			Engine.Network.Api.StartUp();
			Engine.Database.Api.StartUp();
			//--Engine.Database.Api.StartUp();
			//--LoadMiscServer.Ins.LoadFromDB();

			Api.StartUp();

			System.Threading.Thread.Sleep(1000);

			//Engine.Framework.Api.StartLayerUpdating();

			Application.Game.Api.StartListeningClients();

			Console.WriteLine("---------------- Game Server StartUp ----------------");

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

			Console.WriteLine("----------------- Game Server CleanUp -----------------");
			RoomServer.Api.CleanUp();
			Api.CleanUp();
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
