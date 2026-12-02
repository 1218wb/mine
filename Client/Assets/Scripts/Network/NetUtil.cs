#define USE_AUTORETRY

using UnityEngine;
using System.Collections;
using System.Text.RegularExpressions;
using Protocol;

public static class NetUtil
{
	static UiCtrl _waitingUi;
	static UiCtrl _connectingUi;
	static bool _isConnecting;
	static bool[] _isWaiting = new bool[2] { false, false };
	static bool _isIAPWaiting = false;
	static bool _waitingUiState;
	static bool _connectingUiState;

	static NetUtil()
	{
		GameEvents.onLanguageChanged += _OnLanguageChanged;
	}

	public static bool HandleEscapeKeyForWaitingUi()
	{
		if (_connectingUi != null && _connectingUi.gameObject.activeInHierarchy)
			if (_connectingUi.HandleEscapeKey())
				return true;

		if (_waitingUi != null && _waitingUi.gameObject.activeInHierarchy)
			return _waitingUi.HandleEscapeKey();

		return false;
	}

	public static void ShowWaitingUI(bool show, int channel = 0)
	{
		Debug.Log("ShowWaitingUI " + show);
		_isWaiting[channel] = show;

		bool atLeastOneWaiting = _isWaiting[0] || _isWaiting[1];

		if (_waitingUiState == atLeastOneWaiting)
			return;

		_waitingUiState = atLeastOneWaiting;

		if (_waitingUi == null && _waitingUiState)
		{
			GameObject go = FrUtil.InstantiatePrefab(ResourcesPath.GetUiPrefabPath(UiId.WaitingUi), GuiManager.Instance._systemUiSlot);
			_waitingUi = go.GetComponent<UiCtrl>();
		}

		if (_waitingUiState)
			NGUITools.SetActive(_waitingUi.gameObject, true);
		else if (_waitingUi != null)
			NGUITools.SetActive(_waitingUi.gameObject, false);
	}

	// LiveTitle씬에서 로비 진입시 번들사용 모드로 전환하기 위한 리소스 해제.
	public static void UnloadWaitingUIAndConnectingUi()
	{
		if (_waitingUi != null)
			_waitingUi.Close();
		if (_connectingUi != null)
			_connectingUi.Close();
		_waitingUi = null;
		_connectingUi = null;
	}

	public static void ShowConnectingUI(bool show)
	{
		_isConnecting = show;
		_InternalShowConnectingUI();


		//if(atLeastOneConnecting && (_isWaiting[0] || _isWaiting[1]))
		//	NGUITools.SetActive(_waitingUi.gameObject, false);
		//if (!atLeastOneConnecting && (_isWaiting[0] || _isWaiting[1]))
		//	NGUITools.SetActive(_waitingUi.gameObject, true);
	}
	
	// 인앱 구매창(native창)이 뜨는 동안 클릭을 막기위한 대기 창.
	// connectingUI를 같이 공유한다.
	public static void ShowIAPWaitingUI(bool show)
	{
		_isIAPWaiting = show;
		_InternalShowConnectingUI();
	}

	static void _InternalShowConnectingUI()
	{
		bool atLeastOneConnecting = _isConnecting || _isIAPWaiting;

		if (_connectingUiState == atLeastOneConnecting)
			return;

		_connectingUiState = atLeastOneConnecting;

		if (_connectingUi == null && _connectingUiState)
		{
			GameObject go = FrUtil.InstantiatePrefab(ResourcesPath.GetUiPrefabPath(UiId.ConnectingUi), GuiManager.Instance._systemUiSlot);
			_connectingUi = go.GetComponent<UiCtrl>();
		}

		if (_connectingUiState)
			NGUITools.SetActive(_connectingUi.gameObject, true);
		else if (_connectingUi != null)
			NGUITools.SetActive(_connectingUi.gameObject, false);
	}

	public static bool IsShowingConnectingUI()
	{
		if (_connectingUi == null || !_connectingUi.gameObject.activeInHierarchy)
			return false;
		return true;
	}

	//public static string GetFinalServerAddress()
	//{
	//	string customServerAdress = PlayerPrefs.GetString(@"customServerAdress", string.Empty);
	//	if (string.IsNullOrEmpty(customServerAdress))
	//		return ClientSettings.Instance.GetServerAddress();
	//	else
	//		return customServerAdress;
	//}

	static bool[] _needNetworksRetry = new bool[2];
	static bool _isShowingRetryMsgBox = false;

