using Application.Game.Entities;
using Application.Game.Queries;
using Basis.CDB;
using Engine.Framework;
using Engine.Framework.Utils;
using League;
using Newtonsoft.Json;
using Protocol;
using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using System.Xml;

namespace Application.Game
{
	public class Api
	{
		//public static Application.Game.Config Config;

		//public static void LoadConfig()
		//{
		//	string configFilePath = AppDomain.CurrentDomain.BaseDirectory + "Config.json";
		//	var json = File.ReadAllText(configFilePath);
		//	Config = JsonConvert.DeserializeObject<Config>(json);
		//}

		public static void StartUp()
		{
			var mySql = Engine.Database.Driver.GetSession("Game") as Engine.Database.Sessions.MySql;
			var command = mySql.CreateCommand();
			command.CommandText = "CREATE TABLE IF NOT EXISTS Devices(Id varchar(255) CHARACTER SET latin1 COLLATE latin1_swedish_ci NOT NULL, AccountKey varchar(255) CHARACTER SET latin1 COLLATE latin1_swedish_ci NOT NULL, PRIMARY KEY(Id));";
			command.CommandText += "CREATE TABLE IF NOT EXISTS HandStats(Id varchar(255) CHARACTER SET latin1 COLLATE latin1_swedish_ci NOT NULL, AccountKey varchar(255) CHARACTER SET latin1 COLLATE latin1_swedish_ci NOT NULL, PRIMARY KEY(Id));";
			command.CommandText += "CREATE TABLE IF NOT EXISTS Snippets(Id INT(11) NOT NULL, description VARCHAR(45) NULL, TimeVal DATETIME NULL, data VARCHAR(255) NULL, PRIMARY KEY(Id)); ";
			command.ExecuteNonQuery();

			/*--
			foreach (var e in Basis.Metadata.QuestBuilder.AllTypes)
			{
				var type = Type.GetType($"Application.Game.Quest.Type_{(int)e}");

				if (type == null)
				{
					Console.WriteLine($"Not found quest handler Type {(int)e}");
				}
				else
				{
					Activator.CreateInstance(type);
				}
			}
			--*/

			Engine.Framework.Api.AddLayer(Singleton<UserLayer>.Instance);

			Engine.Framework.Api.AddLayer(Singleton<Engine.Framework.IAP.PurchaseVerification.Layer>.Instance);
			Engine.Framework.IAP.PurchaseVerification.Instance.Run();

			//--connectToSync();

			//--StartListeningClients();

			/*--
			Singleton<Scheduler.RefreshDailyQuest>.Instance.Day = Basis.Data.Api.Time.Now.Day;
			Singleton<Scheduler.RefreshDailyQuest>.Instance.Run(10000);
			//NOTE : 게임서버별 유저취합은 1분에 한번씩 합니다.
			Singleton<Scheduler.Admin_GameUserCollect>.Instance.Run(60000);
			Logger.Ins.StartUp(Logger.eWriteType.All);

			Scheduler.RememberProtocol worker = new Scheduler.RememberProtocol();

			Console.WriteLine("Prebuilded Quest Count : " + Basis.Metadata.Quest.Init());
			Console.WriteLine("Initialize Quest Count : " + Basis.Metadata.Quest.InitializeQuests.Count);
			--*/

			RoomServer.Api.StartUp();
			
			RoomServer.Api.RoomNotify = RoomCallbacks.OnRoomNotify;
			RoomServer.Api.RoomNotifyAll = RoomCallbacks.OnRoomNotifyAll;
			RoomServer.Api.RoomKickOut = RoomCallbacks.OnRoomKickOut;
			RoomServer.Api.RoomSpendMoney = RoomCallbacks.OnRoomSpendMoney;
			RoomServer.Api.OnRoomLose = RoomCallbacks.OnRoomLose;
			RoomServer.Api.OnRoomWin = RoomCallbacks.OnRoomWin;
			RoomServer.Api.OnRoomRefund = RoomCallbacks.OnRoomRefund;

			League.Api.NotifyPlayersSettlementBeginEnd = LeagueCallbacks.OnNotifyPlayersSettlementBeginEnd;
			League.Api.LeagueCollectPlayers = LeagueCallbacks.OnLeagueCollectPlayers;
			League.Api.SaveLeagueReward = LeagueCallbacks.OnSaveLeagueReward;

			// Snippet들은 최우선으로 얻어져야 한다.
			Singleton<Schedulers.SnippetsScheduler>.Instance.Run(5, true, resultCtx => 
			{
				if(((Schedulers.SnippetsScheduler.ResultContext)resultCtx).Iteration == 0)
				{
					//// 일반 스케쥴러들을 나열한다.

					Singleton<Schedulers.ReservedMailFetchScheduler>.Instance.Run(10, true);

					Singleton<Schedulers.GlobalMailCacheScheduler>.Instance.Run(10, true, resultCtx2 =>
					{
						if (((Schedulers.GlobalMailCacheScheduler.ResultContext)resultCtx2).IsFirst)
						{
							_globalMailsCached = true;
						}
					});

					Singleton<Schedulers.ZombiCheckScheduler>.Instance.Run(Const.RemoteConfig.HeartbitSecs);
					Singleton<Schedulers.CcuInsertScheduler>.Instance.Run(60);
				}
			});
			
		}

