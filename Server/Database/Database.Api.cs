using Engine.Framework;
using MySql.Data.MySqlClient;
using Newtonsoft.Json.Linq;
using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Security.Cryptography;
using System.Text;
using System.Threading;
using System.Threading.Tasks;
using System.Xml;
using static Engine.Framework.Api;

namespace Engine.Database
{

	static public class Api
	{

		public static ResultSet ToResultSet(this MySqlDataReader reader, bool leaveOpen = false)
		{
			ResultSet resultRet = new ResultSet();
			do
			{
				global::Engine.Database.Api.ResultSet.Cursor cursor = null;
				if (reader.FieldCount > 0)
				{
					cursor = resultRet.AddCursor();
				}
				if (reader.HasRows)
				{
					while (reader.Read())
					{
						var row = cursor.AddRow();
						for (int i = 0; i < reader.FieldCount; ++i)
						{
							row.AddColumn(reader.GetValue(i));
						}
					}
				}
			}
			while (reader.NextResult());

			if (leaveOpen == false)
			{
				reader.Close();
				reader.Dispose();
			}

			return resultRet;

		}

		public static string DesDecrypt(string value, string key)
		{
			//키 유효성 검사
			byte[] btKey = ASCIIEncoding.ASCII.GetBytes(key);

			//키가 8Byte가 아니면 예외발생
			if (btKey.Length != 8)
			{
				throw (new Exception("Invalid key. Key length must be 8 byte."));
			}

			DESCryptoServiceProvider des = new DESCryptoServiceProvider();

			des.Key = btKey;
			des.IV = btKey;

			ICryptoTransform desdecrypt = des.CreateDecryptor();

			byte[] buffer = Convert.FromBase64String(value);
			//using (MemoryStream msDecrypt = new MemoryStream(buffer))
			using (MemoryStream msDecrypt = Engine.Framework.Api.RmsMgr.GetStream("DesDecrypt", buffer, 0, buffer.Length))
			{
				using (CryptoStream csDecrypt = new CryptoStream(msDecrypt, desdecrypt, CryptoStreamMode.Read))
				{
					using (StreamReader srDecrypt = new StreamReader(csDecrypt))
					{
						string plaintext = srDecrypt.ReadToEnd();
						return plaintext;
					}
				}
			}

		}//end of func DesDecrypt

		//public static void StartUp(JObject root)
		//{
		//	Engine.Database.Driver.Instance = new Engine.Database.Driver();
		//	if (root != null)
		//	{
		//		var MySql = root["MySql"];


		//		foreach (JObject element in MySql)
		//		{
		//			var session = new Engine.Database.Sessions.MySql();
		//			session.Ip = (string)element["Ip"];
		//			session.Port = (string)element["Port"];
		//			session.Id = (string)element["Id"];
		//			session.Pw = (string)element["Pw"];
		//			session.Db = (string)element["Db"];
		//			session.Name = (string)element["Name"];

		//			//if (element.Attributes["Cript"] != null)
		//			//{
		//			//	if (Convert.ToBoolean(element.Attributes["Cript"].Value) == true)
		//			//	{
		//			//		session.Id = DesDecrypt(session.Id, "toratora");
		//			//		session.Pw = DesDecrypt(session.Pw, "toratora");
		//			//	}
		//			//}
		//			Console.WriteLine("Add Database Session, " + session.Name + " => " + session.Db);
		//			Engine.Database.Driver.AddSession(session.Name, session);
		//		}

		//	}
		//	/*
		//	if (root["Redis"] != null)
		//	{
		//		var Redis = root["Redis"].ChildNodes;

		//		foreach (XmlNode element in Redis)
		//		{
		//			var driver = new Engine.Database.Sessions.Redis();

		//			driver.SetMaster(element["Master"].Attributes["Ip"].Value, element["Master"].Attributes["Port"].Value);

		//			if (element["Slaves"] != null)
		//			{
		//				foreach (XmlNode s in element["Slaves"].ChildNodes)
		//				{
		//					driver.SetMaster(s.Attributes["Ip"].Value, s.Attributes["Port"].Value);
		//				}
		//			}


