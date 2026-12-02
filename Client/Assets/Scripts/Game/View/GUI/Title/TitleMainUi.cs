using UnityEngine;
using System.Collections;
using Facebook.Unity;
using System.Collections.Generic;
using Game.Entity;

namespace Game.View.GUI
{
	public class TitleMainUi : UiCtrlT
	{
		public UILabel _buildInfo;
		public UIInput _devAccountName;
		public CustomServerAddressFrameUi _customServerAddressFrameUi;
		public GameObject _loginInterfaceRoot;
		public GameObject[] _developerObjects;
		public GameObject _guestLoginBt;

		//bool _waitingLoginAck = false;

		enum States
		{
			None,
			CheckVersion,
			TryingSocialInit,
			ReadyToLogin,
			TryingFbLogin,
			TryingGetFbProfile,
			TryingGameLogin,
			GameLoginDone,
		}
		States _state;
		string _gotFbUserName;
		bool _gotFbUserPicture;
		bool _gotFbUserPictureBig;

		void OnDevOptionChanged()
		{
			foreach (var obj in _developerObjects)
				obj.SetActiveEx(FrontInfo.DevOptionEnabled || Application.isEditor);
		}

		protected override void OnInit()
		{
			base.OnInit();

			InstantMsgUi.PlaySound = false;

			//string val = I18N.Translate("접속_시도_중");
			FrDebug.Log("TitleMainUi OnInit()");

			// 로비에서 Title로 넘어온 경우 BGM을 끈다.
			SoundManager.Instance.StopBgm();

			SoundManager.Instance.PlaySoundId(@"Launcher_Sound");

			_loginInterfaceRoot.SetActiveEx(false);

			if (FrApplication.IsMobileAndroid)
				_guestLoginBt.SetActiveEx(false);

			// 데모전투에서 돌아오는 경우를 고려
			FrontInfo.ClearOnlineMode();

			bool isCustomAddress = false;
			if (string.IsNullOrEmpty(FrontInfo.gameServerAddress))
			{
				FrontInfo.gameServerAddress = ClientSettings.Instance.GetBestDevGameServerUrl(out isCustomAddress);
			}
			_customServerAddressFrameUi.Setup(FrontInfo.gameServerAddress, isCustomAddress);

			OnDevOptionChanged();

			//MainframeUtil.SettingDevOption(FrontInfo.remotedClientType < ClientType.Submission);

			//#if UNITY_EDITOR
			_buildInfo.text = "V" + FrVersion.Current.ToString();
			//#else
			//		string serverAddr = ClientSettings.Instance.GetServerAddress();
			//		_buildInfo.text = I18N.Translate("버전_") + Application.version + @" (" + serverAddr + @")";
			//#endif

			if(Application.isEditor || FrontInfo.ServiceStage < ServiceStages.Submission) // Checkversion이후라고 가정
				_devAccountName.value = FrontInfo.DevAccountName;

			// 안드로이드 모바일에서 패치 다운로드 실행
			//#if UNITY_ANDROID && !UNITY_EDITOR
			//		GuiManager.Instance.ShowPopup(UiId.FilePatchPopupUi, null).SetResultCb(delegate(UiResult uiResult)
			//		{			
			//		});
			//#endif
			
		   _checkVersionOK = false;
			_allowAutoLogin = true;
			GameEvents.OnDevOptionChanged += OnDevOptionChanged;

			changeState(States.CheckVersion);
		}

		protected override void OnClose()
		{
			GameEvents.OnDevOptionChanged -= OnDevOptionChanged;
		}

		//public void Setup()
		//{
		//	_waitingLoginAck = false;
		//}
		void changeState(States newState)
		{
			if (_state == newState)
				return;

			switch (_state)
			{
				case States.ReadyToLogin:
					onStateExit_ReadyToLogin();
					break;
			}
			_state = newState;
			switch (_state)
			{
				case States.CheckVersion:
					onStateEnter_CheckVersion();
					break;
				case States.TryingSocialInit:
					onStateEnter_TrySocialInit();
					break;
				case States.ReadyToLogin:
					onStateEnter_ReadyToLogin();
					break;
				case States.TryingFbLogin:
					onStateEnter_TryingFbLogin();
					break;
				case States.TryingGetFbProfile:
					onStateEnter_TryingGetFbProfile();
					break;
				case States.TryingGameLogin:
					onStateEnter_TryingGameLogin();
					break;
			}
		}

