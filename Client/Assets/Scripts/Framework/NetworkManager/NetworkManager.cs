using UnityEngine;
using System.IO;
using System.Net.Sockets;
using System.Net;
using System;

using System.Collections.Generic;
using System.Security.Cryptography;
using Protocol;
using Protocol.Entities;
using Google.Protobuf;
using Protocol.Actions;

public static class Extionsion
{
	public static void CopyTo(this Stream input, Stream output)
	{
		byte[] buffer = new byte[16 * 1024]; // Fairly arbitrary size
		int bytesRead;

		while ((bytesRead = input.Read(buffer, 0, buffer.Length)) > 0)
		{
			output.Write(buffer, 0, bytesRead);
		}
	}
}

/// <summary>
/// 네트웍이 끊어졌을 때 복구 모드
/// </summary>
public enum NetRecoverMode
{
	None, // Request 발생전엔 자동으로 연결하지 않음 (일반적인 경우)
	Immediate, // 바로 재연결 시도 (실시간으로 데이터를 주고 받아야 하는 상황. 레이드 or 연맹전)
}

public partial class NetworkManager : MonoBehaviour
{
	public bool GotPlayerStatus { get; set; }

	public PlayerStatus CreatePlayerStatus()
	{
		this.GotPlayerStatus = true;
		PlayerStatus playerStatus = new PlayerStatus();
		//playerStatus.Init();

		return playerStatus;
	}

	public static IPAddress Address { get; internal set; }
	public static NetworkManager Instance { get; set; }

	readonly static TimeSpan _requestTimeOut = TimeSpan.FromSeconds(8);

	public static TimeSpan RequestTimeOut
	{
		get
		{
			if (DeveloperConfig.Instance.network.overrideNetworkTimeout > 0)
				return TimeSpan.FromSeconds(DeveloperConfig.Instance.network.overrideNetworkTimeout);
			return _requestTimeOut;
		}
	}

	public DateTime LoginTime { get; private set; }

#if OLD_CODE // 이제 ClientSettings.prefab를 사용합니다. 커스텀 주소를 사용하려면 '개발자 서버 주소 목록'에 추가하여 사용하면 됩니다.
#if FR_LIVE_MODE
	public string ip = "103.87.116.199"; // IDC
#else
	//public string ip = "130.211.250.198";    
	//public string ip = "192.168.0.184";
	//public string ip = "130.211.250.198";    
	//public string ip = "192.168.0.184";
	//public string ip = "10.200.29.100";
	//public string ip = "130.211.250.198";    
	//public string ip = "192.168.0.184";
	//public string ip = "192.168.0.188";
	//public string ip = "103.87.116.199"; // SOH DEV(사내)
	//public string ip = "127.0.0.1";
	public string ip = "103.87.116.199"; // IDC
#endif
	public int port = 5883;
#endif

	NetRecoverMode _recoverMode = NetRecoverMode.None;

	/// <summary>
	/// 네트웍이 끊어졌을 때 복구 모드
	/// </summary>
	public NetRecoverMode RecoverMode
	{
		get { return _recoverMode; }
		set
		{
			if (_recoverMode == value)
				return;
			_recoverMode = value;
			FrDebug.Log("Network RecoverMode : " + _recoverMode);
		}
	}


	public void SetEncript(string key, string iv)
	{
		if (key == string.Empty)
		{
			_tcp.aesAlg = null;
		}
		else
		{
			_tcp.Key = Convert.FromBase64String(key);
			_tcp.IV = Convert.FromBase64String(iv);

			_tcp.aesAlg = Aes.Create();
			_tcp.aesAlg.Key = _tcp.Key;
			_tcp.aesAlg.IV = _tcp.IV;
		}

	}

	private void Establish()
	{
		_tcp.AuthComplete(_isFront);
	}

	Protocol.Actions.Login authmsg = null;

