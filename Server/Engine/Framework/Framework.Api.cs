using Engine.Framework.IAP;
using Microsoft.CSharp;
using Microsoft.IO;
using Newtonsoft.Json;
using Newtonsoft.Json.Linq;
using System;
using System.CodeDom.Compiler;
using System.Collections;
using System.Collections.Concurrent;
using System.Collections.Generic;
using System.Diagnostics;
using System.Globalization;
using System.IO;
using System.IO.Compression;
using System.Linq;
using System.Linq.Expressions;
using System.Reflection;
using System.Security.Cryptography;
using System.Text;
using System.Threading;
using System.Threading.Tasks;
using System.Xml;

namespace Engine.Framework
{
	public static class Extension
	{
		public static void Swap<T>(this IList<T> list, int i, int j)
		{
			var temp = list[i];
			list[i] = list[j];
			list[j] = temp;
		}

		public static void Shuffle<T>(this IList<T> list)
		{
			for (var i = 0; i < list.Count; i++)
				list.Swap(i, Engine.Framework.Dice.Throw(i, list.Count));
		}

		public static long ToByte(this string value)
		{
			byte parsed = 0;
			if (byte.TryParse(value, out parsed) == true) { return parsed; }
			return 0;
		}

		public static long ToSByte(this string value)
		{
			sbyte parsed = 0;
			if (sbyte.TryParse(value, out parsed) == true) { return parsed; }
			return 0;
		}

		public static short ToInt16(this string value)
		{
			short parsed = 0;
			if (short.TryParse(value, out parsed) == true) { return parsed; }
			return 0;
		}

		public static ushort ToUInt16(this string value)
		{
			ushort parsed = 0;
			if (ushort.TryParse(value, out parsed) == true) { return parsed; }
			return 0;
		}

		public static int ToInt32(this string value)
		{
			int parsed = 0;
			if (int.TryParse(value, out parsed) == true) { return parsed; }
			return 0;
		}

		public static int ToInt32(this object value)
		{
			return (int)value;
		}
		public static int ToInt32(this char value)
		{
			int parsed = 0;
			if (int.TryParse(new string(value, 1), out parsed) == true) { return parsed; }
			return 0;
		}
		public static short ToInt16(this object value)
		{
			return (short)value;
		}

		public static long ToInt64(this object value)
		{
			return Convert.ToInt64(value);
		}

		public static int Code<T>(this T msg) where T : class
		{
			return Engine.Framework.Id<T>.Value;
		}

		//public static T Singleton<T>(this T msg) where T : class, new()
		//{
		//    return Engine.Framework.Singleton<T>.Instance;
		//}


		public static T ToProtobuf<T>(this string value) where T : global::Google.Protobuf.IMessage, new()
		{
			return global::Google.Protobuf.JsonParser.Default.Parse<T>(value);
		}

		public static string ToJson(this global::Google.Protobuf.IMessage value)
		{
			return global::Google.Protobuf.JsonFormatter.Default.Format(value);
		}


		//public static global::Google.Protobuf.CodedInputStream ToCodedInputStream(this global::Google.Protobuf.IMessage msg)
		//{
		//    var buf = new byte[msg.CalculateSize()];
		//    using (var os = new global::Google.Protobuf.CodedOutputStream(buf, true))
		//    {
		//        msg.WriteTo(os);
		//    }
		//    return new global::Google.Protobuf.CodedInputStream(buf);

		//}

		//public static global::Google.Protobuf.CodedOutputStream ToCodedOutputStream(this global::Google.Protobuf.IMessage msg)
		//{
		//    return new global::Google.Protobuf.CodedOutputStream(new byte[msg.CalculateSize()], true);
		//}

		/*--
		public static DateTime ToDateTime(this object value)
		{
			if (value is global::MySql.Data.Types.MySqlDateTime)
			{
				return ((global::MySql.Data.Types.MySqlDateTime)value).GetDateTime();
			}

			if (value is string)
			{
				return DateTime.Parse((string)value);
			}

			if (value is long)
			{
				return new DateTime((long)value);
			}

			return new DateTime(0);
		}
		--*/

		public static uint ToUInt32(this object value)
		{
			return (uint)value;
		}

		public static uint ToUInt32(this string value)
		{
			uint parsed = 0;
			if (uint.TryParse(value, out parsed) == true) { return parsed; }
			return 0;
		}

		public static long ToInt64(this string value)
		{
			long parsed = 0;
			if (long.TryParse(value, out parsed) == true) { return parsed; }
			return 0;
		}

		public static ulong ToUInt64(this string value)
		{
			ulong parsed = 0;
			if (ulong.TryParse(value, out parsed) == true) { return parsed; }
			return 0;
		}


		public static bool ToBoolean(this string value)
		{
			bool parsed = true;
			if (bool.TryParse(value, out parsed) == true) { return parsed; }
			return true;
		}

		public static float ToFloat(this string value)
		{
			float parsed = 0;
			if (float.TryParse(value, out parsed) == true) { return parsed; }
			return 0;
		}
	}

	public enum ServiceTypes
	{
		Dev = 0,
		Qa = 100,
		Review = 200,
		Live = 300,
	}

	static public partial class Api
	{
		//static public Engine.Framework.Config Config;
		public static JObject Config;
		public static ServiceTypes ServiceType = ServiceTypes.Live;

		//public abstract class Singleton<T> where T : new()
		//{
		//	private static readonly Lazy<T> _instance = new Lazy<T>(() => new T());

		//	[global::System.Diagnostics.DebuggerNonUserCodeAttribute]
		//	public static T Instance
		//	{
		//		get
		//		{
		//			return _instance.Value;
		//		}
		//	}


		//}

		/// <summary>
		/// github - https://github.com/Microsoft/Microsoft.IO.RecyclableMemoryStream
		/// blog - http://www.philosophicalgeek.com/2015/02/06/announcing-microsoft-io-recycablememorystream/
		/// </summary>
		static public RecyclableMemoryStreamManager RmsMgr { get; private set; }

