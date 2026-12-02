using System;
using System.Collections.Concurrent;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Text;
using System.Threading;
using System.Threading.Tasks;

namespace Engine.Network.Rpc
{
	public abstract class Stub : Engine.Framework.Task, Engine.Network.IRpc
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


			internal Stub stub;
			public int UID;

		}

		Protocol.Tcp tcp = null;
		bool _useTcpCompress;
		public string Ip { get; set; }
		public ushort Port { get; set; }
		public delegate void AsyncCallback<T>(T msg);
		private delegate void ResponseCallback(global::System.IO.Stream stream);

		public Stub(Engine.Framework.Layer layer, bool useTcpCompress=false) : base(layer)
		{
			_useTcpCompress = useTcpCompress;
		}

		private ConcurrentDictionary<int, ResponseCallback> waitResponse = new ConcurrentDictionary<int, ResponseCallback>();

		private int Sequence = 0;

		public void Health() { }
		public void OnHealth() { }




		public void Request<T, R>(T msg, Engine.Framework.Task task, AsyncCallback<R> callback)
			where T : Google.Protobuf.IMessage<T>
			where R : Google.Protobuf.IMessage<R>
		{
			int seq = Interlocked.Increment(ref Sequence);


			ResponseCallback responder = (cis) =>
			{
				var ret = ProtobufParser<R>.Parser.ParseFrom(cis);
				task.PostMessage(() => { callback(ret); });
			};

			waitResponse.TryAdd(seq, responder);
			var stream = Api.ProtobufToMemoryStream<T>(seq, 0, msg);
			{
				if (tcp.Write(stream) == false)
				{
					responder = null;
					waitResponse.TryRemove(seq, out responder);
					responder?.Invoke(new MemoryStream());
				}
			}

		}

		public void Request<T>(T msg, Engine.Framework.Task task, AsyncCallback<T> callback)
			where T : Google.Protobuf.IMessage<T>
		{
			int seq = Interlocked.Increment(ref Sequence);

			ResponseCallback responder = (cis) =>
			{
				var ret = ProtobufParser<T>.Parser.ParseFrom(cis);
				task.PostMessage(() => { callback(ret); });
			};

			waitResponse.TryAdd(seq, responder);
			var stream = Api.ProtobufToMemoryStream<T>(seq, 0, msg);
			{
				if (tcp.Write(stream) == false)
				{
					responder = null;
					waitResponse.TryRemove(seq, out responder);
					responder?.Invoke(new MemoryStream());
				}
			}

		}

		public void Request<T>(T msg, AsyncCallback<T> callback)
			where T : Google.Protobuf.IMessage<T>
		{
			int seq = Interlocked.Increment(ref Sequence);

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
			var stream = Api.ProtobufToMemoryStream<T>(seq, 0, msg);
			{
				if (tcp.Write(stream) == false)
				{
					responder = null;
					waitResponse.TryRemove(seq, out responder);
					responder?.Invoke(new MemoryStream());
				}
			}

		}
		public void Request<T, R>(T msg, AsyncCallback<R> callback)
			where T : Google.Protobuf.IMessage<T>
			where R : Google.Protobuf.IMessage<R>
		{

			int seq = Interlocked.Increment(ref Sequence);
			var stream = Api.ProtobufToMemoryStream<T>(seq, 0, msg);

			ResponseCallback responder = (cis) =>
			{

				if (cis != null)
				{
					var ret = ProtobufParser<R>.Parser.ParseFrom(cis);
					PostMessage(() => { callback(ret); });
				}
				else
				{
					PostMessage(() => { callback((default(R))); });
				}

			};

			waitResponse.TryAdd(seq, responder);
			if (tcp.Write(stream) == false)
			{
				responder = null;
				waitResponse.TryRemove(seq, out responder);
				responder?.Invoke(new MemoryStream());

			}
		}

		public void Write(MemoryStream stream)
		{
			tcp.Write(stream);
		}

		public void Notify<T>(T msg)
			where T : Google.Protobuf.IMessage<T>
		{
			if (tcp == null)
			{
				Console.WriteLine($"Rpc stub {this.GetType()} tcp == null!!");
				return;
			}
			var stream = Api.ProtobufToMemoryStream<T>(0, 0, msg);
			tcp.Write(stream);
		}

		protected virtual void onDisconnect()
		{

			Console.WriteLine($"Rpc stub {this.GetType()} Disconnected - {DateTime.UtcNow}");
			if (Engine.Network.Api.IsOpen == true)
			{
				Task.Run(() => {
					System.Threading.Thread.Sleep(10000);
					tcp = new Protocol.Tcp();
					tcp.OnRead = onRead;
					tcp.OnDisconnect = onDisconnect;
					tcp.OnConnect = onConnect;
					tcp.Connect(Ip, Port, _useTcpCompress);
				});
			}
			//tc.Connect()
		}

		public void Connect(string ip, ushort port)
		{
			if (tcp != null) { return; }
			Ip = ip;
			Port = port;
			tcp = new Protocol.Tcp();
			tcp.OnRead = onRead;
			tcp.OnDisconnect = onDisconnect;
			tcp.OnConnect = onConnect;
			tcp.Connect(ip, port, _useTcpCompress);
		}

		protected virtual void onConnect(bool ret)
		{
			if (ret == true)
			{
				Console.WriteLine($"Rpc stub {this.GetType()} Connected - {DateTime.UtcNow}");
			}
			else
			{
				Console.WriteLine($"Rpc stub {this.GetType()} Connect Fail");
			}
		}

		internal void Write(Engine.Framework.ISerializer notifier)
		{
			tcp.Write(notifier);
		}
		internal void Response<T>(int skeleton, T msg) where T : Google.Protobuf.IMessage
		{
			var stream = Api.ProtobufToMemoryStream<T>(0, skeleton, msg);
			tcp.Write(stream);
		}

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
				using (MemoryStream mem = new MemoryStream(array, pos + headerSize, len - headerSize, true, true))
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


	}
}