	public delegate void LoginCallback(Protocol.Actions.Login response);
	private LoginCallback _loginCallback = null;
	public CallbackType ReloginCallback { get; set; }
	public Action<Login> ReloginRequestCallback { get; set; }
	public Action<INetMessage> BeforeSendMessageCallback { get; set; }
	public void SetAuth(Protocol.Actions.Login login, LoginCallback callback)
	{
		authmsg = login;
		_loginCallback = callback;
		this.LoginTime = DateTime.Now;

		lock (_sendQueue)
		{
			foreach (var sendData in _sendQueue)
				sendData.State = SendData.States.None;
		}
	}

	static public MemoryStream ProtobufToMemoryStream<T>(int seq, bool isRetryMode, T msg) where T : Google.Protobuf.IMessage
	{
		return ProtobufToMemoryStream(seq, Engine.Framework.Id<T>.Value, isRetryMode, msg);
	}

	static public MemoryStream ProtobufToMemoryStream(int seq, int code, bool isRetryMode, Google.Protobuf.IMessage msg)
	{
		var stream = new MemoryStream(4096);
		BinaryWriter bw = new BinaryWriter(stream);
		bw.Write((int)0);
		bw.Write(code);
		bw.Write(seq);
		// retry
		int retryFlag = isRetryMode ? 1 : 0;
		bw.Write(retryFlag);
		// security code
		int secuCode = 0;
		bw.Write(secuCode);

		using (var co = new Google.Protobuf.CodedOutputStream(stream, true))
		{
			msg.WriteTo(co);
		}

		bw.Seek(0, SeekOrigin.Begin);
		bw.Write((int)stream.Length);
		bw.Seek(0, SeekOrigin.Begin);
		return stream;
	}

	private void Awake()
	{
		Instance = this;
		
		MainFrame.OnMainFrameFacilityCreated(MainFrameFacilityFlags.NetworkManager);

		this.LoginTime = new DateTime(0);

		// 천의 자리를 랜덤생성하여, 같은계정으로 재접속시 같은 ReqNo가 생산되는 확률을 줄인다.
		_seqGen = (int)(9999f * new System.Random().NextDouble()) * 1000;
	}

	public void Ready()
	{
		if (_tcp != null)
		{
			_tcp.Ready();

			if (_isFront)
				Establish();

			NetUtil.ShowConnectingUI(false);

			lastPacketSentTime = DateTime.Now;

			if (_onConnected != null)
				_onConnected(true);
		}
	}
	// Use this for initialization
	void Start()
	{

		Debug.Log("Start NetworkManager1");

		//Google.Protobuf.Reflection.FileDescriptor.ForceReflectionInitialization<Protocol.ErrorCode>();

		//CSharp.Api.HandlerInstance = new Handler();
		Protocol.Api.StartUp();
		//_handler.Init();
		
	}

	
	public class SendData
	{
		public int ApiId;
		public Google.Protobuf.IMessage protoMsg;
		public INetMessage NetMsg;
		public Engine.Framework.Callback Callback;

		public enum States
		{
			None, // 대기상태
			SentAndWait, // 서버로 보냈음. 응답을 기다리는 중.
			Acked, // 응답을 받음.
		}
		public States State;
		public int SeqNo;
		public int SentCnt; // 재시도시 2,3,..으로 증가
		public DateTime SentTime;

		public string jsonData; // 로깅용
		public string protocolName; // 로깅용

		public MemoryStream ToMemoryStream(bool retryMode)
		{
			return NetworkManager.ProtobufToMemoryStream(SeqNo, ApiId, retryMode, protoMsg);
		}
	}

	private List<SendData> _sendQueue = new List<SendData>();

	private int _seqGen = 1000;

	[Obsolete("use SendNetMsg() instead")]
	public void Send<T>(T msg, Engine.Framework.Callback callback = null) where T : Google.Protobuf.IMessage, new()
	{
		if (callback != null)
			NetUtil.ShowWaitingUI(true);

		NetMessage<T> netMsg = new NetMessage<T>(msg);
		Write(netMsg, callback);
	}

