using System;
using System.Collections.Concurrent;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Net;
using System.Net.Sockets;
using System.Text;
using System.Threading.Tasks;

namespace Engine.Network
{
	public static class Api
	{
		public delegate global::Engine.Framework.Callback Bind(dynamic handler, global::Engine.Framework.INotifier notifier, int code, global::System.IO.Stream stream);

		public static Bind Binder = (dynamic handler, global::Engine.Framework.INotifier notifier, int code, global::System.IO.Stream stream) =>
		{
			Console.WriteLine("Did not set rpc binder. Are you missing? 'Engine.Network.Api.Binder = delegate'");
			return () => { };
		};

		static Dictionary<int, Socket> listeners = new Dictionary<int, Socket>();
		static Dictionary<int, ListenCallback> listenCallbacks = new Dictionary<int, ListenCallback>();
		public delegate void ListenCallback();
		
		public delegate void OnDisconnectCallback();
		static internal ConcurrentQueue<Engine.Network.Protocol.Tcp.AsyncDisconnectCallback> OnDisconnectCallbacks = new ConcurrentQueue<Protocol.Tcp.AsyncDisconnectCallback>();

		static internal Socket Acceptor(int port)
		{

			if (Engine.Network.Api.IsOpen == false) return null;
			Socket socket;
			if (listeners.TryGetValue(port, out socket) == true)
			{
				return socket;
			}

			socket = new Socket(AddressFamily.InterNetwork,
			  SocketType.Stream, ProtocolType.Tcp);

			//IPAddress hostIP = Dns.Resolve(IPAddress.Any.ToString()).AddressList[0];
			IPEndPoint ep = new IPEndPoint(IPAddress.Any, port);

			socket.Bind(ep);
			socket.Listen(1024);

			listeners.Add(port, socket);
			return socket;
		}

		static public void Listen(int port)
		{
			
			if (Engine.Network.Api.IsOpen == false) return;
			ListenCallback callback = null;
			if (listenCallbacks.TryGetValue(port, out callback) == true)
			{
				callback();
			}
		}
	
		private static bool isOpen = false;

		internal static bool IsOpen
		{
			get { return isOpen; }
		}

		static public void StartUp()
		{
			if (isOpen == true) { return; }
			MyLayer.Instance = new MyLayer();
			Framework.Api.AddLayer(MyLayer.Instance);
			isOpen = true;
			Console.WriteLine("Engine.Network.Api.StartUp");
		}
		static public void CleanUp()
		{
			isOpen = false;
		}

		static public bool IsListening { get; private set; }


		static public bool Listen(int port, ListenCallback heartbeat)
		{
			IsListening = true;

			return Listen(port, 128, heartbeat);

		}

		static public bool Listen(int port, int backlog, ListenCallback callback)
		{

			if (Engine.Network.Api.IsOpen == false) return false;

			listenCallbacks.Add(port, callback);

			for (int i = 0; i < backlog; ++i)
			{
				callback();
			}
			return true;

		}
		static public void UnListen(int port)
		{
			IsListening = false;

			Socket socket;
			if (listeners.TryGetValue(port, out socket))
			{
				socket.Close();
				listeners.Remove(port);
			}
		}

		class MyLayer : Engine.Framework.Layer
		{
			internal static MyLayer Instance = null;
			public override int OnUpdate(Engine.Framework.LayerUpdateTP tp)
			{
				return Api.Update();
			}
		}

		static public int Update()
		{

			int count = OnDisconnectCallbacks.Count;

			Engine.Network.Protocol.Tcp.AsyncDisconnectCallback callback;
			for (int i = 0; i < count; ++i)
			{

				if (OnDisconnectCallbacks.TryDequeue(out callback))
				{

					if (callback != null)
					{
						try
						{
							callback();
						}
						catch (Exception)
						{

						}
					}
				}

			}

			return OnDisconnectCallbacks.Count;

		}


		static public Google.Protobuf.ByteString ToByteStringWithCode<T>(this T msg) where T : Google.Protobuf.IMessage<T>
		{
			return ToByteString(Engine.Framework.Id<T>.Value, msg);
		}

		static public Google.Protobuf.ByteString ToByteString<T>(int code, T msg) where T : Google.Protobuf.IMessage
		{
			//var stream = new MemoryStream(4096);
			using (MemoryStream stream = Framework.Api.RmsMgr.GetStream("Network.Api.ToByteString", 4096))
			{
				BinaryWriter bw = new BinaryWriter(stream);
				bw.Write(code);

				using (var co = new Google.Protobuf.CodedOutputStream(stream, true))
				{
					msg.WriteTo(co);
				}

				bw.Seek(0, SeekOrigin.Begin);
				return Google.Protobuf.ByteString.FromStream(stream);
			}
		}

		static public MemoryStream ProtobufToMemoryStream<T>(int stub, int skeleton, T msg) where T : Google.Protobuf.IMessage
		{
			//var stream = new MemoryStream(4096);
			MemoryStream stream = Framework.Api.RmsMgr.GetStream("Network.Api.ToByteString", 4096);
			 
			BinaryWriter bw = new BinaryWriter(stream);
			bw.Write((int)0);
			bw.Write(Engine.Framework.Id<T>.Value);
			bw.Write(stub);
			bw.Write(skeleton);


			using (var co = new Google.Protobuf.CodedOutputStream(stream, true))
			{
				msg.WriteTo(co);
			}

			int len = (int)stream.Length;
			bw.Seek(0, SeekOrigin.Begin);
			bw.Write(len);
			bw.Seek(0, SeekOrigin.Begin);

			return stream;

		}

		

	}
}
