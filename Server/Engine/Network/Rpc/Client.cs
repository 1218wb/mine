using Engine.Framework;
using System;
using System.Collections.Concurrent;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Text;
using System.Threading;
using System.Threading.Tasks;

namespace Engine.Network.Rpc
{
	public abstract class Client : Engine.Framework.Task, Engine.Network.IRpc
	{
		public class Notifier : Engine.Framework.INotifier
		{
			public class Serializer<T> : Engine.Framework.ISerializer
			{
				public void Serialize(Stream output)
				{
					int len = (int)output.Length;
					var proto = Message as Google.Protobuf.IMessage;
					BinaryWriter bw = new BinaryWriter(output);
					bw.Write(proto.CalculateSize() + (sizeof(int) * 4));
					bw.Write(Engine.Framework.Id<T>.Value);
					bw.Write((int)0);
					bw.Write(UID);

					using (var co = new Google.Protobuf.CodedOutputStream(output, true))
					{
						proto.WriteTo(co);
					}
				}
				public int UID;
				internal T Message;
			}
			public void Response<T>(T msg)
			{
				var serializer = new Serializer<T>();
				serializer.UID = UID;
				serializer.Message = msg;
				stub.Write(serializer);

			}
			public void Notify<T>(T msg)
			{
				var serializer = new Serializer<T>();
				serializer.UID = 0;
				serializer.Message = msg;
				stub.Write(serializer);
			}


			internal Client stub;
			public int UID;

		}
		protected Protocol.Tcp _tcp = null;
		bool _useTcpCompress;
		public string Ip { get; set; }
		public int Port { get; set; }

		public int RequestCounter { get; private set; }

		public delegate void OnLoginResultEvent(bool success);
		public OnLoginResultEvent OnLoginResult;
		
		public delegate void AsyncCallback<T>(T msg);
		private delegate void ResponseCallback(global::System.IO.Stream stream);

		public Client(Engine.Framework.Layer layer, bool useTcpCompress = false) : base(layer)
		{
			_useTcpCompress = useTcpCompress;
		}

		private ConcurrentDictionary<int, ResponseCallback> waitResponse = new ConcurrentDictionary<int, ResponseCallback>();

		private int Sequence = 0;

		public void Health() { }
		public void OnHealth() { }

		public void Request<T>(T msg, AsyncCallback<T> callback)
			where T : Google.Protobuf.IMessage<T>
		{
			int seq = Interlocked.Increment(ref Sequence);

			RequestCounter++;

			ResponseCallback responder = (cis) =>
			{

				if (cis != null)
				{
					var ret = ProtobufParser<T>.Parser.ParseFrom(cis);
					PostMessage(() => { callback(ret); });
				}
				else
				{
					PostMessage(() => { callback((default(T))); });
				}

			};

			waitResponse.TryAdd(seq, responder);
			var stream = SerializeProtobuf<T>(seq, 0, 0, msg);
			{
				if (_tcp.Write(stream) == false)
				{
					responder = null;
					waitResponse.TryRemove(seq, out responder);
					//CHECK: responder?.Invoke(new MemoryStream());
				}
			}
		}

		public void SetEncript(string key, string iv)
		{
			if (string.IsNullOrEmpty(key))
			{
				_tcp.SetAES(null);
				return;
			}
			byte[] aesKey = Convert.FromBase64String(key);
			byte[] aesIV = Convert.FromBase64String(iv);

			var aes = System.Security.Cryptography.Aes.Create();
			aes.Key = aesKey;
			aes.IV = aesIV;
			_tcp.SetAES(aes);
		}

		public void Write(MemoryStream stream)
		{
			_tcp.Write(stream);
		}

		public void Notify<T>(T msg)
			where T : Google.Protobuf.IMessage<T>
		{
			if (_tcp == null)
			{
				Console.WriteLine($"Rpc client {this.GetType()} tcp == null!!");
				return;
			}
			var stream = Engine.Network.Api.ProtobufToMemoryStream<T>(0, 0, msg);
			_tcp.Write(stream);
		}

		protected virtual void onTryConnect()
		{
		}

		protected virtual void onDisconnect()
		{
			Console.WriteLine($"Rpc client {this.GetType()} Disconnected - {DateTime.UtcNow}");
			//if (Engine.Network.Api.IsOpen == true)
			//{
			//	Task.Run(() => {
			//		System.Threading.Thread.Sleep(10000);
			//		tcp = new Protocol.Tcp();
			//		tcp.OnRead = onRead;
			//		tcp.OnDisconnect = onDisconnect;
			//		tcp.OnConnect = onConnect;
			//		tcp.Connect(Ip, Port, _useTcpCompress);
			//	});
			//}
			//tc.Connect()
		}