		static ushort listen = 5883;

		public static void StartListeningClients()
		{
			

			Engine.Network.Api.Listen(listen, () => {

				var agent = new Application.Game.TcpAgent();
				agent.Accept(listen);

			});
		}

		public static void StopListeningClients()
		{
			Engine.Network.Api.UnListen(listen);
		}

		public static void KickAllUsers()
		{
			lock(UserTask._loginUsers)
			{
				var tcpAgentList = UserTask._loginUsers.Values.ToList();
				foreach (var tcpAgent in tcpAgentList)
				{
					tcpAgent.Disconnect();
				}
			}
		}

		//TODO: RoomServer.API.Serializer 중복
		public class NotiSerializer<T> : Engine.Framework.ISerializer
		{
			public void Serialize(Stream output)
			{
				SerializeProtobufTo(output, Seq, Message);
			}
			static public void SerializeProtobufTo(Stream output, int seq, T msg)
			{
				var proto = msg as Google.Protobuf.IMessage;
				int code = Engine.Framework.Id<T>.Value;
				output.Write(BitConverter.GetBytes(proto.CalculateSize() + sizeof(int) + sizeof(int) + sizeof(int)), 0, 4);
				output.Write(BitConverter.GetBytes(code), 0, 4);
				output.Write(BitConverter.GetBytes(seq), 0, 4);

				using (var co = new Google.Protobuf.CodedOutputStream(output, true))
				{
					proto.WriteTo(co);
				}
			}
			internal int Seq = 0;
			public T Message;
		}

		public static void SendToAllUsers<T>(T msg)
		{
			Api.NotiSerializer<T> serializer = new Api.NotiSerializer<T>();
			serializer.Message = msg;
			//MemoryStream stream = new MemoryStream();
			MemoryStream stream = Engine.Framework.Api.RmsMgr.GetStream();
			serializer.Serialize(stream);

			lock (UserTask._loginUsers)
			{
				var tcpAgentList = UserTask._loginUsers.Values.ToList();
				foreach (var tcpAgent in tcpAgentList)
				{
					tcpAgent.Notify(stream);
				}
			}
		}

		static public void CleanUp()
		{
			Engine.Framework.IAP.PurchaseVerification.Instance.Close();
		}

		static void connectToSync()
		{
		//	XmlReaderSettings readerSettings = new XmlReaderSettings();
		//	readerSettings.IgnoreComments = true;

		//	try
		//	{
		//		using (XmlReader reader = XmlReader.Create("./Config.xml", readerSettings))
		//		{
		//			XmlDocument doc = new XmlDocument();
		//			doc.Load(reader);
		//			var root = doc["root"];

		//			Nation = root.Attributes["Nation"].Value.ToInt32();
		//			var LagType = root.Attributes["LagType"].Value.ToInt32();
		//			ServerLangType = (LangType)LagType;
		//			Channel = root.Attributes["Channel"].Value.ToInt32();

		//			var login = root["Rpc"]["Stub"]["GameToSynchronize"];

		//			var ip = login.Attributes["Ip"].Value;
		//			var port = login.Attributes["Port"].Value;


		//			Singleton<Rpc.Stub.Synchronize>.Instance.Connect(ip, port.ToUInt16());

		//			//Rpc.
		//			ushort listen = 5883;

		//			try
		//			{
		//				listen = (ushort)root["Listen"].Attributes["Port"].ToInt16();
		//			}
		//			catch
		//			{
		//			}
		//		}
		//	}
		//	catch
		//	{

		//	}
		}

