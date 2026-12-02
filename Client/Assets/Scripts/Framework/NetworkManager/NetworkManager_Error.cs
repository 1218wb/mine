using UnityEngine;
using System.IO;
using System.Net.Sockets;
using System.Net;
using System;
using System.Collections.Generic;
using System.Security.Cryptography;
using System.IO.Compression;
public partial class NetworkManager
{

	public partial class Handler
	{
		public void OnMessage(Engine.Framework.INotifier notifier, Protocol.Sync.Error msg)
		{
			if (FrontInfo.loggingAllowed)
				NetworkManager._RecvLog(msg);

			NetUtil.ShowWaitingUI(false);
			NetUtil.ShowIAPWaitingUI(false);

			// 응답 대기중인 netMsg를 찾고, 그 SendData는 삭제한다.
			INetMessage waitingNetMsg = null;
			lock (NetworkManager.Instance._sendQueue)
			{
				for (int i = NetworkManager.Instance._sendQueue.Count - 1; i >= 0; i--)
				{
					var sendData = NetworkManager.Instance._sendQueue[i];
					if (sendData.State == SendData.States.SentAndWait)
					{
						waitingNetMsg = sendData.NetMsg;
						NetworkManager.Instance._sendQueue.RemoveAt(i);
					}
				}
			}
			
			// 공통 메쏘드에서 에러 처리 시도.
			if (_HandleGlobalError(msg) == NetResult.Handled)
			return;

			// 각 프로토콜 클래스에서 전역 에러 처리 시도.
			if (waitingNetMsg != null)
			{
				if (waitingNetMsg.HandleGlobalError(msg) == NetResult.Handled)
					return;
			}

			NetworkManager.ShowErrorMsgBox(msg.ErrorCode, msg.ErrorDesc);
		}

		NetResult _HandleGlobalError(Protocol.Sync.Error msg)
		{
			return NetResult.Default;
		}
	}

	public static void ShowErrorMsgBox(Protocol.ErrorCode errorCode, string errorDesc = null, string stackInfo = null, CallbackType cb = null)
	{
		NetError error = new NetError();
		error.code = errorCode;
		error.description = errorDesc;
		error.stackInfo = stackInfo;

		NetUtil.ShowNetErrorMsgBox(error, () =>
		{
			NetworkManager.Instance._sendQueue.Clear();
			Tcp.ClearResponseMessage();
			if (cb != null)
				cb();
		});
	}

	
}