	public void SendNetMsg<T>(NetMessage<T> netMsg, Engine.Framework.Callback callback = null) where T : Google.Protobuf.IMessage, new()
	{
		if (callback != null && !netMsg.SupressWaitingCursor && !netMsg.NoResponse)
			NetUtil.ShowWaitingUI(true);

		lastPacketSentTime = DateTime.Now;

		Write(netMsg, callback);
	}

	public int GetNextSeqNo()
	{
		lock (this)
		{
			return ++_seqGen;
		}
	}

	protected void Write<T>(NetMessage<T> netMsg, Engine.Framework.Callback callback = null) where T : Google.Protobuf.IMessage, new()
	{
		if (BeforeSendMessageCallback != null)
			BeforeSendMessageCallback(netMsg);

		SendData sendData = new SendData()
		{
			//State = SendData.States.None,
			SeqNo = GetNextSeqNo(),
			ApiId = Engine.Framework.Id<T>.Value,
			protoMsg = netMsg.msg,
			NetMsg = netMsg,
			Callback = callback
		};

		if (FrontInfo.loggingAllowed)
		{
//#if UNITY_EDITOR || MONO_BACKEND // APK에서 에러(protobufJsonFormatter reflection)발생하므로 임시로 에디터에서만 로깅
			sendData.jsonData = FrUtil.ProtoMsgToJson(netMsg.msg);
			sendData.protocolName = netMsg.msg.GetType().Name;
			_SendLog(sendData);
			//_SendLog(sendData.SeqNo, sendData.protoMsg, sendData.SentCnt);
//#endif
		}

		lock (_sendQueue)
		{
			_sendQueue.Add(sendData);
		}

		// 튜토리얼 저장 시도
		//--TutorialManager.Instance.TrySendSaveTutorial(netMsg.msg.GetType().FullName, _seqGen);
	}

	Tcp _tcp = null;

	bool _isDoingEstablishProcess = false;
	public bool IsDoingEstablishProcess
	{
		get { return _isDoingEstablishProcess; }
		set
		{
			if (_isDoingEstablishProcess == value)
				return;
			_isDoingEstablishProcess = value;
			Debug.Log("<color=yellow>isDoingEstablishProcess : " + value + "</color>");
		}
	}

	public BoolCallbackType _onConnected { get; private set; }

	int _connectionTryingCount = 0;

	//public void SafeCallback_OnConnected(bool success)
	//{
	//	if (_onConnected != null)
	//	{
	//		// 콜백 핸들러내에서 콜백이 다시 지정될 수 있으므로 혼란 방지위해 null지정 후 호출.
	//		BoolCallbackType cb = _onConnected;
	//		_onConnected = null;
	//		cb(success);
	//	}
	//}

	public Tcp.States CurrentState
	{
		get
		{
			if (_tcp != null) return _tcp.State;
			return Tcp.States.Close;
		}
	}

	public void Initialize()
	{
		this.GotPlayerStatus = false;
		this.ReloginCallback = null;

		Disconnect();

		lock (_sendQueue)
		{
			_sendQueue.Clear();
		}
		//--_gotPlayerStatus = false;
	}

	bool _isFront;
	string _connectingAddress;

	public void ConnectToFrontServer(string address, BoolCallbackType onConnected)
	{
		_isFront = true;
		_connectingAddress = address;
		_connectionTryingCount++;

		ResetSendDataStates();

		string ipOrDomain = "N/A";
		int port;

		string[] ipAndPort = address.Split(new char[] { ':' });
		try
		{
			ipOrDomain = ipAndPort[0];
			port = int.Parse(ipAndPort[1]);
		}
		catch (Exception)
		{
			FrDebug.Log(LogTags.Net, "Invalid Server Address Format: " + address);
			throw;
		}
		Connect(ipOrDomain, port, (success) =>
		{
			NetUtil.ShowConnectingUI(false);

			if (success)
			{
				_connectionTryingCount = 0;

				if (onConnected != null)
				{
					_onConnected = null;
					onConnected(true);
				}
				return;
			}

			NetUtil.ShowRetryMsgBox(new NetError() { code = ErrorCode.NotConnect }, (doRetry) =>
			{
				if (doRetry)
					ConnectToFrontServer(address, onConnected);
				else
				{
					//if (onConnected != null)
					//	onConnected(false);
					if(MainFrame.Instance)
						MainFrame.Instance.QuitApplication();
				}
			});
		});
	}