		//			driver.Id = element.Attributes["Id"].Value;
		//			driver.Pw = element.Attributes["Pw"].Value;
		//			driver.Db = element.Attributes["Db"].Value;
		//			driver.Name = element.Attributes["Name"].Value;

		//			if (element.Attributes["Cript"] != null)
		//			{
		//				if (Convert.ToBoolean(element.Attributes["Cript"].Value) == true)
		//				{

		//					driver.Id = DesDecrypt(driver.Id, "toratora");
		//					driver.Pw = DesDecrypt(driver.Pw, "toratora");
		//				}
		//			}

		//			Engine.Database.Driver.AddSession(driver.Name, driver);
		//		}
		//	}
		//	*/

		//	Engine.Database.Driver.Instance.Run();

		//	Framework.Api.AddLayer(Singleton<Layer>.Instance);

		//}

		static private bool isOpen = false;
		static public bool IsOpen
		{
			get { return isOpen; }
		}


		internal class Layer : Framework.Layer
		{

		}

		internal class RedisLayer : Framework.Layer
		{

		}

		// 임시 우회: MySQL 8.0.30+는 시스템 문자 집합을 "utf8mb3"로 보고하는데, MySql.Data 8.0.17은 이 이름을 몰라
		// 접속 시 예외가 난다. 드라이버 내부 문자 집합 표에 utf8mb3를 utf8과 같은 항목으로 추가한다.
		// MySql.Data를 8.0.30 이상으로 올리면 이 함수는 지워도 된다 (Google.Protobuf 3.6.1 의존성 정리 필요).
		static void PatchUtf8mb3CharsetMapping()
		{
			var flags = System.Reflection.BindingFlags.Static | System.Reflection.BindingFlags.NonPublic;
			var mapType = typeof(MySqlConnection).Assembly.GetType("MySql.Data.MySqlClient.CharSetMap");
			var mappingField = mapType?.GetField("_mapping", flags);
			if (mappingField == null)
				return;

			System.Runtime.CompilerServices.RuntimeHelpers.RunClassConstructor(mapType.TypeHandle);
			if (mappingField.GetValue(null) == null)
				mapType.GetMethod("InitializeMapping", flags)?.Invoke(null, null);

			var mapping = mappingField.GetValue(null) as IDictionary;
			if (mapping != null && mapping.Contains("utf8") && !mapping.Contains("utf8mb3"))
				mapping["utf8mb3"] = mapping["utf8"];
		}