		bool _checkVersionOK = false;
		bool _allowAutoLogin = false;

		void onStateEnter_CheckVersion()
		{
			NetworkManager.Instance.Initialize();

			if (DeveloperConfig.Instance.skipFrontServer)
			{
				changeState(States.ReadyToLogin);
				return;
			}

			_checkVersionOK = false;

			string frontAddress = ClientSettings.Instance.GetFrontServerUrl(FrApplication.BuildMode);
			NetworkManager.Instance.ConnectToFrontServer(frontAddress, (success) =>
			{
				if (success)
				{
					NetCheckVersion checkVersion = new NetCheckVersion(FrVersion.Current);
					checkVersion.Send(() =>
					{
						NetworkManager.Instance.Disconnect();

						FrontInfo.ServiceStage = (ServiceStages)checkVersion.msg.ServiceStage;
						FrontInfo.isWhite = checkVersion.msg.IsWhite;

						if (checkVersion.msg.ErrorCode == Protocol.ErrorCode.InvalidFrontSettings)
						{
							NetUtil.ShowErrorMessage(new NetError() { code = Protocol.ErrorCode.InspectingServer }, ServerErrorHandlingType.Quit);
						}
						else if (checkVersion.msg.ErrorCode == Protocol.ErrorCode.InvalidVersion)
						{
							NetUtil.ShowErrorMessage(new NetError() { code = Protocol.ErrorCode.InvalidVersion }, ServerErrorHandlingType.Quit);

							var msg = I18N.Translate("INVALID_CLIENT_VERSION");
							GuiManager.Instance.ShowSystemMsgBox(I18N.Translate("ERROR"), msg, MsgBoxType.Ok).SetResultCb(delegate (UiResult uiResult)
							{
								Application.OpenURL(checkVersion.msg.ClientUrl);
								MainFrame.Instance.QuitApplication();
							});
						}
						else if (checkVersion.msg.ErrorCode == Protocol.ErrorCode.InspectingServer)
						{
							var maint = checkVersion.msg.MaintenanceStatus;
							GuiManager.Instance.ShowPopup(UiId.MaintenanceMsgBoxUi,
								new MaintenanceMsgBoxUiParam(maint.BeginTime, maint.EndTime, maint.Msg)).SetResultCb(delegate (UiResult uiResult)
							{
								MainFrame.Instance.QuitApplication();
							});
						}
						else
						{
							_checkVersionOK = true;
							FrontInfo.gameServerAddress = checkVersion.msg.ServerAddress;
							_customServerAddressFrameUi.Setup(FrontInfo.gameServerAddress, false);
						}

						//if (Application.isEditor)
							changeState(States.ReadyToLogin);
						//else
						//	changeState(States.TryingFbInit);

					});
				}
				else
				{
					GuiManager.Instance.ShowSystemMsgBox("Cannot connect.");
				}

			});
		}

		enum SocialInitState
		{
			Wait,
			Failed,
			Success
		}
		SocialInitState _facebookInitState;
		SocialInitState _socialInitState;

		void onStateEnter_TrySocialInit()
		{
			_facebookInitState = FB.IsInitialized ? SocialInitState.Success : SocialInitState.Wait;
			_socialInitState = Social.localUser.authenticated ? SocialInitState.Success : SocialInitState.Wait;

			// 일단 페북은 무조건 Init시도.

			//if (_accountType == AccountTypes.Facebook)
			{
				if (FB.IsInitialized)
				{
					onFbInitResult();
				}
				else
				{
					NetUtil.ShowWaitingUI(true);

					InstantMsgUi.Show("TRY_FB_INIT", float.MaxValue, true);

					FB.Init(onFbInitResult, onFbHideUnity);

					FrDebug.Log("FB.Init() called with " + FB.AppId);
				}
			}

			if(_accountType == AccountTypes.Google)
			{
				if (Social.localUser.authenticated)
				{
					onSocialInitResult(true);
				}
				else
				{
					NetUtil.ShowWaitingUI(true);
					InstantMsgUi.Show("TRY_SOCIAL_INIT", float.MaxValue, true);

					Social.localUser.Authenticate(onSocialInitResult);
				}
			}
		}