	static int[] _autoRetryCnts = new int[2] { 0, 0 };
	static float[] _autoRetryTimeoutSteps = new float[3] { 6, 6, 10 };

	static UiCtrl _retryMsgBox = null;
	static System.Action<bool>[] _onRetryMsgBoxReturn = new System.Action<bool>[2];

	public static void ShowRetryMsgBox(NetError netError, System.Action<bool> onMsgBoxReturn)
	{
		if (_isShowingRetryMsgBox)
			return;

		_needNetworksRetry[0] = true;
		_onRetryMsgBoxReturn[0] = onMsgBoxReturn;

		_isShowingRetryMsgBox = true;

		string title = (netError == null) ? null : I18N.Translate("NET_ERROR");
		string msg = null;
		bool showDetail = true;
		bool doAutoRetry = false;

		if (netError == null)
		{
			msg = I18N.Translate("NETWORK_UNSTABLE.") + @" " + I18N.Translate("RETRY");
			//--doAutoRetry = true;
		}
		else
		{
			string localizedMsg = I18N.Translate("ERROR_OCCURRED.");
			if (netError.code == ErrorCode.SessionExpired)
			{
				localizedMsg = I18N.Translate("CONNECTION_CLOSED.");
				showDetail = false;
			}
			
			if (//netError.code == ErrorCode.RetryRequest // ServerBusy상황. 적절한 표현방법이 아직 없어 네트웍 불안정 메시지로 일단 출력.
				netError.code == ErrorCode.Timeout
				|| netError.code == ErrorCode.NotConnect
				|| netError.code == ErrorCode.ClientInternalNetworkError)
			{
				localizedMsg = I18N.Translate("NETWORK_UNSTABLE.");
				showDetail = false;
				//--doAutoRetry = true;
			}
			string desc = string.Empty;

			if (!string.IsNullOrEmpty(netError.cmd) || !string.IsNullOrEmpty(netError.description))
				desc = string.Format(@"({0}{1})", (string.IsNullOrEmpty(netError.cmd) ? string.Empty : (netError.cmd + ", ")), Regex.Unescape(netError.description));


			if (netError.code == ErrorCode.None) // 에러코드가 없으면 Desc만 출력함
				msg = string.Format(localizedMsg + @" " + I18N.Translate("RETRY") + @"\n[4488cc] {0}[-]", desc);
			else if (showDetail)
				msg = string.Format(localizedMsg + @" " + I18N.Translate("RETRY") + @"\n[4488cc]code:{0} {1}[-]", netError.code, desc);
			else
				msg = string.Format(localizedMsg + @" " + I18N.Translate("RETRY") + @"\n[4488cc](code {0})[-]", Mathf.Abs((int)netError.code));
		}

		//msg = I18N.Translate("네트웍_연결_재시도");
		string[] btLabels = {
			I18N.Translate("RECONNECT"),
			I18N.Translate("EXIT_GAME"),
		};
		_retryMsgBox = GuiManager.Instance.ShowSystemMsgBox(title, msg, MsgBoxType.YesNo | MsgBoxType.IgnoreEscapeKey, btLabels);
		_retryMsgBox.SetResultCb(delegate (UiResult result)
		{
			_isShowingRetryMsgBox = false;
			_needNetworksRetry[0] = _needNetworksRetry[1] = false;
			bool doRetry = (result.btId == ButtonId.OK);
			if (_onRetryMsgBoxReturn[0] != null)
				_onRetryMsgBoxReturn[0](doRetry);
			if (_onRetryMsgBoxReturn[1] != null)
				_onRetryMsgBoxReturn[1](doRetry);
		});

		if (doAutoRetry && _autoRetryCnts[0] < _autoRetryTimeoutSteps.Length && !DeveloperConfig.Instance.network.bluntMode)
		{
#if USE_AUTORETRY
			int retryCnt = _autoRetryCnts[0];
			float timeout = _autoRetryTimeoutSteps[retryCnt];
			// 재시도 테스트인 경우 자꾸 뜨니, 편의상 시간을 줄어준다
			if (DeveloperConfig.Instance.network.ignoreFirstResp && retryCnt == 0)
				timeout = 0.1f;
			((MsgBoxUi)_retryMsgBox).SetAutoRetry(timeout);
			_autoRetryCnts[0]++;
#endif
		}
	}