	public void ConnectToGameServer(string address, BoolCallbackType onConnected)
	{
		_isFront = false;
		_connectingAddress = address;
		_connectionTryingCount++;

		ResetSendDataStates();

		string ipOrDomain = "N/A";
		int port;

		string[] ipAndPort = _connectingAddress.Split(new char[] { ':' });

		if (ipAndPort.Length != 2)
		{
			ExceptionUtil.Throw("Invalid Server Address Format('ip:port').");
		}

		try
		{
			ipOrDomain = ipAndPort[0];
			port = int.Parse(ipAndPort[1]);
		}
		catch (Exception)
		{
			FrDebug.Log(LogTags.Net, "Invalid Server Address Format: " + FrontInfo.gameServerAddress);
			throw;
		}
		Connect(ipOrDomain, port, (success) =>
		{
			NetUtil.ShowConnectingUI(false);

			if (success)
			{
				_connectionTryingCount = 0;

				if (onConnected != null)
				{
					_onConnected = null;
					onConnected(true);
				}
				return;
			}

			NetUtil.ShowRetryMsgBox(new NetError() { code = ErrorCode.NotConnect }, (doRetry) =>
			{
				if (doRetry)
					ConnectToGameServer(_connectingAddress, onConnected);
				else
				{
					//if (onConnected != null)
					//	onConnected(false);
					MainFrame.Instance.QuitApplication();
				}
			});
		});
	}

	public void Connect(string ipOrDomain, int port, BoolCallbackType onConnected)
	{
		if (_tcp == null)
			_tcp = new Tcp();

		if (_tcp != null)
		{
			NetUtil.ShowConnectingUI(true);
			this.IsDoingEstablishProcess = true;
			_onConnected = onConnected;
			try
			{
				_tcp.ConnectWithDomain(ipOrDomain, port);
			}
			catch (Exception)
			{
				_onConnected = null;
				onConnected(false);
			}
			
		}
		else
		{
			onConnected(false);
		}
	}

	public bool HasSendData()
	{
		return _sendQueue.Count > 0;
	}

	public bool IsTcpEstablished()
	{
		return _tcp != null && _tcp.IsEstablished();
	}

	public void ResetSendDataStates()
	{
		NetUtil.ShowWaitingUI(false);

		lock (_sendQueue)
		{
			foreach (SendData sd in _sendQueue)
				sd.State = SendData.States.None;
		}
	}

	// 개발자용. 재연결 관련 테스트용.
	// Disconnect()로는 '모호하게 끊긴 통신'을 테스트하기 힘들 수 있다(Close신호가 전달되기 때문). 
	// SimulateDisconnect()는 실제 연결을 끊지 않고 송수신 데이터만 씹는다.
	public void SimulateDisconnect()
	{
		if(_tcp != null && _tcp.IsConnected())
		_tcp.DontSendRecvForTest = true;
	}

	public void Disconnect()
	{
		this.IsDoingEstablishProcess = false;
		ResetSendDataStates();

		this.LoginTime = new DateTime(0);

		if (_tcp != null && _tcp.IsConnected())
		{
			_tcp.Disconnect();
		}

		//if (_loginCallback != null)
		//{
		//	var cb = _loginCallback;
		//	_loginCallback = null;
		//	cb();
		//}
	}

	public void ReAuth(Protocol.Actions.Login login = null)
	{
		if (login != null)
			authmsg = login;

		authmsg.ProtoVer = Protocol.Api.ProtocolVersion;
		authmsg.EnterRoom = null;

		if (ReloginRequestCallback != null)
			ReloginRequestCallback(authmsg);

		_tcp.Auth(authmsg);
	}