		void onStateEnter_ReadyToLogin()
		{
			NetUtil.ShowConnectingUI(false);
			NetUtil.ShowWaitingUI(false);

			if(_checkVersionOK && _allowAutoLogin)
			{
				// 첫 진입시만 자동 로그인 시도 (두번째 진입시엔 오류 상황 등 이므로)
				_allowAutoLogin = false;

				if (DeviceConfig.Instance.AccountType == (int)AccountTypes.Google )
				{
					_isGoingAutoLogin = true;
					OnClickGoogleLogin();
					return;
				}
				if(DeviceConfig.Instance.AccountType == (int)AccountTypes.Facebook)
				{
					_isGoingAutoLogin = true;
					OnClickFacebookLogin();
					return;
				}
				// 테스트할 때만 활성화
				/*--if (DeviceConfig.Instance.AccountType == (int)AccountTypes.Dev)
				{
					_isGoingAutoLogin = true;
					OnClickDevLogin();
					return;
				}--*/
			}
			_loginInterfaceRoot.SetActiveEx(true);
		}

		void onStateExit_ReadyToLogin()
		{
			
		}

		void onStateEnter_TryingFbLogin()
		{
			_loginInterfaceRoot.SetActiveEx(false);

			//NetUtil.ShowWaitingUI(true);

			InstantMsgUi.Show("TRY_FB_LOGIN", float.MaxValue, true);

			_accountType = AccountTypes.Facebook;

			FBUtil.LogIn(onFbLoginResult);
		}

		void onStateEnter_TryingGetFbProfile()
		{
			if (_fbLoginResult.user_id != GeneralOption.Instance.LastFbUserId)
				GeneralOption.Instance.LastFbNickname = string.Empty;

			if (string.IsNullOrEmpty(GeneralOption.Instance.LastFbNickname))
			{
				NetUtil.ShowWaitingUI(true);
				InstantMsgUi.Show("TRY_FB_PROFILE", float.MaxValue, true);

				GeneralOption.Instance.LastFbNickname = string.Empty;

				FB.API("/me?fields=name,first_name,last_name", HttpMethod.GET, (result) =>
				{
					if (string.IsNullOrEmpty(result.Error) && !string.IsNullOrEmpty(result.RawResult))
					{
						FbGraphResult graphResult = FrUtil.JsonToObj<FbGraphResult>(result.RawResult);
						GeneralOption.Instance.LastFbUserId = _fbLoginResult.user_id;
						GeneralOption.Instance.LastFbNickname = graphResult.name.Length > 10 ? FrUtil.MakeShortNickname(graphResult.name, graphResult.first_name, graphResult.last_name) : graphResult.name;
						if (_gotFbUserPicture && _gotFbUserPictureBig)
						{
							NetUtil.ShowWaitingUI(false);
							InstantMsgUi.Hide();
							changeState(States.TryingGameLogin);
						}
					}
					else
					{
						InstantMsgUi.Show(I18N.Translate(LC.CANNOT_GET_FACEBOOK_PROFILE));
					}
				});
			}

			if (!_gotFbUserPicture)
			{
				NetUtil.ShowWaitingUI(true);
				InstantMsgUi.Show("TRY_FB_PROFILE", float.MaxValue, true);

				//FB.API($"/100035882269040/picture?width= 64&height=64", HttpMethod.GET, (result) =>
				FB.API($"/me/picture?width=64&height=64", HttpMethod.GET, (result) =>
				{
					if (string.IsNullOrEmpty(result.Error) && result.Texture != null)
					{
						result.Texture.mipMapBias = -1;
						_gotFbUserPicture = true;
						PortraitTextureCache.Instance.RegPortrait(long.Parse(_fbLoginResult.user_id), result.Texture, false);
						if(_gotFbUserPictureBig && !string.IsNullOrEmpty(GeneralOption.Instance.LastFbNickname))
						{
							NetUtil.ShowWaitingUI(false);
							InstantMsgUi.Hide();
							changeState(States.TryingGameLogin);
						}
					}
					else
					{
						InstantMsgUi.Show(I18N.Translate(LC.CANNOT_GET_FACEBOOK_PROFILE));
					}
				});
			}
			if (!_gotFbUserPictureBig)
			{
				NetUtil.ShowWaitingUI(true);
				InstantMsgUi.Show("TRY_FB_PROFILE", float.MaxValue, true);

				//FB.API($"/100035882269040/picture?width=170&height=170", HttpMethod.GET, (result) =>
				FB.API($"/me/picture?width=170&height=170", HttpMethod.GET, (result) =>
				{
					if (string.IsNullOrEmpty(result.Error) && result.Texture != null)
					{
						result.Texture.mipMapBias = -1;
						Debug.Log("Facebook picture big size:" + result.Texture.width);
						_gotFbUserPictureBig = true;
						PortraitTextureCache.Instance.RegPortrait(long.Parse(_fbLoginResult.user_id), result.Texture, true);
						if (_gotFbUserPicture && !string.IsNullOrEmpty(GeneralOption.Instance.LastFbNickname))
						{
							NetUtil.ShowWaitingUI(false);
							InstantMsgUi.Hide();
							changeState(States.TryingGameLogin);
						}
					}
					else
					{
						InstantMsgUi.Show(I18N.Translate(LC.CANNOT_GET_FACEBOOK_PROFILE));
					}
				});
			}

			if (!string.IsNullOrEmpty(GeneralOption.Instance.LastFbNickname) && _gotFbUserPictureBig && _gotFbUserPicture)
			{
				changeState(States.TryingGameLogin);
			}
		}