	public static void ShowNetErrorMsgBox(int errorCode, string errorDesc, string stackInfo, CallbackType onOK = null)
	{
		string msg = NetUtil.TryLocalizeErrorCode((ErrorCode)errorCode);
		if (msg != null)
		{
			GuiManager.Instance.ShowMsgBox(null, msg, MsgBoxType.Ok).SetResultCb<UiResult>(uiResult =>
			{
				if (onOK != null)
					onOK();
			});
			return;
		}



		string title = errorCode < (int)ErrorCode.Fail ? I18N.Translate("ERROR") : I18N.Translate("SERVER_ERROR");
		//msg = errorCode < (int)ErrorCode.Fail ? I18N.Translate("ERROR_OCCURRED") : I18N.Translate("SERVER_ERROR_OCCURRED");
		//msg += string.Format(@" (CODE: {0})\n\n", errorCode);
		msg = ((Protocol.ErrorCode)errorCode).ToString() + "\n";
		//msg += string.Format(@"[88ffff]Cmd:[-] [88cccc]{0}[-]\n", netError.cmd);
		msg += string.Format(@"[88ffff]Desc:[-] [88cccc]{0}[-]\n", errorDesc);
		if(!string.IsNullOrEmpty(stackInfo))
			msg += string.Format(@"[88ffff]Desc:[-] [88cccc]{0}[-]\n", stackInfo);

		GuiManager.Instance.ShowSystemMsgBox(title, msg, MsgBoxType.Ok | MsgBoxType.LeftAlign).SetResultCb<UiResult>(delegate (UiResult uiResult)
		{
			if (onOK != null)
				onOK();
		});
	}
	public static void ShowNetErrorMsgBox(NetError netError, CallbackType onOK = null)
	{
		ShowNetErrorMsgBox((int)netError.code, netError.description, netError.stackInfo, onOK);
	}

	///// <summary>
	///// 서버로부터 받은 ErrorCode를 메시지 박스로 출력한다.
	///// </summary>
	///// <param name="errorCode"></param>
	///// <param name="onOK"></param>
	//public static void ShowErrorCodeMsgBox(Protocol.ErrorCode errorCode, CallbackType onOK = null)
	//{
	//	string msg = NetUtil.TryLocalizeErrorCode(errorCode);
	//	if (msg != null)
	//	{
	//		GuiManager.Instance.ShowMsgBox(null, msg, MsgBoxType.Ok).SetResultCb<UiResult>(uiResult =>
	//		{
	//			if (onOK != null)
	//				onOK();
	//		});
	//		return;
	//	}

	//	NetError error = new NetError();
	//	error.code = errorCode;
	//	error.description = errorCode.ToString();

	//	NetUtil.ShowNetErrorMsgBox(error, () =>
	//	{
	//		if (onOK != null)
	//			onOK();
	//	});
	//}

	public static bool IsShowingRetryMsgBox()
	{
		return _isShowingRetryMsgBox;
	}

	public static void CloseRetryMsgBox()
	{
		_needNetworksRetry[0] = false;
		_onRetryMsgBoxReturn[0] = null;

		// _needNetworksRetry 0 과 1이 모두 꺼져 있어야 MsgBox를 닫는다.
		if (_isShowingRetryMsgBox && _retryMsgBox != null && !_needNetworksRetry[0] && !_needNetworksRetry[1])
		{
			_retryMsgBox.Close(new UiResult(ButtonId.Close));
			_needNetworksRetry[0] = _needNetworksRetry[1] = false;
			_onRetryMsgBoxReturn[0] = _onRetryMsgBoxReturn[1] = null;
			_isShowingRetryMsgBox = false;
		}
	}

	public static void ResetAutoRetryCnts()
	{
		_autoRetryCnts[0] = _autoRetryCnts[1] = 0;
	}

	public static string StripUriScheme(string uri, out bool isSecureProtocol)
	{
		string[] schemes = new string[] { @"http://", @"https://", @"wss://" };

		isSecureProtocol = false;
		int foundIdx = -1;

		for (int i = 0; i < schemes.Length; i++)
		{
			if (uri.Contains(schemes[i]))
			{
				foundIdx = i;
			}
		}
		if (foundIdx != -1)
		{
			uri = uri.Substring(schemes[foundIdx].Length);
			int nPos = uri.LastIndexOf(@"/");
			if (nPos != -1)
				uri = uri.Substring(0, nPos);
			if (foundIdx > 0)
				isSecureProtocol = true;
		}
		return uri;
	}

	public static bool NetworkLoggingEnabled()
	{
		if (FrontInfo.ServiceStage < ServiceStages.Submission || FrApplication.BuildMode != BuildMode.Live/* || Application.isEditor*/)
			return true;
		return false;
	}