		static public int ThreadCount { get => threadCount; }
		static private int threadCount = Convert.ToInt32(Math.Ceiling((Environment.ProcessorCount * 0.75) * 1.0));

		static public void ForceUseOneCPU()
		{
			threadCount = 1;
			Process.GetCurrentProcess().ProcessorAffinity = (IntPtr)2;
		}
		static public void SetForceNumThreads(int num)
		{
			threadCount = num;
		}
		public readonly static bool ForceOneCPU = false;
		
		static Api()
		{
			if (ForceOneCPU)
				threadCount = 1;

		}

		internal class Nortifier : Engine.Framework.INotifier
		{
			internal static Nortifier Instance = new Nortifier();
			public void Response<T>(T msg)
			{

			}
			public void Notify<T>(T msg)
			{
			}


			public void Serialize(Stream output) { }
		}

		private static readonly ThreadLocal<Random> _random = new ThreadLocal<Random>(() => new Random());
		public static Random Random { get { return _random.Value;  } }

		public static class Coupon
		{

			static char[] keys = { '2', '3', '4', '6', '7', '9', 'A', 'C', 'D', 'E', 'F', 'G', 'H', 'J', 'K', 'L', 'M', 'N', 'P', 'Q', 'R', 'T', 'U', 'V', 'W', 'X', 'Y', 'Z' };

			static private int GetValue(char c)
			{

				for (int i = 0; i < keys.Length; ++i)
				{
					if (keys[i] == c)
					{
						return i;
					}
				}

				return -1;

			}

			static public List<string> Generate(ushort index, ushort count)
			{

				List<string> coupons = new List<string>();

				for (ushort i = 0; i < count; ++i)
				{

					uint value = (uint)(index) << 16 | i;

					DESCryptoServiceProvider des = new DESCryptoServiceProvider();
					byte[] btKey = ASCIIEncoding.ASCII.GetBytes("^G!magi$");
					des.Key = btKey;
					des.IV = btKey;
					ICryptoTransform desencrypt = des.CreateEncryptor();

					byte[] encripted;
					//using (MemoryStream msEncrypt = new MemoryStream())
					using (MemoryStream msEncrypt = Api.RmsMgr.GetStream())
					{
						using (CryptoStream csEncrypt = new CryptoStream(msEncrypt, desencrypt, CryptoStreamMode.Write))
						{
							using (StreamWriter swEncrypt = new StreamWriter(csEncrypt))
							{
								swEncrypt.Write(value);
							}
							encripted = msEncrypt.ToArray();
						}
					}

					string coupon = "";
					for (int j = 0; j < 8; ++j)
					{

						byte c = encripted[j];

						char h = (char)(c / keys.Length);
						char l = (char)(c % keys.Length);

						coupon += keys[h];
						coupon += keys[l];

					}

					coupons.Add(coupon);
				}


				return coupons;
			}
			static public void Decript(string key, out ushort index, out ushort count)
			{

				char[] cuponKey = key.ToCharArray();
				byte[] buffer = new byte[8];
				for (int i = 0; i < 16; i += 2)
				{

					char c = cuponKey[i];
					int h = GetValue(c);

					c = cuponKey[i + 1];
					int l = GetValue(c);

					byte v = (byte)(h * keys.Length + l);
					buffer[i / 2] = v;

				}

				DESCryptoServiceProvider des = new DESCryptoServiceProvider();
				byte[] btKey = ASCIIEncoding.ASCII.GetBytes("^G!magi$");
				des.Key = btKey;
				des.IV = btKey;

				string plaintext;
				ICryptoTransform desdecrypt = des.CreateDecryptor();
				using (MemoryStream msDecrypt = new MemoryStream(buffer))
				{
					using (CryptoStream csDecrypt = new CryptoStream(msDecrypt, desdecrypt, CryptoStreamMode.Read))
					{
						using (StreamReader srDecrypt = new StreamReader(csDecrypt))
						{
							plaintext = srDecrypt.ReadToEnd();
						}
					}
				}
				uint value = Convert.ToUInt32(plaintext);

				index = (ushort)(value >> 16);
				count = (ushort)(value & 0x0000FFFF);

			}


			public static byte[] Key { get; set; }

			public static byte[] IV { get; set; }

			public static void Generate(ushort index, ushort count, StreamWriter fw)
			{

				for (ushort i = 0; i < count; ++i)
				{

					uint value = (uint)(index) << 16 | i;

					DESCryptoServiceProvider des = new DESCryptoServiceProvider();
					byte[] btKey = ASCIIEncoding.ASCII.GetBytes("^G!magi$");
					des.Key = btKey;
					des.IV = btKey;
					ICryptoTransform desencrypt = des.CreateEncryptor();

					byte[] encripted;
					using (MemoryStream msEncrypt = new MemoryStream())
					{
						using (CryptoStream csEncrypt = new CryptoStream(msEncrypt, desencrypt, CryptoStreamMode.Write))
						{
							using (StreamWriter swEncrypt = new StreamWriter(csEncrypt))
							{
								swEncrypt.Write(value);
							}
							encripted = msEncrypt.ToArray();
						}
					}

					string coupon = "";
					for (int j = 0; j < 8; ++j)
					{

						byte c = encripted[j];

						char h = (char)(c / keys.Length);
						char l = (char)(c % keys.Length);

						coupon += keys[h];
						coupon += keys[l];

					}

					fw.WriteLine(coupon);
				}

			}
		}

		public static void AddLayer(Engine.Framework.Layer layer)
		{
			lock (layers)
			{
				layers.Add(layer);
			}

		}
		private static List<Engine.Framework.Layer> layers = new List<Layer>();

		public static List<Engine.Framework.Layer> GetLayers()
		{
			return layers;
		}

		public class Watcher
		{
			private FileSystemWatcher watcher;
			protected Queue<string> changed = new Queue<string>();
			protected Queue<string> deleted = new Queue<string>();
			protected Queue<string> errors = new Queue<string>();
			protected bool forceUpdate = false;
			public string Path { get; set; }
			public string Filter { get; set; }
			protected Dictionary<string, DateTime> deletedLastWriteTime = new Dictionary<string, DateTime>();
			protected Dictionary<string, DateTime> changedLastWriteTime = new Dictionary<string, DateTime>();