		public void Connect(string address)
		{
			if (_tcp != null && !_tcp.IsClosed()) { throw new Exception("tcp != null"); }

			onTryConnect();

			setAddress(address);

			_tcp = new Protocol.Tcp();
			_tcp.OnRead = onRead;
			_tcp.OnDisconnect = onDisconnect;
			_tcp.OnConnect = onConnect;
			_tcp.Connect(Ip, Port, _useTcpCompress);
		}

		// 비동기 버전. 스트레스 테스트를 위해 급조.
		public async Task<Result> ConnectAsync(string address)
		{
			if (_tcp != null && !_tcp.IsClosed()) { throw new Exception("tcp != null"); }

			setAddress(address);

			_tcp = new Protocol.Tcp();
			_tcp.OnRead = onRead;
			_tcp.OnDisconnect = onDisconnect;
			_tcp.OnConnect = onConnect;
			Result result = await _tcp.ConnectAsync(Ip, Port, _useTcpCompress);

			return result;
		}

		void setAddress(string address)
		{
			string[] ipAndPort = address.Split(new char[] { ':' });
			try
			{
				Ip = ipAndPort[0];
				Port = int.Parse(ipAndPort[1]);
			}
			catch (Exception)
			{
				Debug.WriteLine("Invalid Server Address Format: " + address);
				throw;
			}
		}

		public void Disconnect()
		{
			if (_tcp != null && !_tcp.IsClosed())
				_tcp.Disconnect();
		}

		protected virtual void onConnect(bool ret)
		{
			if (ret == true)
			{
				Console.WriteLine($"Rpc client {this.GetType()} Connected - {DateTime.UtcNow}");
			}
			else
			{
				Console.WriteLine($"Rpc client {this.GetType()} Connect Fail");
			}
		}

		internal void Write(Engine.Framework.ISerializer notifier)
		{
			_tcp.Write(notifier);
		}
		//internal void Response<T>(int skeleton, T msg) where T : Google.Protobuf.IMessage
		//{
		//	var stream = SerializeProtobuf<T>(0, skeleton, msg);
		//	_tcp.Write(stream);
		//}

		private int onRead(MemoryStream stream)
		{
			// parseStream;
			byte[] array = stream.GetBuffer();

			int pos = 0;
			stream.Seek(0, SeekOrigin.Begin);

			while (pos < stream.Length)
			{
				int len = BitConverter.ToInt32(array, pos);

				if (len + pos > stream.Length)
				{
					break;
				}


				int pid = BitConverter.ToInt32(array, pos + sizeof(int));
				int stub = BitConverter.ToInt32(array, pos + sizeof(int) + sizeof(int));
				int skeleton = 0;// BitConverter.ToInt32(array, pos + sizeof(int) + sizeof(int) + sizeof(int));

				const int headerSize = sizeof(int) + sizeof(int) + sizeof(int);// + sizeof(int);
				//using (MemoryStream mem = new MemoryStream(array, pos + headerSize, len - headerSize, true, true))
				MemoryStream mem = Engine.Framework.Api.RmsMgr.GetStream("Client.onRead", array, pos + headerSize, len - headerSize);
				{
					ResponseCallback callback = null;
					if (waitResponse.TryRemove(stub, out callback) == true)
					{
						//Console.WriteLine($"{this.GetType()} Response Recved  PID : {pid}");
						callback(mem);
					}
					else
					{
						var notifier = new Notifier();
						notifier.UID = skeleton;
						notifier.stub = this;
						//Console.WriteLine($"{this.GetType()} Request Recved  PID : {pid}");
						PostMessage(Api.Binder(this, notifier, pid, mem));
					}
				}

				pos += len;
			}

			stream.Seek(pos, SeekOrigin.Begin);
			return 0;
		}

		static public MemoryStream SerializeProtobuf<T>(int seq, int retry, int security, T msg)
		{
			var proto = msg as Google.Protobuf.IMessage;

			//var stream = new MemoryStream(4096);
			MemoryStream stream = Engine.Framework.Api.RmsMgr.GetStream("Client.SerializeProtobuf", 4096);
			BinaryWriter bw = new BinaryWriter(stream);
			bw.Write((int)0);
			bw.Write(Engine.Framework.Id<T>.Value);
			bw.Write(seq);
			bw.Write(retry);
			bw.Write(security);

			using (var co = new Google.Protobuf.CodedOutputStream(stream, true))
			{
				proto.WriteTo(co);
			}
			bw.Seek(0, SeekOrigin.Begin);
			bw.Write((int)stream.Length);
			bw.Seek(0, SeekOrigin.Begin);

			return stream;
		}
		
	}
}