	static void _OnLanguageChanged()
	{
		if (_connectingUi != null)
			_connectingUi.GetComponentsInChildren<UILabel>().ForEach(label => label.ReTranslate());
	}
	
	//public static void WriteLog(string tag, string msg, string colorTag = null)
	//{
	//	FrUtil.SplitLog(msg, delegate(string msgSegment)
	//	{
	//		if (colorTag == null)
	//			FrDebug.Log(tag, msgSegment);
	//		else
	//			FrDebug.Log(tag, string.Format("<color={0}>{1}</color>", colorTag, msgSegment));
	//	});
	//}

	//public static void Warning(string tag, string msg, string colorTag = null)
	//{
	//	FrUtil.SplitLog(msg, delegate(string msgSegment)
	//	{
	//		if (colorTag == null)
	//			FrDebug.Warning(tag, msgSegment);
	//		else
	//			FrDebug.Warning(tag, string.Format("<color={0}>{1}</color>", colorTag, msgSegment));
	//	});
	//}

	//public static void Error(string tag, string msg, string colorTag = null)
	//{
	//	FrUtil.SplitLog(msg, delegate(string msgSegment)
	//	{
	//		if (colorTag == null)
	//			FrDebug.Error(tag, msgSegment);
	//		else
	//			FrDebug.Error(tag, string.Format("<color={0}>{1}</color>", colorTag, msgSegment));
	//	});
	//}



	static void _HandleErrorBoxClick(ServerErrorHandlingType errorHandlingType)
	{
		if (errorHandlingType == ServerErrorHandlingType.Quit)
			MainFrame.Instance.QuitApplication();
		else if (errorHandlingType == ServerErrorHandlingType.GoToTitle)
			MainFrame.Instance.MoveToTitleScene();
		//         else
		//             _ChangeState(STATE.READY);
	}

	// Error Message
	public static void ShowErrorMessage(NetError netError, ServerErrorHandlingType errorHandlingType)
	{
		ErrorCode code = netError.code;

		if (code == ErrorCode.InspectingServer)
		{
			string[] customBtLabels = new string[2];
			customBtLabels[0] = I18N.Translate(@"CLOSE"); // Ok 버튼
			customBtLabels[1] = I18N.Translate(@"카페_공지창_열기");   // Cancel 버튼

			GuiManager.Instance.ShowSystemMsgBox(I18N.Translate("ERROR"), I18N.Translate("SERVER_IS_UNDER_MAINTENANCE"), MsgBoxType.Bt1Bt2, customBtLabels).SetResultCb(delegate (UiResult uiResult)
			{
				MainFrame.Instance.QuitApplication();
			});
		}
		else if (code == ErrorCode.Accountkick || code == ErrorCode.IdBlocked || code == ErrorCode.CheckSumFailed)
		{
			string[] customLabels = new string[] { I18N.Translate("문의하기_버튼"), I18N.Translate("나가기") };

			string msgKey = @"게임_이용_제한";
			if (code == ErrorCode.Accountkick)
				msgKey = @"게임_이용_제한";
			else if (code == ErrorCode.IdBlocked)
				msgKey = @"오류_블럭된_계정";
			else if (code == ErrorCode.CheckSumFailed)
				msgKey = @"해킹된_설치_파일";

			GuiManager.Instance.ShowSystemMsgBox(I18N.Translate("ERROR"), I18N.Translate(msgKey), MsgBoxType.OkCancel, customLabels).SetResultCb(delegate (UiResult uiResult)
			{
				if (uiResult.btId == ButtonId.OK)
				{
					//--ILGLogic.ShowHelpPage();
				}
				else
				{
					MainFrame.Instance.QuitApplication();
				}
			});
		}
		else if (netError.code == ErrorCode.InvalidVersion)
		{
			bool isTitleScene = (SceneLoadingManager.GetLoadedSceneName() == SceneNames.Title);

			// 번들버전이 다른 경우 타이틀 화면에서는 [오류_버전_불일치](버전이 맞지 않습니다), 게임 내에서는 [오류_버전이_맞지_않음](데이터가 갱신되었습니다)로 구분해서 출력.
			string msg = I18N.Translate(isTitleScene ? "오류_버전_불일치" : "오류_버전이_맞지_않음");

			if (!isTitleScene)
				msg += @"\n" + I18N.Translate("타이틀_이동");

			GuiManager.Instance.ShowSystemMsgBox(I18N.Translate("ERROR"), msg, MsgBoxType.Ok).SetResultCb(delegate (UiResult uiResult)
			{
				//_ChangeState(STATE.NONE);

				/*--LiveTitleSceneMainUi mainUi = GuiManager.Instance.GetCurrMainUi() as LiveTitleSceneMainUi;
				if (mainUi != null)
					mainUi.ReInitialize();
				else
					ILGLogic.Logout();
				--*/
			});
		}
		else if (code == ErrorCode.LoggedInAnother)
		{
			/*--
			GuiManager.Instance.ShowSystemMsgBox(I18N.Translate("중복_로그인"), I18N.Translate("중복_로그아웃_알림"), MsgBoxType.Ok).SetResultCb(delegate (UiResult result)
			{
				if (errorHandlingType == ServerErrorHandlingType.Quit)
					MainFrame.Instance.QuitApplication();
				else //if (errorHandlingType == ServerErrorHandlingType.GoToTitle)
				{
					//#if GAMEVIL
					//								HiveLogic.HiveLogout();
					//#else
					//								else
					//									MainFrame.Instance.MoveToTitleScene();
					//#endif
					//_ChangeState(STATE.NONE);

					ILGLogic.Logout();
				}
			});
			--*/
		}
		else if (code == ErrorCode.NotUsed)
		{
			GuiManager.Instance.ShowSystemMsgBox(null, I18N.Translate("잠시_점검중입니다"), MsgBoxType.Ok).SetResultCb(delegate (UiResult result)
			{
				_HandleErrorBoxClick(errorHandlingType);
			});
		}
		else if (code == ErrorCode.PlayerNotFound)
		{
			GuiManager.Instance.ShowSystemMsgBox(null, I18N.Translate("플레이어를_찾을_수_없습니다"), MsgBoxType.Ok).SetResultCb(delegate (UiResult result)
			{
				_HandleErrorBoxClick(errorHandlingType);
			});
		}
		else
		{
			NetUtil.ShowNetErrorMsgBox(netError, delegate ()
			{
				_HandleErrorBoxClick(errorHandlingType);

				/*
                if (errorHandlingType == ServerErrorHandlingType.Default)
                {
                    if (_loginCb != null)
                        _loginCb(netError.code);
                }
                */
			});
		}
	}

