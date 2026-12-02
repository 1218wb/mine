using System;
using System.Collections.Concurrent;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using System.Threading;
using System.Threading.Tasks;

namespace Engine.Network.Rpc
{
	public abstract class Skeleton : Engine.Framework.Task, Engine.Network.IRpc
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
					bw.Write(UID);
					bw.Write((int)0);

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
				skeleton.Write(serializer);

			}
			public void Notify<T>(T msg)
			{
				var serializer = new Serializer<T>();
				serializer.UID = 0;
				serializer.Message = msg;
				skeleton.Write(serializer);
			}


			internal Skeleton skeleton;
			public int UID;

		}


		Protocol.Tcp tcp = new Protocol.Tcp();
		public Skeleton(Engine.Framework.Layer layer) : base(layer)
		{
			tcp.OnAccept = onAccept;
			tcp.OnRead = onRead;
			tcp.OnDisconnect = onDisconnect;
		}

		public void Health() { }
		public void OnHealth() { }

		protected virtual void onAccept(bool ret)
		{
			if (ret == true)
			{
				Console.WriteLine($"Rpc skeleton {this.GetType()} Accepted - {DateTime.UtcNow}");
			}
			else
			{
				Console.WriteLine($"Rpc skeleton {this.GetType()} Accept Fail - {DateTime.UtcNow}");
			}
		}

		protected virtual void onDisconnect()
		{
			Console.WriteLine($"Rpc skeleton {this.GetType()} Disconnected - {DateTime.UtcNow}");
		}

		public void Listen(ushort port)
		{
			tcp = new Protocol.Tcp();
			tcp.OnAccept = onAccept;
			tcp.OnRead = onRead;
			tcp.OnDisconnect = onDisconnect;
			tcp.Accept(port);
		}

		internal void Write(Engine.Framework.ISerializer notifier)
		{
			tcp.Write(notifier);
		}

		public void Request<T, R>(T msg, Engine.Framework.Task task, AsyncCallback<R> callback)
			where T : Google.Protobuf.IMessage<T>
			where R : Google.Protobuf.IMessage<R>
		{
			int seq = Interlocked.Increment(ref Sequence);


			ResponseCallback responder = (cis) =>
			{
				var ret = Engine.Network.ProtobufParser<R>.Parser.ParseFrom(cis);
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
				var ret = Engine.Network.ProtobufParser<T>.Parser.ParseFrom(cis);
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

		internal void Response<T>(int stub, T msg) where T : Google.Protobuf.IMessage
		{
			var stream = Api.ProtobufToMemoryStream<T>(stub, 0, msg);
			{
				tcp.Write(stream);
			}
		}

		public void Write(MemoryStream stream)
		{
			tcp.Write(stream);
		}
		public void Notify<T>(T msg)
			where T : Google.Protobuf.IMessage
		{

			var stream = Api.ProtobufToMemoryStream<T>(0, 0, msg);
			{
				tcp.Write(stream);
			}
		}

		public void Request<T, R>(T msg, AsyncCallback<R> callback)
			where T : Google.Protobuf.IMessage<T>
			where R : Google.Protobuf.IMessage<R>
		{

			int seq = Interlocked.Increment(ref Sequence);

			ResponseCallback responder = (cis) =>
			{
				var ret = Engine.Network.ProtobufParser<R>.Parser.ParseFrom(cis);
				PostMessage(() => { callback(ret); });
			};

			waitResponse.TryAdd(seq, responder);
			var stream = Api.ProtobufToMemoryStream<T>(0, seq, msg);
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
				var ret = ProtobufParser<T>.Parser.ParseFrom(cis);
				PostMessage(() => { callback(ret); });
			};

			waitResponse.TryAdd(seq, responder);
			var stream = Api.ProtobufToMemoryStream<T>(0, seq, msg);
			{
				if (tcp.Write(stream) == false)
				{
					responder = null;
					waitResponse.TryRemove(seq, out responder);
					responder?.Invoke(new MemoryStream());
				}
			}
		}

		private int Sequence = 0;
		public delegate void AsyncCallback<T>(T msg);
		private delegate void ResponseCallback(global::System.IO.Stream stream);
		private ConcurrentDictionary<int, ResponseCallback> waitResponse = new ConcurrentDictionary<int, ResponseCallback>();
		private int onRead(MemoryStream stream)
		{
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
				int skeleton = BitConverter.ToInt32(array, pos + sizeof(int) + sizeof(int) + sizeof(int));
				const int headerSize = sizeof(int) + sizeof(int) + sizeof(int) + sizeof(int);

				using (MemoryStream msg = new MemoryStream(array, pos + headerSize, len - headerSize, true, true))
				{

					ResponseCallback callback = null;
					if (waitResponse.TryRemove(skeleton, out callback) == true)
					{
						//Console.WriteLine($"{this.GetType()} Response Recved  PID : {pid}");
						callback(msg);
					}
					else
					{
						var notifier = new Notifier();
						notifier.UID = stub;
						notifier.skeleton = this;
						//Console.WriteLine($"{this.GetType()} Request Recved  PID : {pid}");
						PostMessage(Api.Binder(this, notifier, pid, msg));
					}

				}


				pos += len;
			}

			stream.Seek(pos, SeekOrigin.Begin);
			return 0;
		}
	}
}