			protected void AddCreateOrChange(string path)
			{
				lock (this)
				{
					if (changedLastWriteTime.ContainsKey(path) == true)
					{
						changedLastWriteTime[path] = DateTime.UtcNow;
					}
					else
					{
						changedLastWriteTime.Add(path, DateTime.UtcNow);
					}
				}
			}

			protected void AddDeleteOrRename(string path)
			{
			}
			protected virtual void OnCallback(string path, bool ret) { }
			protected virtual void OnDeleted(object sender, FileSystemEventArgs e)
			{

				lock (this)
				{
					FileInfo fi = new FileInfo(e.FullPath);
					if (fi == null) { return; }

					Console.WriteLine("Deleted : " + e.FullPath + " - " + DateTime.UtcNow);

					lock (deletedLastWriteTime)
					{
						if (deletedLastWriteTime.ContainsKey(e.FullPath) == true)
						{
							deletedLastWriteTime[e.FullPath] = DateTime.UtcNow;
						}
						else
						{
							deletedLastWriteTime.Add(e.FullPath, DateTime.UtcNow);
						}
					}
				}

			}
			protected virtual void OnCreated(object sender, FileSystemEventArgs e)
			{
				FileInfo fi = new FileInfo(e.FullPath);
				if (fi == null) { return; }
				AddCreateOrChange(e.FullPath);
			}
			protected virtual void OnRenamed(object sender, RenamedEventArgs e)
			{
				lock (this)
				{
					FileInfo fi = new FileInfo(e.FullPath);
					if (fi == null) { return; }

					Console.WriteLine("Renamed : " + e.FullPath + " - " + DateTime.UtcNow);

				}
			}
			protected virtual void OnChanged(object sender, FileSystemEventArgs e)
			{
				FileInfo fi = new FileInfo(e.FullPath);
				if (fi == null) { return; }
				AddCreateOrChange(e.FullPath);
			}
			internal void Run()
			{
				if (watcher != null) { return; }
				watcher = new FileSystemWatcher();

				Directory.CreateDirectory(Path);
				watcher.Path = Path;
				/* Watch for changes in LastAccess and LastWrite times, and
                   the renaming of files or directories. */
				watcher.NotifyFilter = NotifyFilters.LastWrite;
				// Only watch text files.
				watcher.Filter = Filter;

				// Add event handlers.
				watcher.Changed += new FileSystemEventHandler(OnChanged);
				watcher.Created += new FileSystemEventHandler(OnCreated);
				watcher.Deleted += new FileSystemEventHandler(OnDeleted);
				watcher.Renamed += new RenamedEventHandler(OnRenamed);

				// Begin watching.
				watcher.EnableRaisingEvents = true;
				watcher.IncludeSubdirectories = true;
			}
			public virtual void Update()
			{
			}

			internal void Refresh()
			{

				DateTime now = DateTime.UtcNow;
				lock (this)
				{

					foreach (var e in changedLastWriteTime)
					{
						var diff = now.Subtract(e.Value).TotalMilliseconds;
						if (diff >= 5000)
						{
							changed.Enqueue(e.Key);
						}
					}

					foreach (var e in changed)
					{
						changedLastWriteTime.Remove(e);
					}

					foreach (var e in deletedLastWriteTime)
					{
						var diff = now.Subtract(e.Value).TotalMilliseconds;
						if (diff >= 5000)
						{
							deleted.Enqueue(e.Key);
						}
					}

					foreach (var e in deleted)
					{
						deletedLastWriteTime.Remove(e);
					}

					if (changed.Count > 0 || deleted.Count > 0)
					{
						Update();
					}

				}

			}


			public bool IsError()
			{
				return errors.Count > 0;
			}

			public bool IsClear()
			{
				if (changed.Count > 0 || deleted.Count > 0)
				{
					return false;
				}
				return true;
			}
		}

		static public void AddWatcher(Watcher watcher)
		{

			lock (Api.watchers)
			{
				if (Api.watchers.ContainsKey(watcher.Path) == true) { return; }
				Api.watchers.Add(watcher.Path, watcher);
				watcher.Run();
			}
		}

		static public bool IsOverrided(string name)
		{
			lock (Api.watchers)
			{
				Watcher watcher;
				if (Api.watchers.TryGetValue(name, out watcher) == true)
				{
					if (watcher.IsClear() == true && watcher.IsError() == false)
					{
						return true;
					}
				}
				return true;
			}
		}