	public static string TryLocalizeErrorCode(Protocol.ErrorCode errorCode)
	{
		switch (errorCode)
		{
			case ErrorCode.NotEnoughMoney:
				return I18N.Translate("NOT_ENOUGH_MONEY");
			case ErrorCode.ProtocolMismatch:
				return I18N.Translate("PROTOCOL_MISMATCH");
			case Protocol.ErrorCode.InvalidId:
				return I18N.Translate("INVALID_ID");
			case Protocol.ErrorCode.TimeExpired:
				return I18N.Translate("TIME_EXPIRED");
			case Protocol.ErrorCode.AlreadyAccepted:
				return I18N.Translate("ALREADY_ACCEPTED");
			case Protocol.ErrorCode.InspectingServer:
				return I18N.Translate("SERVICE_IS_UNDER_MAINTENANCE");
			case Protocol.ErrorCode.InvalidVersion:
				return I18N.Translate("INVALID_CLIENT_VERSION");
			case Protocol.ErrorCode.OtherPurchaseIsProgressing:
				return I18N.Translate("PURCHASE_ALREADY_PROGRESSING");
			case Protocol.ErrorCode.PurchaseNeedResolve:
				return I18N.Translate("PURCHASE_NEED_RESOLVE");
			case Protocol.ErrorCode.PurchaseIdNotFound:
				return I18N.Translate("PURCHASE_ID_NOT_FOUND");
			case Protocol.ErrorCode.PurchaseStateWrong:
				return I18N.Translate("PURCHASE_STATE_WRONG");
			case Protocol.ErrorCode.PurchaseVerificationFailed:
				return I18N.Translate("PURCHASE_VERIFICATION_FAILED");
			case Protocol.ErrorCode.PurchaseAlreadyRewarded:
				return I18N.Translate("PURCHASE_ALREADY_REWARDED");
			case Protocol.ErrorCode.RoomIsFull:
				return I18N.Translate("ROOM_IS_FULL");
			default:
				break;
		}
		return null;
	}

	public static string GetProtobufMsgTypeName<T>(T msg)
	{
		string typeName = msg.GetType().Name;
		int dot;
		string shortTypeName = (dot = typeName.LastIndexOf('.')) == -1 ? typeName : typeName.Substring(dot + 1);
		return shortTypeName;
	}
}
