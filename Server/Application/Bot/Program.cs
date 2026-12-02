namespace Bot
{
	using Engine.Framework;
	using Newtonsoft.Json;
	using System;
	using System.Collections.Generic;
	using System.IO;
	using System.Linq;
	using System.Threading.Tasks;
	using System.Windows.Forms;

	public enum ScenarioState
	{
		None,
		Running,
		Stopping,
		Error,
	}

	public static class Program
	{
		
		/// <summary>
		/// 해당 응용 프로그램의 주 진입점입니다.
		/// </summary>
		[STAThread]
		static void Main()
		{
			LoadConfig();
			//SaveConfig();

			Engine.Framework.Api.AddLayer(Singleton<BotClientTask.Layer>.Instance);

			Engine.Framework.Api.StartUp();
			Protocol.Api.StartUp();
			Engine.Network.Api.Binder = Protocol.Api.Bind;
			Engine.Network.Api.StartUp();

			Application.EnableVisualStyles();
			Application.SetCompatibleTextRenderingDefault(false);
			Application.Run(new MainForm());
		}

		static public Config Config { get; set; } = new Config();
		static public Random Random { get; set; } = new Random();
		
		static public ScenarioState State { get; set; }
		static string configFilePath = AppDomain.CurrentDomain.BaseDirectory + "BotConfig.json";

		static void LoadConfig()
		{
			Config = new Config();

			if (!File.Exists(configFilePath))
			{
				return;
			}
			try
			{
				var json = File.ReadAllText(configFilePath);
				Config = JsonConvert.DeserializeObject<Config>(json);
			}
			catch(Exception e)
			{
				MessageBox.Show("Cannot read 'BotConfig.json'. \r\n" + e.Message);
			}
		}

		static public void SaveConfig()
		{
			try
			{
				string json = JsonConvert.SerializeObject(Config, Formatting.Indented);
				File.WriteAllText(configFilePath, json);
			}
			catch(Exception e)
			{
				MessageBox.Show("Cannot save 'Config.json'. \r\n" + e.Message);
			}
		}

	}
}