		static bool _globalMailsCached = false;

		public static bool IsReady()
		{
			return _globalMailsCached;
		}

		internal static void ReturnError(INotifier notifier, int code, string desc = null, string stackInfo = null)
		{
			ReturnError(notifier, (Protocol.ErrorCode)code, desc, stackInfo);
		}

		internal static void ReturnError(INotifier notifier, Protocol.ErrorCode code, string desc = null, string stackInfo = null)
		{
			var error = new Protocol.Sync.Error() { ErrorCode = code };
			if (desc != null)
				error.ErrorDesc = desc;
			if (stackInfo != null)
				error.StackInfo = stackInfo;
			notifier.Notify(error);
		}

		internal static ErrorCode ParesDbError(Exception exception)
		{
			if (exception is GameException)
			{
				return (ErrorCode)((exception as GameException).ErrorCode);
			}

			return ErrorCode.Fail;
		}

		public static void ExecuteCmd(string cmdLine)
		{
			Application.Game.Api.CmdArgs cmdArgs = new Game.Api.CmdArgs(cmdLine);
			try
			{
				cmdArgs.OnCommand("win money", (args) =>
				{
					UserTask ut = UserTask.FindUserTaskByNickname(args[0]);
					if (ut != null)
					{
						var ctx = new RoomServer.RoomResultSaveContext() {  PlayerUid = ut.Player.Id, WinChips = long.Parse(args[1])};
						RoomCallbacks.OnRoomWin(ctx);
					}
						
				});

				cmdArgs.OnCommand("settle", (args) =>
				{
					LeagueRequest req = new LeagueRequest();
					req.Send(() => {
						League.Entities.LeagueContainer.Instance.StartSettlement(League.Api.GetLeagueDayNo());
					});
				});

				cmdArgs.OnCommand("exception", (args) =>
				{
						throw new Exception("test");
				});
				cmdArgs.OnCommand("player count", (args) =>
				{
					int count = 0;
					lock(UserTask._loginUsers)
					{
						count = UserTask._loginUsers.Count;
					}
					Console.WriteLine(count.ToString());
				});
				cmdArgs.OnCommand("player list", (args) =>
				{
					int count = 0;
					lock (UserTask._loginUsers)
					{
						foreach (var val in UserTask._loginUsers.Values)
						{
							Console.WriteLine(val._userTask == null ? null : val._userTask.Player.Nickname);
							if (count++ == 10)
								break;
						}
					}
					
				});

				cmdArgs.OnCommand("reload cdb", (args) =>
				{
					Singleton<UserLayer>.Instance.RefreshCDBs();
				});

				cmdArgs.OnCommand("create database", (args) =>
				{
					createDatabase();
				});

				cmdArgs.OnCommand("iap test", (args) =>
				{
					//GoogleJsonWebToken.RequestVerifyFromGoogleStore("coin_1000", "jjecaeadkmjibdcdebbgnkcp.AO-J1OypHOiIP44PxjII5NWMZqM9zw-MQrkUkFRhYMnAnjUpI46G8qDpYGWRUesXaU-h-RweSgakegZ-qBMTCd_rcJXOK6z1AHuvTYvIO734bmNXqma1ufDDdUT6lmcX8XBNYQc6IkbK");
					//GoogleJsonWebToken.test("coin_1000", "jjecaeadkmjibdcdebbgnkcp.AO-J1OypHOiIP44PxjII5NWMZqM9zw-MQrkUkFRhYMnAnjUpI46G8qDpYGWRUesXaU-h-RweSgakegZ-qBMTCd_rcJXOK6z1AHuvTYvIO734bmNXqma1ufDDdUT6lmcX8XBNYQc6IkbK");
					//GoogleJsonWebToken.test("coin_2000", "-iecbaekohbpgicaldcamjdpl.AO-J1OxKaT1gPiI_FlBlMRdothxvsy4bHDq-6zJH37CGy4fPaHTNrIh3VPpJm_4fKaqZ5cysLa47TlwX3M9lFvyu086sbQMe8BV1CX_35mH4lRVEsCCXX5vGuncN6syuGhpamMcxVI8e");
					
				});
				cmdArgs.OnCommand("benchmark", (args) =>
				{
					int count = 0;
					lock (UserTask._loginUsers)
					{
						count = UserTask._loginUsers.Count;
					}
					Console.WriteLine("PlayerCount: " + count.ToString());
					Console.WriteLine("RMSMgr BlockSize: " + Engine.Framework.Api.RmsMgr.BlockSize + " MaxBufferSize: " + Engine.Framework.Api.RmsMgr.MaximumBufferSize
						+ " LargeBufferMultiple: " + Engine.Framework.Api.RmsMgr.LargeBufferMultiple);
					Console.WriteLine("MaxSendPacketSize: " + Engine.Network.Protocol.Tcp.MaxSendSize);

					Console.WriteLine("MaxPureQuery: " + Engine.Database.Driver.Benchmark_MaxPureQueryTime.ToString("N4"));
					Console.WriteLine("MaxQuery: " + Engine.Database.Driver.Benchmark_MaxQueryTime.ToString("N4"));
					Console.WriteLine("MaxQuery(1m): " + Engine.Database.Driver.Benchmark_MaxQueryTimeOn1Min.ToString("N4"));
					Console.WriteLine("MaxQuery(10m): " + Engine.Database.Driver.Benchmark_MaxQueryTimeOn10Min.ToString("N4"));

					Console.WriteLine("MaxRoomRequestTime: " + UserTask.Benchmark_MaxRoomRequest_Action.ToString("N4"));
					//Console.WriteLine("TaskMsgElapsed: " + UserTask.Benchmark_MaxRoomRequest_Action_MsgElapsed.ToString("N4"));


					Console.WriteLine("RoomRequestTimeS: " + UserTask.Benchmark_MaxRoomRequest_ActionDesc);
					var userLayer = Singleton<UserLayer>.Instance;
					for (int i = 0; i < userLayer.Benchmark_LastStrandRunTimes.Length; i++)
					{
						Console.WriteLine($"  LastStrandRunTimes[{i}],msgCnt[{userLayer.Benchmark_LastStrandMsgCnt[i]}]: " + (DateTime.Now-userLayer.LastStrandRunTimes[i]).TotalSeconds.ToString("N4"));
					}
					Console.WriteLine("RoomExecTime: " + RoomServer.Api.Benchmark_RoomExecuteTime.ToString("N4"));
					Console.WriteLine("RoomRequests: " + RoomServer.RoomLayer.Benchmark_RoomRequestCnt);
					for (int i = 0; i < Engine.Database.Driver.Benchmark_QueryCounts.Length; i++)
					{
						Console.WriteLine($"Driver_QueryCnt[{i}]: " + Engine.Database.Driver.Benchmark_QueryCounts[i]);
						//Console.WriteLine($"Driver_RespoCnt[{i}]: " + Engine.Database.Driver.Benchmark_ResponseCounts[i]);
					}
					foreach (var keyVal in Engine.Database.Driver.Benchmark_QueryTimeDic)
					{
						Console.WriteLine($"QueryTime[{keyVal.Key}]: " + keyVal.Value.ToString("N4"));
					}
					//var layers = Engine.Framework.Api.GetLayers();
					//foreach(var layer in layers)
					//	Console.WriteLine(layer.GetType() + "_UpdateTime: " + layer.Benchmark_LayerUpdateTime.ToString("N4"));
				});

			}
			catch (Exception e)
			{
				Console.WriteLine(e.Message);
			}
		}

		static void createDatabase()
		{

		}

		public class CmdArgs
		{
			string CmdLine;
			public CmdArgs(string cmdLine)
			{ CmdLine = cmdLine;  }
			public bool OnCommand(string keyword, Action<string[]> exec)
			{
				if (CmdLine.StartsWith(keyword) && (CmdLine.Length == keyword.Length || CmdLine[keyword.Length] == ' '))
				{
					string[] args = CmdLine.Substring(keyword.Length).Trim().Split(new char[] { ' ' });
					exec(args);
					return true;
				}
				return false;
			}
		}
		
	}
}