		void onStateEnter_TryingGameLogin()
		{
			if(_accountType == AccountTypes.Dev)
				_StartOnline(AccountTypes.Dev, _devAccountName.value);
			else if(_accountType == AccountTypes.Guest)
				_StartOnline(AccountTypes.Guest, FrApplication.GetDeviceId());
			else if (_accountType == AccountTypes.Google)
				_StartOnline(AccountTypes.Google, Social.localUser.id, Social.localUser.userName, null);
			else
				_StartOnline(AccountTypes.Facebook, _fbLoginResult.user_id, GeneralOption.Instance.LastFbNickname, _fbLoginResult.access_token);
		}

		void onFbInitResult()
		{
			FrDebug.Log("onFbInitResult()");

			_facebookInitState = FB.IsInitialized ? SocialInitState.Success : SocialInitState.Failed;

			if (_accountType == AccountTypes.Google && _socialInitState == SocialInitState.Wait)
				return;

			onUnifiedSocialInitResult();
			
		}

		void onSocialInitResult(bool success)
		{
			FrDebug.Log($"onSocialInitResult({success})");

			_socialInitState = success ? SocialInitState.Success : SocialInitState.Failed;

			if (_facebookInitState == SocialInitState.Wait)
				return;

			onUnifiedSocialInitResult();
		}

		bool _isGoingAutoLogin = false;

		void onUnifiedSocialInitResult()
		{
			InstantMsgUi.Hide();
			NetUtil.ShowWaitingUI(false);

			if (_accountType == AccountTypes.Facebook)
			{
				if (FB.IsInitialized)
					changeState(States.TryingFbLogin);
				else
				{
					if(_isGoingAutoLogin)
						_loginInterfaceRoot.SetActiveEx(true);
					changeState(States.None);
					MsgBoxUi.Show("Social Init Failed.");
				}
			}
			else if(_accountType == AccountTypes.Google)
			{
				// 이미 로그인이 끝났다.
				if (Social.localUser.authenticated)
				{
					if(Social.localUser.id != string.Empty)
						changeState(States.TryingGameLogin);
					else
					{
						if (_isGoingAutoLogin)
							_loginInterfaceRoot.SetActiveEx(true);
						changeState(States.None);
						MsgBoxUi.Show("Social Id Wrong.");
					}
				}
				else
				{
					if (_isGoingAutoLogin)
						_loginInterfaceRoot.SetActiveEx(true);

					changeState(States.None);
					MsgBoxUi.Show("Social Init Failed.");
				}
			}
			else
			{
				changeState(States.TryingGameLogin);
			}
		}