		public static string DesEncrypt(string value, string key)
		{
			//키 유효성 검사
			byte[] btKey = ASCIIEncoding.ASCII.GetBytes(key);

			//키가 8Byte가 아니면 예외발생
			if (btKey.Length != 8)
			{
				throw (new Exception("Invalid key. Key length must be 8 byte."));
			}

			//소스 문자열
			DESCryptoServiceProvider des = new DESCryptoServiceProvider();

			des.Key = btKey;
			des.IV = btKey;

			ICryptoTransform desencrypt = des.CreateEncryptor();

			using (MemoryStream msEncrypt = new MemoryStream())
			{
				using (CryptoStream csEncrypt = new CryptoStream(msEncrypt, desencrypt, CryptoStreamMode.Write))
				{
					using (StreamWriter swEncrypt = new StreamWriter(csEncrypt))
					{
						swEncrypt.Write(value);
					}
					byte[] encrypted = msEncrypt.ToArray();
					return Convert.ToBase64String(encrypted);
				}
			}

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
			using (MemoryStream msDecrypt = new MemoryStream(buffer))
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

		public static string Compress(MemoryStream stream)
		{
			stream.Position = 0;
			MemoryStream compressedStream = new MemoryStream();
			using (GZipStream compressionStream = new GZipStream(compressedStream,
							   CompressionMode.Compress))
			{
				stream.CopyTo(compressionStream);
			}

			return Convert.ToBase64String(compressedStream.ToArray());
		}

		public static MemoryStream Decompress(string base64)
		{
			byte[] array = Convert.FromBase64String(base64);
			MemoryStream compressed = new MemoryStream(array);

			MemoryStream original = new MemoryStream();
			using (GZipStream decompressionStream = new GZipStream(compressed, CompressionMode.Decompress))
			{
				decompressionStream.CopyTo(original);
			}
			return new MemoryStream(original.ToArray());
		}


		//[global::System.Serializable, global::ProtoBuf.ProtoContract(Name = @"BeginDownload")]
		//public partial class BeginDownload : global::ProtoBuf.IExtensible
		//{
		//    public BeginDownload() { }

		//    private string _Filename;
		//    [global::ProtoBuf.ProtoMember(1, IsRequired = true, Name = @"Filename", DataFormat = global::ProtoBuf.DataFormat.Default)]
		//    public string Filename
		//    {
		//        get { return _Filename; }
		//        set { _Filename = value; }
		//    }
		//    private global::ProtoBuf.IExtension extensionObject;
		//    global::ProtoBuf.IExtension global::ProtoBuf.IExtensible.GetExtensionObject(bool createIfMissing) { return global::ProtoBuf.Extensible.GetExtensionObject(ref extensionObject, createIfMissing); }
		//}

		//[global::System.Serializable, global::ProtoBuf.ProtoContract(Name = @"Datablock")]
		//internal partial class Datablock : global::ProtoBuf.IExtensible
		//{
		//    public Datablock() { }

		//    private string _Filename;
		//    [global::ProtoBuf.ProtoMember(1, IsRequired = true, Name = @"Filename", DataFormat = global::ProtoBuf.DataFormat.Default)]
		//    public string Filename
		//    {
		//        get { return _Filename; }
		//        set { _Filename = value; }
		//    }
		//    private byte[] _Data;
		//    [global::ProtoBuf.ProtoMember(2, IsRequired = true, Name = @"Data", DataFormat = global::ProtoBuf.DataFormat.Default)]
		//    public byte[] Data
		//    {
		//        get { return _Data; }
		//        set { _Data = value; }
		//    }
		//    private global::ProtoBuf.IExtension extensionObject;
		//    global::ProtoBuf.IExtension global::ProtoBuf.IExtensible.GetExtensionObject(bool createIfMissing) { return global::ProtoBuf.Extensible.GetExtensionObject(ref extensionObject, createIfMissing); }
		//}

		//[global::System.Serializable, global::ProtoBuf.ProtoContract(Name = @"EndDownload")]
		//public partial class EndDownload : global::ProtoBuf.IExtensible
		//{
		//    public EndDownload() { }

		//    private string _Filename;
		//    [global::ProtoBuf.ProtoMember(1, IsRequired = true, Name = @"Filename", DataFormat = global::ProtoBuf.DataFormat.Default)]
		//    public string Filename
		//    {
		//        get { return _Filename; }
		//        set { _Filename = value; }
		//    }

		//    private global::ProtoBuf.IExtension extensionObject;
		//    global::ProtoBuf.IExtension global::ProtoBuf.IExtensible.GetExtensionObject(bool createIfMissing) { return global::ProtoBuf.Extensible.GetExtensionObject(ref extensionObject, createIfMissing); }
		//}

		//[global::System.Serializable, global::ProtoBuf.ProtoContract(Name = @"Ok")]
		//internal partial class Ok : global::ProtoBuf.IExtensible
		//{
		//    public Ok() { }

		//    private global::ProtoBuf.IExtension extensionObject;
		//    global::ProtoBuf.IExtension global::ProtoBuf.IExtensible.GetExtensionObject(bool createIfMissing) { return global::ProtoBuf.Extensible.GetExtensionObject(ref extensionObject, createIfMissing); }
		//}


		//public class FileTransfer : Engine.Framework.Tasks.Job
		//{
		//    public delegate void CallbackTransfer(MemoryStream stream);
		//    internal enum State
		//    {
		//        Ready,
		//        Run,
		//        Close,
		//    }

		//    internal State Now;

		//    //public interface IManager
		//    //{
		//    //  void Upload(string[] files);
		//    //  void FileTransfer(uint PID, MemoryStream stream, FileTransfer.CallbackTransfer handle);
		//    //  void OnUploadComplete(string filename, bool ret);
		//    //  void OnDownloadComplete(string filename, MemoryStream stream);
		//    //}



		//    //public Engine.Framework.Tasks.Rpc Manager = null;
		//    private Queue<MemoryStream> blocks = new Queue<MemoryStream>();
		//    private uint retry = 0;
		//    public string UploadFile;
		//    void BuildData()
		//    {

		//        retry = 0;
		//        while (retry < 10)
		//        {
		//            try
		//            {


		//                FileStream originalFileStream = new FileStream(UploadFile, FileMode.Open, FileAccess.Read, FileShare.Read);
		//                //data.Version = CheckVersion.Versions[i];

		//                for (int len = 0; len < originalFileStream.Length; len += 65535)
		//                {
		//                    byte[] buffer = new byte[65535];
		//                    int size = originalFileStream.Read(buffer, 0, 65535);
		//                    MemoryStream mStream = new MemoryStream(buffer, 0, size);
		//                    MemoryStream compressedStream = new MemoryStream();
		//                    using (GZipStream compressionStream = new GZipStream(compressedStream, CompressionMode.Compress))
		//                    {
		//                        mStream.CopyTo(compressionStream);
		//                    }

		//                    blocks.Enqueue(compressedStream);

		//                }
		//                originalFileStream.Close();
		//                break;

		//            }
		//            catch (Exception)
		//            {
		//                blocks.Clear();
		//                global::System.Threading.Thread.Sleep(1000);
		//                ++retry;
		//            }
		//        }
		//    }

		//    //protected internal override void OnUpdate() {



		//    //}


		//}

		/*--
		internal class ScheduleLayer : Engine.Framework.Layer
		{
			public override int OnUpdate()
			{
				return base.OnUpdate();
			}

			internal override int Update()
			{
				Parallel.ForEach(_waitClose, options, (tasks) =>
				{
					Task task = null;
					int max = tasks.Value.Count;
					while (max > 0)
					{
						--max;
						if (tasks.Value.TryDequeue(out task) == false)
						{
							break;
						}

						if (task.Strand != tasks.Key)
						{
							Close(task);
							continue;
						}

						Layer.currentStrand.Value = tasks.Key;

						CurrentTask.Value = task;

						try
						{
							task.OnClose();
						}
						catch (Exception e)
						{
							Console.WriteLine(e);
						}
						finally
						{
							CurrentTask.Value = null;
						}

					}
				});

				long now = DateTime.UtcNow.Ticks;
				Parallel.ForEach(_entities, options, (tasks) => {


					Task task = null;

					int max = tasks.Value.Count;
					while (max > 0)
					{
						--max;
						if (tasks.Value.TryDequeue(out task) == false)
						{
							break;
						}

						Scheduler scheduler = task as Scheduler;
						if (scheduler == null) continue;

						if (scheduler.Next > now)
						{
							Post(task);
							continue;
						}

						scheduler.Next = DateTime.UtcNow.AddMilliseconds(scheduler.interval).Ticks;
						Layer.currentStrand.Value = tasks.Key;
						CurrentTask.Value = task;
						if (task.ToRun())
						{
							task.OnUpdate();

							try
							{
								for (int c = 0; task.messages.Count > 0 && c < 5 && task.interrupted == false && task.Strand == tasks.Key; ++c)
								{
									if (task.messages.TryDequeue(out Task.Callback callback) == false) { break; }
									try
									{
										callback();
									}
									catch (Exception e)
									{
										task.OnException(e);
									}
								}
							}
							catch (Exception e)
							{
								Console.WriteLine(e);
							}

							if (task.ToIdle())
							{
								if (task.ToWait())
								{
									Post(task);
								}
							}
						}


					}
				});

				return 0;
			}
		}
		--*/
		static Thread thread = null;
		static internal bool isOpen = false;

		static private HashSet<string> needAssemblies = new HashSet<string>();
		static private HashSet<string> ignoreAssemblies = new HashSet<string>();
		static private Dictionary<Type, Tuple<Type, Assembly>> assemblies = new Dictionary<Type, Tuple<Type, Assembly>>();
		static internal Dictionary<string, Api.Watcher> watchers = new Dictionary<string, Api.Watcher>();

		private static void LayerUpdate()
		{

			//Engine.Framework.Layers.Action actionLayer = new Engine.Framework.Layers.Action();
			//Engine.Framework.Layers.Entity entityLayer = new Engine.Framework.Layers.Entity();
			//Engine.Framework.Layers.Mediator mediatorLayer = new Engine.Framework.Layers.Mediator();
			//Engine.Framework.Layers.Job jobLayer = new Engine.Framework.Layers.Job();
			//Engine.Framework.Layers.Rpc rpcLayer = new Engine.Framework.Layers.Rpc();
			LayerUpdateTP layerUpdateTP = new LayerUpdateTP();

			while (isOpen)
			{

				int wait = 0;
				lock (layers)
				{
					foreach (var e in layers)
					{
						wait += e.Update(layerUpdateTP);
					}
				}


				lock (watchers)
				{
					foreach (var watcher in watchers)
					{

						try
						{
							watcher.Value.Refresh();
						}
						catch (Exception e)
						{
							Console.WriteLine("watcher.Value.Update() Exception\n" + e);
						}
					}
				}



				if (wait > 0)
				{
				}
				else
				{

					//global::System.Threading.Thread.Yield();
					global::System.Threading.Thread.Sleep(10);
					////GC.Collect();
					//long totalMemory = GC.GetTotalMemory(false);
					//Console.WriteLine("totalMemory : " + (totalMemory / 1024) / 1024);
				}

			}

			return;
		}


		private static void Override()
		{


		}

		public class OverrideWatcher : Api.Watcher
		{
			protected DateTime configLastWriteTime = DateTime.UtcNow;
			protected bool configChanged = false;
			protected string configPath = "";

			protected override void OnCreated(object sender, FileSystemEventArgs e)
			{

				FileInfo fi = new FileInfo(e.FullPath);
				if (fi == null) { return; }

				if (System.IO.Path.GetFileName(e.FullPath).ToLower() == "config.xml")
				{
					lock (this)
					{
						configPath = e.FullPath;
						configChanged = true;
						configLastWriteTime = DateTime.UtcNow;
					}
				}
				else
				{
					base.OnCreated(sender, e);
				}
			}
			protected override void OnChanged(object sender, FileSystemEventArgs e)
			{

				FileInfo fi = new FileInfo(e.FullPath);
				if (fi == null) { return; }

				if (System.IO.Path.GetFileName(e.FullPath).ToLower() == "config.xml")
				{
					lock (this)
					{
						configPath = e.FullPath;
						configChanged = true;
						configLastWriteTime = DateTime.UtcNow;
					}
				}
				else
				{
					base.OnChanged(sender, e);
				}

			}

			static HashSet<string> buildedAssemblies = new HashSet<string>();
			private void Update(Queue<string> datas)
			{

				//lock (datas)
				//{

				//	if (datas.Count == 0) { return; }

				//	CompilerParameters parameters = new CompilerParameters();
				//	parameters.GenerateInMemory = true;
				//	parameters.GenerateExecutable = false;
				//	parameters.IncludeDebugInformation = false;


				//	parameters.ReferencedAssemblies.Add("Microsoft.CSharp.dll");

				//	foreach (var e in buildedAssemblies)
				//	{
				//		parameters.ReferencedAssemblies.Add(e);
				//	}

				//	foreach (global::System.Reflection.Assembly b in AppDomain.CurrentDomain.GetAssemblies())
				//	{

				//		foreach (var m in b.Modules)
				//		{

				//			try
				//			{
				//				var dll = global::System.IO.Path.GetExtension(m.Name);
				//				if (dll == null) { continue; }
				//				if (dll.ToLower() != ".dll" && dll.ToLower() != ".exe") { continue; }

				//				if (Engine.Framework.Attributes.Override.IsContain(m.Name.ToLower()) == true) { continue; }

				//			}
				//			catch (ArgumentException)
				//			{
				//			}
				//			catch (Exception e)
				//			{

				//				Console.WriteLine("Override Exception " + e);
				//				Error(e.ToString());
				//				errors.Enqueue(e.ToString());
				//				continue;
				//			}

				//			if (m.Name == "Microsoft.VisualStudio.HostingProcess.Utilities.dll" ||
				//				m.Name == "Microsoft.VisualStudio.HostingProcess.Utilities.Sync.dll" ||
				//				m.Name == "Microsoft.VisualStudio.Debugger.Runtime.dll" ||
				//				m.Name == "mscorlib.resources.dll" ||
				//				m.Name == "System.EnterpriseServices.Wrapper.dll" ||
				//				m.Name == "(알 수 없음)" ||
				//				m.Name == "<알 수 없음>" ||
				//				m.Name == "<Unknown>" ||
				//				m.Name == "<In Memory Module>" ||
				//				m.Name == "<메모리 모듈>")
				//			{
				//				continue;
				//			}
				//			parameters.ReferencedAssemblies.Add(m.Name);
				//			//Console.WriteLine(m.Name);
				//		}

				//	}


				//	Engine.Framework.Attributes.Override.AddReference(parameters);

				//	foreach (var fullPath in datas)
				//	{

				//		try
				//		{
				//			if (global::System.IO.Path.GetFileName(fullPath) == String.Empty)
				//			{
				//				continue;
				//			}

				//			Console.WriteLine("Override Begin. Compile " + fullPath);

				//			TextReader reader = File.OpenText(fullPath);
				//			string source = reader.ReadToEnd();
				//			reader.Close();

				//			CSharpCodeProvider codeProvider = new CSharpCodeProvider();


				//			parameters.OutputAssembly = string.Format("{0}/{1}.dll", Directory.GetCurrentDirectory(), System.IO.Path.GetFileName(fullPath));


				//			CompilerResults results = codeProvider.CompileAssemblyFromFile(parameters, fullPath);
				//			Assembly assembly = null;


				//			codeProvider.Dispose();


				//			if (!results.Errors.HasErrors)
				//			{
				//				assembly = results.CompiledAssembly;
				//				Console.WriteLine("Success");

				//				buildedAssemblies.Remove(parameters.OutputAssembly);
				//				buildedAssemblies.Add(parameters.OutputAssembly);
				//			}
				//			else
				//			{

				//				//foreach (CompilerError err in results.Errors)
				//				//{
				//				//	if (err.IsWarning) continue;
				//				//}

				//				errors.Enqueue(fullPath);
				//				string error = "";
				//				for (int i = 0; i < results.Output.Count; i++)
				//				{
				//					error += results.Output[i];
				//					error += "\r\n";
				//					Console.WriteLine(results.Output[i]);
				//				}
				//				Console.WriteLine("Override Compile Error - " + fullPath);
				//				Error(error);

				//				continue;
				//			}

				//			var classes = (from type in assembly.GetTypes() where type.IsClass select type);

				//			foreach (var c in classes)
				//			{

				//				var overrided = c.GetCustomAttribute(typeof(Engine.Framework.Attributes.Override), false);
				//				if (overrided == null) { continue; }

				//				//                                var query = c.GetCustomAttribute(typeof(Engine.Database.Attributes.Query), false) as Engine.Database.Attributes.Query;


				//				{
				//					var methods = c.GetMethods(BindingFlags.Public | BindingFlags.Static | BindingFlags.FlattenHierarchy);

				//					foreach (var m in methods)
				//					{

				//						if (m.IsGenericMethod == false) { continue; }
				//						if (m.Name.Contains("Override") == false) { continue; }
				//						var gm = m.MakeGenericMethod(c.BaseType);
				//						gm.Invoke(null, new object[] { c });

				//					}
				//				}



				//			}

				//		}
				//		catch (Exception e)
				//		{
				//			Console.WriteLine("Override Exception " + e);
				//			Error(e.ToString());
				//			errors.Enqueue(fullPath);
				//		}
				//	}
				//	datas.Clear();
				//}

			}

			private void Error(string value)
			{
				string now = string.Format("{0:yyyy-MM-dd_hh-mm-ss}.log", DateTime.UtcNow);
				string path = Directory.GetCurrentDirectory() + "../Override/Error/";
				Directory.CreateDirectory(path);
				using (var file = File.CreateText(path + now))
				{
					file.WriteLine(value);
					file.Flush();
					file.Close();
				}
			}
			public override void Update()
			{

				lock (this)
				{
					if (configChanged == true)
					{

						if (DateTime.UtcNow.Subtract(configLastWriteTime).TotalMilliseconds >= 5000)
						{
							configChanged = false;
							Update(configPath);
						}

					}
				}

				Update(changed);
			}

			private void Update(string configPath)
			{

				try
				{

					XmlDocument doc = new XmlDocument();
					doc.Load(configPath);

					Engine.Framework.Attributes.Override.Clear();

					var root = doc.DocumentElement;
					foreach (XmlElement e in root["Need"].ChildNodes)
					{
						Engine.Framework.Attributes.Override.AddReference(e.Attributes["Name"].Value);
					}
					foreach (XmlElement e in root["Ignore"].ChildNodes)
					{
						Engine.Framework.Attributes.Override.RemoveReference(e.Attributes["Name"].Value);
					}

				}
				catch (Exception e)
				{
					Console.WriteLine(e);
				}

			}
		};
		internal class OverrideConfigWatcher : Api.Watcher
		{
			private void Update(Queue<string> datas)
			{

				lock (datas)
				{

					if (datas.Count == 0) { return; }

					foreach (var fullPath in datas)
					{
						if (global::System.IO.Path.GetFileName(fullPath) == String.Empty)
						{
							continue;
						}

						Update(fullPath);
					}
					datas.Clear();
				}

			}
			public override void Update()
			{

				Update(changed);
			}

			internal static void Update(string configPath)
			{


				try
				{

					XmlDocument doc = new XmlDocument();
					doc.Load(configPath);

					Engine.Framework.Attributes.Override.Clear();

					var root = doc.DocumentElement;
					foreach (XmlElement e in root["Need"].ChildNodes)
					{
						Engine.Framework.Attributes.Override.AddReference(e.Attributes["Name"].Value);
					}
					foreach (XmlElement e in root["Ignore"].ChildNodes)
					{
						Engine.Framework.Attributes.Override.RemoveReference(e.Attributes["Name"].Value);
					}

				}
				catch (Exception e)
				{
					Console.WriteLine(e);
				}

			}
		};
		public class MetadataWatcher : Engine.Framework.Api.Watcher
		{
			public delegate void ReloadCallback(string path);

			static private Dictionary<string, ReloadCallback> WatchFiles = new Dictionary<string, ReloadCallback>();
			static private Dictionary<string, System.Type> WatchFilesByType = new Dictionary<string, System.Type>();
			static public void AddWatchFile(string path, ReloadCallback callback)
			{

				try
				{
					WatchFiles.Add(global::System.IO.Path.GetFileName(path).ToLower(), callback);
				}
				catch (Exception e)
				{
					Console.WriteLine(path + " " + e);
				}

			}
			protected void Update(Queue<string> datas)
			{

				lock (datas)
				{
					if (datas.Count == 0) { return; }

					ReloadCallback callback = null;
					System.Type type = null;
					int count = datas.Count;
					for (int i = 0; i < count; ++i)
					{
						var path = datas.Dequeue();

						var filename = global::System.IO.Path.GetFileName(path).ToLower();
						if (WatchFiles.TryGetValue(filename, out callback) == true)
						{
							try
							{
								callback(path);
								OnCallback(path, true);
								Console.WriteLine(path + " - Success");
							}
							catch (IOException)
							{
								datas.Enqueue(path);
							}
							catch (Exception e)
							{
								Console.WriteLine(path + " - Exception " + e);
								OnCallback(path, false);
							}
						}
						else if (WatchFilesByType.TryGetValue(filename, out type) == true)
						{

							try
							{
								foreach (var attribute in type.GetCustomAttributes(false))
								{

									var metadata = attribute as Engine.Framework.Attributes.Metadata;
									if (metadata != null)
									{
										var method = typeof(Repository).GetMethod("Load", new System.Type[] { typeof(string) });
										method = method.MakeGenericMethod(type);
										method.Invoke(null, new object[] { path });

										if (string.IsNullOrEmpty(metadata.Callback) == false)
										{
											method = type.GetMethod(metadata.Callback, System.Reflection.BindingFlags.Static | System.Reflection.BindingFlags.Public | System.Reflection.BindingFlags.NonPublic | BindingFlags.FlattenHierarchy);
											if (method != null)
											{
												method.Invoke(null, null);
											}
										}
										Console.WriteLine(path + " - Success");
										break;
									}

								}
							}
							catch (IOException)
							{
								datas.Enqueue(path);
							}
							catch (Exception e)
							{
								Console.WriteLine(path + " - Exception " + e);
								OnCallback(path, false);
							}

						}
						else
						{
							Console.WriteLine(path + " - Fail");
						}
					}
				}
			}

			public override void Update()
			{
				//Update(created);
				Update(changed);
			}


			internal static void AddWatchFile(string path, Type c)
			{
				WatchFilesByType.Add(global::System.IO.Path.GetFileName(path).ToLower(), c);
			}
		};
		static public int GetWeekOfYear()
		{
			var cultureInfo = CultureInfo.CurrentCulture;

			CalendarWeekRule calendarWeekRule = cultureInfo.DateTimeFormat.CalendarWeekRule;

			DayOfWeek firstDayOfWeek = cultureInfo.DateTimeFormat.FirstDayOfWeek;

			return cultureInfo.Calendar.GetWeekOfYear(DateTime.UtcNow, calendarWeekRule, firstDayOfWeek);
		}

		static int _rmsMgrBlockSize = 0;
		static int _rmsMgrLargeBufferMultiple = 0;
		static int _rmsMgrMaxBufferSize = 0;

		static public void SetRmsMgrParams(int blockSize, int largeBufferMultiple, int maxBufferSize)
		{
			_rmsMgrBlockSize = blockSize;
			_rmsMgrLargeBufferMultiple = largeBufferMultiple;
			_rmsMgrMaxBufferSize = maxBufferSize;
		}

		static public void StartUp(bool startLayerUpdatingThreadNow = true)
		{
			if (isOpen == true)
				return;

			Console.WriteLine("Engine.Framework.Api.StartUp");

			if (_rmsMgrBlockSize != 0)
				RmsMgr = new RecyclableMemoryStreamManager(_rmsMgrBlockSize, _rmsMgrLargeBufferMultiple, _rmsMgrMaxBufferSize);
			else
				RmsMgr = new RecyclableMemoryStreamManager();

			Logger.Instance.StartUp(Logger.eWriteType.File);

			string configFilePath = AppDomain.CurrentDomain.BaseDirectory + "Config.json";
			var json = File.ReadAllText(configFilePath);
			Config = JObject.Parse(json);
			string configFilePathOverriden = AppDomain.CurrentDomain.BaseDirectory + @"..\Override\Config.json";
			if(File.Exists(configFilePathOverriden))
			{
				JsonMergeSettings mergeSettings = new JsonMergeSettings()
				{ MergeArrayHandling = MergeArrayHandling.Replace, MergeNullValueHandling = MergeNullValueHandling.Ignore };

				JObject configO = JObject.Parse(File.ReadAllText(configFilePathOverriden));
				Config.Merge(configO, mergeSettings);
				//File.WriteAllText(AppDomain.CurrentDomain.BaseDirectory + "..\\Override\\Config.Merged.json", Config.ToString());
			}

			string serviceTypeS = (string)Config["General"]["ServiceType"];
			if (serviceTypeS.Equals("DEV", StringComparison.OrdinalIgnoreCase))
				Api.ServiceType = ServiceTypes.Dev;
			else if (serviceTypeS.Equals("QA", StringComparison.OrdinalIgnoreCase))
				Api.ServiceType = ServiceTypes.Qa;
			else if (serviceTypeS.Equals("Review", StringComparison.OrdinalIgnoreCase))
				Api.ServiceType = ServiceTypes.Review;

			ServerClock.Initialize((int)Config["General"]["TimeZone"], (int)Config["General"]["ContentTimeOffset"]);
			//Engine.Framework.Id<Api.BeginDownload>.Value = 0xFFFF0001;
			//Engine.Framework.Id<Api.Datablock>.Value = 0xFFFF0002;
			//Engine.Framework.Id<Api.EndDownload>.Value = 0xFFFF0003;
			//Engine.Framework.Id<Api.Ok>.Value = 0xFFFF0004;

			var jtoken = Engine.Framework.Api.Config["General"]["NumThreads"];
			if (jtoken != null)
			{
				int numThreads = (int)jtoken;
				if (numThreads > 0)
					Engine.Framework.Api.SetForceNumThreads(numThreads);
			}
			Console.WriteLine($"CPU Count:{Environment.ProcessorCount} Thread Count{Engine.Framework.Api.ThreadCount}");


			ThreadPool.SetMaxThreads(64, 32);
			ThreadPool.SetMinThreads(32, 16);
			/*--
			string path = Directory.GetCurrentDirectory();
			path += "/Override/";
			Directory.CreateDirectory(path);
			Api.Watcher watcher = new OverrideWatcher();
			watcher.Path = path;
			watcher.Filter = "*.cs";
			Api.AddWatcher(watcher);

			watcher = new OverrideConfigWatcher();
			watcher.Path = path;
			watcher.Filter = "*.xml";
			Api.AddWatcher(watcher);
			--*/
			Engine.Framework.Attributes.Metadata.StartUp();
			Engine.Framework.Attributes.Override.StartUp();


			// set sync context for ui thread so async void exceptions can be handled, keeps process alive

			// ensure unobserved task exceptions (unawaited async methods returning Task or Task<T>) are handled

			// ensure general app exceptions are handled
			AppDomain.CurrentDomain.UnhandledException += App_UnhandledException;

			TaskScheduler.UnobservedTaskException += OnUnobservedTaskException;
			isOpen = true;

			if (startLayerUpdatingThreadNow)
			{
				StartLayerUpdating();
			}

			var classes = (from asm in AppDomain.CurrentDomain.GetAssemblies()
						   from type in asm.GetTypes()
						   where type.IsClass
						   select type);

			List<KeyValuePair<int, System.Type>> attributes = new List<KeyValuePair<int, Type>>();
			foreach (var c in classes)
			{

				foreach (var attribute in c.GetCustomAttributes(false))
				{

					var startUp = attribute as Engine.Framework.Attributes.StartUp;
					if (startUp != null)
					{
						attributes.Add(new KeyValuePair<int, System.Type>(startUp.Priority, c));
					}
				}
			}



			//--Engine.Framework.Attributes.GenerateId.StartUp();
			//--Engine.Framework.Attributes.Initialize.StartUp();
			//Engine.Database.Attributes.Query.StartUp();

			var list = attributes.OrderBy(x => x.Key).ToList();
			foreach (var c in list)
			{
				c.Value.GetMethod("StartUp").Invoke(null, null);
			}

			//--Add(Singleton<ScheduleLayer>.Instance);

			//Tasks.Rpc.HealthChecker.Instance.Update(3000);

			AddLayer(Singleton<ScheduleLayer>.Instance);

			//AddLayer(Singleton<PurchaseVerification.Layer>.Instance);

			//PurchaseVerification.Instance.Run();

			StartLayerUpdating();
		}

		static void StartLayerUpdating()
		{
			if (thread != null) // alreay start
				return;
			thread = new Thread(new ThreadStart(LayerUpdate));
			thread.Name = "LayerUpdate";
			thread.IsBackground = true;
			thread.Start();
		}

		private static void App_UnhandledException(object sender, UnhandledExceptionEventArgs e)
		{
			Exception ex = (Exception)e.ExceptionObject;
			Console.WriteLine("MyHandler caught : " + ex.Message);

			//e.IsTerminating = false;

		}

		private static void OnUnobservedTaskException(object sender, UnobservedTaskExceptionEventArgs e)
		{
			e.SetObserved();
			Console.WriteLine("OnUnobservedTaskException " + e.Exception);
		}

		private static void OnDeleted(object sender, FileSystemEventArgs e)
		{
		}

		private static void OnCreated(object sender, FileSystemEventArgs e)
		{
		}

		private static void OnRenamed(object sender, RenamedEventArgs e)
		{
		}

		private static void OnChanged(object sender, FileSystemEventArgs e)
		{



		}

		static public void CleanUp()
		{
			//Tasks.Rpc.HealthChecker.Instance.Close();
			
			isOpen = false;
			thread.Join();
		}

		//public static void WriteProfileString(string app, string key, string value)
		//{
		//	Microsoft.Win32.RegistryKey regKey = Microsoft.Win32.Registry.CurrentUser.OpenSubKey(app);
		//	if(regKey == null)
		//		regKey = Microsoft.Win32.Registry.CurrentUser.CreateSubKey(app);
		//	regKey.DeleteValue(key);
		//	regKey.SetValue(key, value);
		//	regKey.Close();
		//}
		//public static string GetProfileString(string app, string key)
		//{
		//	Microsoft.Win32.RegistryKey regKey = Microsoft.Win32.Registry.CurrentUser.OpenSubKey(app);
		//	if (regKey == null)
		//		return string.Empty;
		//	string val = (string)regKey.GetValue(key, string.Empty);
		//	regKey.Close();
		//	return val;
		//}

		public static IErrorHandler EH = new DefaultErrorHandler();
	}
}