	// 이 시간동안 게임패킷을 보내지 않는 경우 heartbeat패킷을 보내, 접속이 끊어지지 않도록 한다.
	int heartbeatSeconds = 0;
	DateTime lastPacketSentTime;

	public void SetHeartbeatSeconds(int sec)
	{
		heartbeatSeconds = sec;
	}

	public void SetKeepAliveSeconds(int sec)
	{
		Tcp.KeepAliveSecs = sec == 0 ? Tcp.KeepAliveSecsDefault : sec;
		

	}

	bool _keepAliveEnabled;

	public bool KeepAliveEnabled
	{
		get { return _keepAliveEnabled; }
		set
		{
			_keepAliveEnabled = value;
			// 기존 코드는 value 대신 MonoBehaviour.enabled를 보고 있어서 끌 때도 룸용 값이 적용됐다. value 기준으로 수정.
			// 참고: Tcp.SetKeepAlive()는 현재 실제 소켓 옵션을 적용하지 않는다(IOControl 주석 처리, 사유는 SetKeepAlive 주석 참고).
			if (_tcp != null)
				_tcp.SetKeepAlive(value ? Tcp.KeepAliveSecs : Tcp.KeepAliveSecsDefault);
		}
	}
	
	// Request 로깅
	public static void _SendLog<T>(int seqNo, T msg, int retryCnt) where T : Google.Protobuf.IMessage
	{
//#if UNITY_EDITOR || MONO_BACKEND // APK에서 Google.Protobuf.JsonFormatter Reflection에러나므로 임시 제외
		string retryMent = retryCnt == 0 ? string.Empty : string.Format("(RETRY:{0})", retryCnt);
		string bodyJson = FrUtil.ProtoMsgToJson(msg);

		FrDebug.Log(LogTags.Net, string.Format(" << {0} [{1}] {2} {3}", retryMent, seqNo, typeof(T).Name, bodyJson), LogColorTag.Navy);
//#endif

#if UNITY_EDITOR
		NetMsgRecordStorage.Instance.AddRecord(true, seqNo, string.Format("[{0}] {1} {2}", seqNo, retryMent, typeof(T).Name), bodyJson);
#endif
	}

	public static void _SendLog(SendData sendData)
	{
		string retryMent = sendData.SentCnt == 0 ? string.Empty : string.Format("(RETRY:{0})", sendData.SentCnt);

		FrDebug.Log(LogTags.Net, string.Format(" << {0} [{1}] {2} {3}", retryMent, sendData.SeqNo, sendData.protocolName, sendData.jsonData), LogColorTag.Navy);

#if UNITY_EDITOR
		NetMsgRecordStorage.Instance.AddRecord(true, sendData.SeqNo, string.Format("[{0}] {1} {2}", sendData.SeqNo, retryMent, sendData.protocolName), sendData.jsonData);
#endif
	}

	public static void _RecvLog<T>(T msg, int seqNo = -1, bool ignored = false) where T : Google.Protobuf.IMessage
	{
//#if UNITY_EDITOR || MONO_BACKEND// 빌드에서 에러나므로 임시 제외
		string bodyJson = FrUtil.ProtoMsgToJson(msg);

		string shortTypeName = NetUtil.GetProtobufMsgTypeName(msg);

		FrDebug.Log(LogTags.Net, string.Format(" >> [{0}] {1} {2} {3}", seqNo, shortTypeName, ignored ? "(응답무시)" : string.Empty, bodyJson),
			shortTypeName == "Error" ? LogColorTag.Red : seqNo == -1 ? LogColorTag.Brown: LogColorTag.Blue);
//#endif

#if UNITY_EDITOR
		NetMsgRecordStorage.Instance.AddRecord(false, seqNo, string.Format("[{0}] {1} {2}", seqNo, shortTypeName, ignored ? "(응답무시)" : string.Empty), bodyJson);
#endif
	}
}