		void onFbHideUnity(bool isGameShown)
		{
			FrDebug.Log("onFbHideUnity() - Is game shown: " + isGameShown);
		}

		class FbLoginResult
		{
			public string user_id;
			public string access_token;
			public FbLoginResult() { user_id = null; access_token = null; }
		}
		FbLoginResult _fbLoginResult = null;

		class FbGraphResult
		{
			public string name;
			public string first_name;
			public string last_name;
			public FbGraphResult() { name = null; first_name = null; last_name = null; }
		}

		protected void onFbLoginResult(IResult result)
		{
			InstantMsgUi.Hide();

			if (result == null)
			{
				MsgBoxUi.Show("FB Login - Null Response");
				FrDebug.Log("onFbLoginResult() - Null Response");
				FB.LogOut();
				changeState(States.ReadyToLogin);
				return;
			}

			// Some platforms return the empty string instead of null.
			if (!string.IsNullOrEmpty(result.Error))
			{
				MsgBoxUi.Show("FB Login - " + result.Error);
				FrDebug.Log("onFbLoginResult() - Error: " + result.Error);
				FB.LogOut();
				changeState(States.ReadyToLogin);
				return;
			}
			else if (result.Cancelled)
			{
				MsgBoxUi.Show("FB Login - Cancelled. " + result.RawResult);
				FrDebug.Log("onFbLoginResult() - Cancelled: " + result.RawResult);
				FB.LogOut();
				changeState(States.ReadyToLogin);
				return;
			}
			else if (!string.IsNullOrEmpty(result.RawResult))
			{
				FrDebug.Log("onFbLoginResult() - Success: " + result.RawResult);
				_fbLoginResult = FrUtil.JsonToObj<FbLoginResult>(result.RawResult);
				changeState(States.TryingGetFbProfile);

			}
			else
			{
				MsgBoxUi.Show("FB Login - Empty Response.");
				FrDebug.Log("onFbLoginResult() - Empty Response.");
				FB.LogOut();
				changeState(States.ReadyToLogin);
			}
		}

		public void OnClickDevLogin()
		{
			_accountType = AccountTypes.Dev;

			//if(Application.isEditor)
				changeState(States.TryingSocialInit);
			//else
			//	changeState(States.TryingGameLogin);
			//--TutorialManager.Instance.Initialize(true);

			
		}

		public void OnClickFacebookLogin()
		{
			_accountType = AccountTypes.Facebook;

			//if (Application.isEditor)
				changeState(States.TryingSocialInit);
			//else
			//	changeState(States.TryingFbLogin);
		}

		public void OnClickGoogleLogin()
		{
			_accountType = AccountTypes.Google;

#if UNITY_ANDROID
			GooglePlayGames.PlayGamesPlatform.Activate();
#endif

			changeState(States.TryingSocialInit);
		}

		AccountTypes _accountType = AccountTypes.Guest;

		public void OnClickGuestLogin()
		{
			_accountType = AccountTypes.Guest;

			//if (Application.isEditor)
				changeState(States.TryingSocialInit);
			//else
			//	changeState(States.TryingGameLogin);
			
		}