		static public void StartUp()
		{
			if (IsOpen == true) { return; }
			Console.WriteLine("Engine.Database.Api.StartUp");
			PatchUtf8mb3CharsetMapping();
			Engine.Database.Driver.Instance = new Engine.Database.Driver();

			JObject jsonSettings = Framework.Api.Config;

			try
			{
				//using (XmlReader reader = XmlReader.Create("./Config.xml", readerSettings))
				{
					//XmlDocument doc = new XmlDocument();
					//doc.Load(reader);
					//var root = doc["root"];
					if (jsonSettings != null)
					{
						JToken MySql = jsonSettings["MySql"];


						foreach (JToken element in MySql)
						{
							var session = new Engine.Database.Sessions.MySql();
							session.Ip = (string)element["Ip"];
							session.Port = (string)element["Port"];
							session.Id = (string)element["Id"];
							session.Pw = (string)element["Pw"];
							session.Db = (string)element["Db"];
							session.Name = (string)element["Name"];
							if (element["Crypt"] != null && (bool)element["Crypt"] == true)
							{
								session.Id = DesDecrypt(session.Id, "!tora33$");
								session.Pw = DesDecrypt(session.Pw, "!tora33$");
							}
							//if (element.Attributes["Cript"] != null)
							//{
							//	if (Convert.ToBoolean(element.Attributes["Cript"].Value) == true)
							//	{
							//		session.Id = DesDecrypt(session.Id, "toratora");
							//		session.Pw = DesDecrypt(session.Pw, "toratora");
							//	}
							//}
								Console.WriteLine("Add Database Session, " + session.Name + " => " + session.Db);
							Engine.Database.Driver.AddSession(session.Name, session);
						}

					}

					/*if (root["Redis"] != null)
					{
						var Redis = root["Redis"].ChildNodes;

						foreach (XmlNode element in Redis)
						{
							var driver = new Engine.Database.Sessions.Redis();

							driver.SetMaster(element["Master"].Attributes["Ip"].Value, element["Master"].Attributes["Port"].Value);

							if (element["Slaves"] != null)
							{
								foreach (XmlNode s in element["Slaves"].ChildNodes)
								{
									driver.SetMaster(s.Attributes["Ip"].Value, s.Attributes["Port"].Value);
								}
							}


							driver.Id = element.Attributes["Id"].Value;
							driver.Pw = element.Attributes["Pw"].Value;
							driver.Db = element.Attributes["Db"].Value;
							driver.Name = element.Attributes["Name"].Value;

							if (element.Attributes["Cript"] != null)
							{
								if (Convert.ToBoolean(element.Attributes["Cript"].Value) == true)
								{

									driver.Id = DesDecrypt(driver.Id, "toratora");
									driver.Pw = DesDecrypt(driver.Pw, "toratora");
								}
							}

							Engine.Database.Driver.AddSession(driver.Name, driver);
						}
					}*/



				}
			}
			catch (Exception e)
			{
				Console.WriteLine(e);
			}


			Engine.Database.Driver.Instance.Run();

			Framework.Api.AddLayer(Singleton<Layer>.Instance);
			//Framework.Api.AddLayer(Singleton<RedisLayer>.Instance);

			isOpen = true;




		}
		static public void CleanUp()
		{
			isOpen = false;
			if (Driver.Instance != null)
			{
				Driver.Instance.Close();
			}
		}


		public class ResultSet : IEnumerable<ResultSet.Cursor>
		{
			public bool HasCursors
			{
				get
				{
					if (cursors.Count == 0) { return false; }
					return true;
				}
			}

			public Cursor this[int index]
			{
				get
				{
					if (cursors.Count == 0) { return Singleton<Cursor>.Instance; }
					if (index >= cursors.Count) { return Singleton<Cursor>.Instance; }
					return cursors[index] as Cursor;
				}
			}

			public Cursor AddCursor()
			{
				Cursor cursor = new Cursor();
				cursors.Add(cursor);
				return cursor;
			}

			public IEnumerator<ResultSet.Cursor> GetEnumerator()
			{
				return (IEnumerator<ResultSet.Cursor>)cursors.GetEnumerator();
			}
			System.Collections.IEnumerator System.Collections.IEnumerable.GetEnumerator()
			{
				return cursors.GetEnumerator();
			}

			private List<Cursor> cursors = new List<Cursor>();

			public class Cursor : IEnumerable<Row>
			{
				private List<Row> Rows = new List<Row>();
				public int Count { get { return Rows.Count; } }
				public Row this[int index]
				{
					get
					{
						if (Rows.Count <= index) { return null; }
						return Rows[index] as Row;
					}
				}

				public Row AddRow()
				{
					Row row = new Row();
					Rows.Add(row);
					return row;
				}

				public IEnumerator<Row> GetEnumerator()
				{
					return (IEnumerator<Row>)Rows.GetEnumerator();
				}
				System.Collections.IEnumerator System.Collections.IEnumerable.GetEnumerator()
				{
					return Rows.GetEnumerator();
				}
			}
			public class Row : IEnumerable
			{
				private ArrayList Columns = new ArrayList();
				public int Count { get { return Columns.Count; } }
				public object this[int index]
				{
					get
					{
						if (Columns.Count <= index) { return null; }
						return Columns[index];
					}
				}

				public void AddColumn(object value)
				{
					Columns.Add(value);
				}
				public IEnumerator GetEnumerator()
				{
					return Columns.GetEnumerator();
				}

			}
		}


	}
}
