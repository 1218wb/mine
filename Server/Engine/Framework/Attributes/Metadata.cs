using Engine.Framework;
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace Engine.Framework.Attributes
{
	[AttributeUsage(AttributeTargets.Class)]
	public class Metadata : Attribute
	{
		public enum Type
		{
			Xml = 0,
			Json = 1,
		}

		private Type type;
		private string extension;
		internal string Callback { get; private set; }
		internal string Filename { get; private set; }

		//public static void Load(string path) {
		//	Repository.LoadFromFile<HighkurdStage>(path);
		//}


		public Metadata(Type type = Type.Xml, string filename = "", string callback = "", string extension = "")
		{
			this.type = type;
			this.Callback = callback;
			this.Filename = filename;
			this.extension = extension;
		}

		static public void StartUp()
		{

			var classes = (from asm in AppDomain.CurrentDomain.GetAssemblies()
						   from type in asm.GetTypes()
						   where type.IsClass
						   select type);


			foreach (var c in classes)
			{

				foreach (var attribute in c.GetCustomAttributes(false))
				{

					var metadata = attribute as Engine.Framework.Attributes.Metadata;
					if (metadata != null)
					{


						string loader = "LoadXml";

						if (metadata.type == Type.Json)
						{
							loader = "LoadJson";
						}

						var method = typeof(Repository).GetMethod(loader, new System.Type[] { typeof(string) });
						if (method.IsGenericMethod == true)
						{
							method = method.MakeGenericMethod(c);

						}

						string filename = metadata.Filename;
						if (string.IsNullOrEmpty(filename) == true)
						{
							filename = c.Name;
						}

						string extension = ".xml";
						if (metadata.type == Type.Json)
						{
							extension = ".json";
						}

						if (!string.IsNullOrEmpty(metadata.extension))
						{
							extension = "." + metadata.extension;
							extension = Path.GetExtension(extension);
						}
						string path = Directory.GetParent(Directory.GetCurrentDirectory()) + "/Metadata/" + filename + extension;
						Console.WriteLine("Load Matadata " + filename + extension);

						method.Invoke(null, new object[] { path });


						Engine.Framework.Api.MetadataWatcher.AddWatchFile(path, c);

						if (string.IsNullOrEmpty(metadata.Callback) == false)
						{
							method = c.GetMethod(metadata.Callback, System.Reflection.BindingFlags.Static | System.Reflection.BindingFlags.Public | System.Reflection.BindingFlags.NonPublic);
							if (method != null)
							{
								method.Invoke(null, null);
							}
						}

					}


				}
			}

		}


	}
}