		public void _StartOnline(AccountTypes accountType, string accountName, string nickname = null, string accessToken = null, CreateAccountOps createAccountOp = CreateAccountOps.None)
		{
			// online의 계정이름은 이곳에서 결정
			FrontInfo.SetAccountTypeAndName(accountType, accountName);

			// online 모드로 시작
			FrontInfo.ClearOnlineMode();
			FrontInfo.SetOnlineMode(true);
			//IContentsLockManager_.Instance.SetDemoBattleMode(true);

			FrDebug.Log("_StartOnline - MainFrame.Instance.CreateGameLogic");

			MainFrame.Instance.CreateGameLogic();

			FrDebug.Log("_StartOnline - OnSummitAccountName");

			OnSummitAccountName();

			FrDebug.Log("_StartOnline - StartLogin");

			//DeviceConfig.instance.idType = (int)AccountTypes.Dev;

			NetworkManager.Instance.Initialize();
			NetworkManager.Instance.ConnectToGameServer(FrontInfo.gameServerAddress, (success) =>
			{
				if (success)
				{
					NetLogin login = new NetLogin(accountType, FrontInfo.AccountName, nickname, accessToken);
					login.msg.CreateAccountOp = (int)createAccountOp;
					login.Send(() =>
					{
						if (login.msg.ErrorCode != Protocol.ErrorCode.None)
						{
							if (login.msg.ErrorCode == Protocol.ErrorCode.FbloginSelect)
							{
								string[] labels = new string[] { I18N.Translate(LC.INHERIT_GUEST), I18N.Translate(LC.REMOVE_GUEST) };
								MsgBoxUi.Show(null, I18N.Translate(LC.HOW_DEAL_GUEST_ACCOUNT), MsgBoxType.OkCancel, labels).SetResultCb<UiResult>(uiResult =>
								{
									if (uiResult.btId == ButtonId.OK)
									{
										_StartOnline(accountType, accountName, nickname, accessToken, CreateAccountOps.Translation);
									}
									else
									{
										_StartOnline(accountType, accountName, nickname, accessToken, CreateAccountOps.Overwrite);
									}
								});
								return;
							}
							if (login.msg.ErrorCode == Protocol.ErrorCode.GuestLoginNotAllowed)
							{
								MsgBoxUi.Show(null, I18N.Translate(LC.ONLY_FACEBOOK_LOGIN_ALLOWED), MsgBoxType.OkCancel).SetResultCb<UiResult>(uiResult =>
								{
									if (uiResult.btId == ButtonId.OK)
									{
										changeState(States.TryingFbLogin);
									}
									else
										MainFrame.Instance.QuitApplication();
								});

								return;
							}
							if (login.msg.ErrorCode == Protocol.ErrorCode.InspectingServer)
							{
								var maint = login.msg.MaintenanceStatus;
								GuiManager.Instance.ShowPopup(UiId.MaintenanceMsgBoxUi,
									new MaintenanceMsgBoxUiParam(maint.BeginTime, maint.EndTime, maint.Msg)).SetResultCb(delegate (UiResult uiResult)
									{
										MainFrame.Instance.QuitApplication();
									});
							}
							else
							{
								NetworkManager.ShowErrorMsgBox(login.msg.ErrorCode, login.msg.ErrorDesc, null, () =>
								{
									changeState(States.ReadyToLogin);
								});
							}
						}
						else
						{
							if (FrontInfo.ServiceStage != ServiceStages.Submission)
							{
								Dictionary<string, string> identityLink = new Dictionary<string, string>();
								identityLink.Add("UserID", login.msg.PlayerStatus.Uid.ToString());
								Kochava.Tracker.SetIdentityLink(identityLink);
							}
							EnterHome();
						}
					});
				}
			});
		}

		public void OnSummitAccountName()
		{
			//FrontInfo.accountName = _accountName.value;
		}

		void EnterHome()
		{
			Close();

			DeviceConfig.Instance.AccountType = (int)_accountType;
			if (_accountType == AccountTypes.Dev)
				DeviceConfig.Instance.DevAccountId = FrontInfo.DevAccountName;

			DeviceConfig.Save();

			InstantMsgUi.PlaySound = true;

			if (DeveloperConfig.Instance.dontUseSceneAsyncLoad)
				GuiManager.Instance.LoadMainUi(UiId.LobbyMainUi, null);
			else
				SceneLoadingManager.Instance.LoadScene(SceneNames.Lobby, null);
		}

	}

}