using UnityEngine;
using Engine.Framework;
using Protocol;
using Game.View.GUI;
using System;

public partial class NetworkManager : MonoBehaviour
{
	public float PopMessageDelayTime { get; set; }

	void Update()
    {
		if (FrontInfo.onlineMode == OnlineMode.Offline)
			return;

		if(PopMessageDelayTime > 0)
		{
			PopMessageDelayTime -= Time.deltaTime;
			return;
		}

		if (_tcp == null)
			_tcp = new Tcp();
		
		Callback msgCb = Tcp.PopMessage();
        if (msgCb != null)
        {
			msgCb();
		}

		if (_tcp == null)
			return;

		_tcp.Update(UnityEngine.Time.unscaledDeltaTime);

		bool wasDoingEstablishProcess = this.IsDoingEstablishProcess; // 바로 다음 코드에서 Disconnect()시 false가 되므로 값을 복제해 둔다.

		// 연결중인데(_onConnected != null) 연결 실패가 발생하면 connected(false) 콜백 호출.
		// 이 상황을 디텍트 할 다른 아이디어가 아직 없어, _tcp의 State를 관찰해 검출한다.
		bool isEstablishingState = (_tcp.State == Tcp.States.Connecting || _tcp.State == Tcp.States.Connected || _tcp.State == Tcp.States.Ready || _tcp.State == Tcp.States.Auth);
		if (this.IsDoingEstablishProcess && !isEstablishingState)
		{
			NetUtil.ShowConnectingUI(false);
			Disconnect();
			if (_onConnected != null)
				_onConnected(false);
				
			_tcp = new Tcp();
		}

        if (_tcp.State == Tcp.States.Idle)
        {
			// 상황에 따라 재연결을 결정한다. (연결이 끊어졌다고 항상 바로 재연결하는 건 아니다)
			_TryRecoverConnection(wasDoingEstablishProcess);
			return;
		}

        if (_tcp.State == Tcp.States.Connecting)
        {
            return;
        }

        if (_tcp.State == Tcp.States.Ready && authmsg != null)
        {
			
			//CHECK: 경기 진행 프로토콜들은 재시도 하지 않는다.
			if (RoomMainUi.Instance)
			{
				lock (_sendQueue)
				{
					_sendQueue.Clear();
				}
			}

			authmsg.ProtoVer = Protocol.Api.ProtocolVersion;
			authmsg.EnterRoom = null;
			if (ReloginRequestCallback != null)
				ReloginRequestCallback(authmsg);

			_tcp.Auth(authmsg);
            return;
        }

        if (_tcp.State == Tcp.States.Auth)
        {
            return;
        }

        if (_tcp.State == Tcp.States.Close)
        {
            _tcp = null;
            return;
        }

        if (_tcp.State == Tcp.States.Establish)
        {
			// 타임아웃 여부
			SendData sentData = null;
			lock (_sendQueue)
			{
				sentData = _sendQueue.Find(sd => sd.State == SendData.States.SentAndWait);
			}
			if (sentData != null && sentData.SentTime + NetworkManager.RequestTimeOut < DeviceClock.Time && !DeveloperConfig.Instance.network.bluntMode)
			{
				Disconnect();
				return;
			}

			// 프로토콜 전송. 'SentAndWait' 프로토콜이 하나도 없는 경우에만 전송. 한번에 하나의 프로토콜만 보낸다.
			lock (_sendQueue)
			{
				if (_sendQueue.Count > 0 && _sendQueue[0].State == SendData.States.None)
				{
					SendData sendData = _sendQueue[0];

					// 재연결 후 재전송시는 WaitingUI가 꺼져 있으므로 다시 켜준다.
					if (sendData.Callback != null && !sendData.NetMsg.SupressWaitingCursor && !sendData.NetMsg.NoResponse)
						NetUtil.ShowWaitingUI(true);

					if (FrontInfo.loggingAllowed)
						if (sendData.SentCnt > 0)
							NetworkManager._SendLog(sendData);

					_tcp.Flush(_sendQueue, false);

					// 응답이 없는 패킷은 대기하지 않는다.
					if (_sendQueue[0].NetMsg.NoResponse)
						_sendQueue.RemoveAt(0);
				}
			}

			// heartbeat 보내기. 'heartbeatSeconds'동안 패킷을 보낸적이 없으면 서버에서 연결을 끊지 않도록 heartbeat를 보낸다.
			if (heartbeatSeconds > 0 && _sendQueue.Count == 0 && lastPacketSentTime < DateTime.Now - TimeSpan.FromSeconds(heartbeatSeconds))
			{
				Game.Entity.NetHeartbeat net = new Game.Entity.NetHeartbeat();
				net.Send(null);
			}

		}
	}

	// 네트웍이 끊어진 상황에 따라 재연결을 시도
	void _TryRecoverConnection(bool doNow)
	{
		// 이미 받은 패킷을 처리하고 있는 중이면 재연결은 미룬다.
		if (Tcp.IsPending())
			return;

		if (GuiManager.Instance.FindUi(UiId.MaintenanceMsgBoxUi) != null)
			return;

		if (NetUtil.IsShowingRetryMsgBox())
			return;

		bool doReconnect = false;

		// 즉시 복구모드일 때는 재연결!
		if (this.RecoverMode == NetRecoverMode.Immediate && !DeveloperConfig.Instance.network.bluntMode)
			doReconnect = true;

		// 요청이 대기중이면 재연결!
		if(_sendQueue.Count > 0)
			doReconnect = true;

		// '지금 연결'이 요구되면 재연결!
		if (doNow)
			doReconnect = true;
#if SUPRESS_RETRYMSGBOX_ON_RECONNECT
		if (doReconnect)
		{
			_tcp = new Tcp();
			ConnectToGameServer(this._onConnected);
		}
#endif
		
		if (doReconnect)
		{
			if (_connectionTryingCount == 0)
			{
				retryConnect();
			}
			else
			{
				NetUtil.ShowRetryMsgBox(new NetError() { code = ErrorCode.NotConnect }, (doRetry) =>
				{
					if (doRetry)
					{
						retryConnect();
					}
					else
					{
						MainFrame.Instance.QuitApplication();
					}
				});
			}
		}
	}

	void retryConnect()
	{
		_tcp = new Tcp();
		if (_isFront)
			ConnectToFrontServer(_connectingAddress, this._onConnected);
		else
			ConnectToGameServer(_connectingAddress, this._onConnected);
	}
}
