using Newtonsoft.Json;
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace Basis.CDB
{
    public class Api
    {
		//public static Config Config;

		//public static void LoadConfig()
		//{
		//	string configFilePath = AppDomain.CurrentDomain.BaseDirectory + "Config.json";
		//	var json = File.ReadAllText(configFilePath);
		//	Config = JsonConvert.DeserializeObject<Config>(json);
		//}

		public static void StartUp()
		{
			ReloadAll();
		}

		public static void ReloadAll()
		{
			MiscCDB.Reload();
			LevelCDB.Reload();
			LeagueCDB.Reload();
			StageCDB.Reload();
			ShopCDB.Reload();
		}
    }
}
