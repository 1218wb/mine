using System;
using System.Collections.Generic;
using System.Collections.Concurrent;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using System.IO;
using System.Threading;

namespace Engine.Framework
{

		public interface ILogger
		{
			void WriteInfo(string msg);
			void WriteError(string errorMsg);
			void WriteError(string errorObject, string errorAction, string errorMsg);
			void WriteWarning(string errorObject, string errorAction, string errorMsg);
		}

		internal class Param
		{
			internal enum eLogType { Info, Warning, Error, SimpleError };

			internal eLogType Ltype { get; set; }  // Type of log
			internal string Msg { get; set; }     // Message
			internal string Action { get; set; }  // Action when error or warning occurs (optional)
			internal string Obj { get; set; }     // Object that was processed whend error or warning occurs (optional)

			internal Param()
			{
				Ltype = eLogType.Info;
				Msg = "";
			}
			internal Param(eLogType logType, string logMsg)
			{
				Ltype = logType;
				Msg = logMsg;
			}
			internal Param(eLogType logType, string logMsg, string logAction, string logObj)
			{
				Ltype = logType;
				Msg = logMsg;
				Action = logAction;
				Obj = logObj;
			}
		}

	public class Logger : ILogger
	{
		public enum eWriteType { None, Console, File, All };
		public eWriteType CurWritetype { get; set; }

		static Logger _instance = null;
		BlockingCollection<Param> bc = new BlockingCollection<Param>();

		public static Logger Instance
		{
			get
			{
				if (_instance == null)
					_instance = new Logger();

				return _instance;
			}
		}

		//  create the thread that wait for work on .GetConsumingEnumerable()
		public void StartUp(eWriteType writeLogType)
		{
			if (writeLogType == eWriteType.None)
				return;

			CreateDirectory();

			System.Threading.Tasks.Task.Factory.StartNew(() =>
			{
				foreach (Param p in bc.GetConsumingEnumerable())
				{

					switch (p.Ltype)
					{
						case Param.eLogType.Info:
							if (writeLogType == eWriteType.Console || writeLogType == eWriteType.All)
								Console.WriteLine(String.Format("[{0}] Info: {1}", ServerClock.Time.ToString("HH:mm:ss"), p.Msg));

							if (writeLogType == eWriteType.File || writeLogType == eWriteType.All)
								WriteFile(String.Format("[{0}] Info: {1}", ServerClock.Time.ToString("HH:mm:ss"), p.Msg));
							break;

						case Param.eLogType.Warning:
							if (writeLogType == eWriteType.Console || writeLogType == eWriteType.All)
								Console.WriteLine(String.Format("[{0}] Warning: {1}", ServerClock.Time.ToString("HH:mm:ss"), p.Msg));

							if (writeLogType == eWriteType.File || writeLogType == eWriteType.All)
								WriteFile(String.Format("[{0}] Warning: {1}", ServerClock.Time.ToString("HH:mm:ss"), p.Msg));
							break;

						case Param.eLogType.Error:
							if (writeLogType == eWriteType.Console || writeLogType == eWriteType.All)
								Console.WriteLine(String.Format("[{0}] Error: {1}", ServerClock.Time.ToString("HH:mm:ss"), p.Msg));

							if (writeLogType == eWriteType.File || writeLogType == eWriteType.All)
								WriteFile(String.Format("[{0}] Error: {1}", ServerClock.Time.ToString("HH:mm:ss"), p.Msg));
							break;

						default:
							Console.WriteLine(p.Msg);
							break;
					}
				}
			});

		}


		public Logger()
		{

		}


		public void CreateDirectory()
		{
			DirectoryInfo dirInfo = new DirectoryInfo(Path.Combine(Directory.GetCurrentDirectory(), "..\\Log"));
			if (!dirInfo.Exists)
			{
				dirInfo.Create();
			}
		}

		public void WriteFile(string msg)
		{
			try
			{
				var logPath = Path.Combine(Directory.GetCurrentDirectory(), "..\\Log", ServerClock.Time.ToString("yyMMdd") + ".log");
				if (!File.Exists(logPath))
				{
					var fStream = File.Create(logPath);
					using (var stream = new StreamWriter(fStream))
					{
						stream.WriteLine(msg);
					}
				}

				else
				{
					var fStream = File.Open(logPath, FileMode.Append);
					using (var stream = new StreamWriter(fStream))
					{
						stream.WriteLine(msg);
					}
				}
			}
			catch (Exception ex)
			{
				Console.WriteLine(ex);
			}
		}



		~Logger()
		{
			// Free the writing thread
			bc.CompleteAdding();
		}

		// Just call this method to log something (it will return quickly because it just queue the work with bc.Add(p))
		public void WriteInfo(string msg)
		{
			Param p = new Param(Param.eLogType.Info, msg);
			bc.Add(p);
		}

		public void WriteError(string errorMsg)
		{
			Param p = new Param(Param.eLogType.Error, errorMsg);
			bc.Add(p);
		}

		public void WriteError(string errorObject, string errorAction, string errorMsg)
		{
			Param p = new Param(Param.eLogType.Error, errorMsg, errorAction, errorObject);
			bc.Add(p);
		}

		public void WriteWarning(string errorObject, string errorAction, string errorMsg)
		{
			Param p = new Param(Param.eLogType.Warning, errorMsg, errorAction, errorObject);
			bc.Add(p);
		}

	}


}
