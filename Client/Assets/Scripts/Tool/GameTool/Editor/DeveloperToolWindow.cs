using UnityEngine;
using UnityEditor;
using System.Text;
using System;
using System.IO;
using Game.View.GUI;

public class DeveloperToolWindow : EditorWindow
{
	[MenuItem("Tools/Developer Tool")]
	static void StaticInit()
	{
		DeveloperToolWindow wnd = (DeveloperToolWindow)EditorWindow.GetWindow(typeof(DeveloperToolWindow));
		wnd.titleContent = new GUIContent("Developer Tool");
		wnd.Init();
		wnd.Show();
	}

	void Init()
	{

	}

	[ContextMenu("Do Something")]
	void Test()
	{
	}

	void OnEnable()
	{
		EditorApplication.update += UpdateInEditMode;
	}

	void OnDisable()
	{
		EditorApplication.update -= UpdateInEditMode;
	}

	int frameCnt = 0;
	void UpdateInEditMode()
	{
		if (_currTabIdx == 4) // timeTool은 실시간으로 UI를 갱신해 준다.
		{
			if ((frameCnt++ % 10) == 0)
				Repaint();
		}
	}

	Vector2[] _scrolls = new Vector2[5];

	int _currTabIdx = -1;
	int _showTimeTool = -1;
	static string[] _mainTabCaptions = new string[] { "일반", "전투", "시나리오", "로그", "테스트"};
	static string[] _helpUrls = new string[] {
		"https://docs.google.com/document",
        "https://docs.google.com/document",
        "https://docs.google.com/document",
        "https://docs.google.com/document",
        "https://docs.google.com/document"
    };
	//--PrefBool _forceTimeSync = new PrefBool("Editor.forceTimeSync", false);
	//--PrefBool _testIosBundle = new PrefBool("Editor.TestIosbundleDownload", false);
	PrefInt _appguardErrorTestVal = new PrefInt("Editor.appguardTestVal", 401);
	PrefString _overrideBundleVer = new PrefString("Editor.OverrideBundleVer");
	static Camera _camForScreenshot = null;
	static long _moneyMod = 0;

	void OnGUI()
	{
		if (_currTabIdx == -1)
			_currTabIdx = Mathf.Min(EditorPrefs.GetInt("DeveloperToolWindow.currTabIdx", 0), _mainTabCaptions.Length - 1);
		if (_showTimeTool == -1)
			_showTimeTool = EditorPrefs.GetBool("DeveloperToolWindow.showTimeTool", true) ? 1 : 0;

		if (_showTimeTool == 1 && EditorApplication.isPlaying)
		{
			_DrawTimeTool();
			GUILayout.Space(3);
			FrEditorUtil.FillRect(new Rect(0, 0, position.width, 1), new Color(1, 1, 1, 0.25f), true);
		}
		GUILayout.Space(3);

		_currTabIdx = GUILayout.SelectionGrid(_currTabIdx, _mainTabCaptions, _mainTabCaptions.Length);
		
		if (GUI.changed)
			EditorPrefs.SetInt("DeveloperToolWindow.currTabIdx", _currTabIdx);
		GUI.changed = false;

		FrEditorUtil.HelpButtonOnCurrLine(_helpUrls[_currTabIdx]);
		
		_scrolls[_currTabIdx] = GUILayout.BeginScrollView(_scrolls[_currTabIdx]);

		EditorGUIUtility.labelWidth = position.width / 2;

		switch (_currTabIdx)
		{
			case 0:
				_DrawGeneralTool();
				break;
			case 1:
				//_DrawBattleTool();
				break;
			case 2:
				//_DrawScenarioTool();
				break;
			case 3:
				//_DrawLogTool();
				break;
			case 4:
				_DrawTestTool();
				break;
			//case 4:
			//	_DrawLocalizeTool();
			//	break;
		}

		if (GUI.changed)
		{
			//FrDebug.Log("DeveloperConfig saved.");
			DeveloperConfig.Save();
		}

		GUILayout.EndScrollView();
	}

	
	void _DrawGeneralTool()
	{
		_showTimeTool = EditorGUILayout.Toggle("상단에 TimeTool 보이기", _showTimeTool == 1) ? 1 : 0;
		if (GUI.changed)
			EditorPrefs.SetBool("DeveloperToolWindow.showTimeTool", _showTimeTool == 1);
		GUI.changed = false;

		DeveloperConfig config = DeveloperConfig.Instance;
		GUILayoutOption checkBoxW = GUILayout.Width(EditorGUIUtility.labelWidth + 15); // 체크박스의 오른영역을 클릭하면 체크박스가 동작해버려 일부러 Width를 지정.

		bool modified = false;
		if (NGUIEditorTools.DrawHeader("프론트", true))
		{

			LangType currLang = DeviceConfig.Instance.Lang;
			LangType newLang = (LangType)EditorGUILayout.EnumPopup("현재 언어", currLang);
			if (newLang != currLang && I18N.CanLocalizable(newLang))
			{
				DeviceConfig.Instance.Lang = newLang;
				DeviceConfig.Save();
				I18N.ChangeLanguage(newLang);

				if (UIRoot.list.Count > 0)
				{
					UiCtrl[] uiCtrls = UIRoot.list[0].GetComponentsInChildren<UiCtrl>(true);
					for (int i = 0; i < uiCtrls.Length; i++)
						uiCtrls[i].Refresh();
				}
			}
			

			//// 클라 버전 출력 및 직접 지정 도구

				_DrawVersionEdit();
			
			DeveloperConfig.Instance.deviceIdOverride = EditorGUILayout.TextField("DeviceId직접정의", DeveloperConfig.Instance.deviceIdOverride);
			DeveloperConfig.Instance.skipFrontServer = EditorGUILayout.Toggle("프론트서버 무시", DeveloperConfig.Instance.skipFrontServer);
			/*--
			config.misc.enableBundleDownload = EditorGUILayout.Toggle("번들다운로드 테스트", config.misc.enableBundleDownload);
			_testIosBundle.value = EditorGUILayout.Toggle("IOSBundleDownloadTest on window", _testIosBundle.value);
			
			config.misc.forceRegion = EditorGUILayout.IntField("서버 리전 강제", config.misc.forceRegion);
			config.misc.loginId = EditorGUILayout.TextField("Login ID(비어있으면 PC이름이 사용됨)", config.misc.loginId);
			config.misc.forceServiceType = (ServiceType)EditorGUILayout.EnumPopup("서비스 타입 강제", config.misc.forceServiceType);
			string[] forceIntroCutSceneLables = { "기본", "항상 켬", "항상 끔" };
			//config.misc.forceIntroCutScene = EditorGUILayout.Popup("강제 인트로 컷씬", config.misc.forceIntroCutScene, forceIntroCutSceneLables);
			config.misc.forceDemoBattle = EditorGUILayout.Popup("데모전투 강제", config.misc.forceDemoBattle, forceIntroCutSceneLables);
            --*/

			if (GUI.changed)
				modified = true;
		}
		if (NGUIEditorTools.DrawHeader("네트웍", true))
		{
			config.network.bluntMode = EditorGUILayout.Toggle("블런트 모드", config.network.bluntMode);
			config.network.overrideNetworkTimeout = EditorGUILayout.FloatField("네트웍 타임아웃 강제", config.network.overrideNetworkTimeout);
			config.network.ignoreFirstResp = EditorGUILayout.Toggle("1회응답무시(재시도 테스트용)", config.network.ignoreFirstResp);
			config.network.forceNetError = EditorGUILayout.IntField("NetError 강제", config.network.forceNetError);
			config.network.forceNetErrorFilterCmd = EditorGUILayout.TextField("NetError발생cmd", config.network.forceNetErrorFilterCmd);
			if (GUILayout.Button("커넥션 끊음", GUILayout.Width(100)))
			{
				GUI.changed = false;
				if (NetworkManager.Instance != null)
					NetworkManager.Instance.Disconnect();
			}
			if (GUILayout.Button("커넥션 끊음2", GUILayout.Width(100)))
			{
				GUI.changed = false;
				if (NetworkManager.Instance != null)
					NetworkManager.Instance.SimulateDisconnect();
			}
			if (GUI.changed)
				modified = true;
		}
		if (NGUIEditorTools.DrawHeader("컨텐츠 치트", true))
		{
			bool ContentUnlockNew = EditorGUILayout.Toggle("컨텐츠 잠금해제", config.CotentUnlock, checkBoxW);
			if(config.CotentUnlock != ContentUnlockNew)
			{
				config.CotentUnlock = ContentUnlockNew;
				var mainUi = GuiManager.Instance?.GetCurrMainUi();
				if (mainUi)
				{
					mainUi.SetNeedRefresh();
					if (mainUi.enabled)
					{
						mainUi.enabled = false;
						mainUi.enabled = true;
					}
				}
			}
			config.Test.NoAutoHandCommit = EditorGUILayout.Toggle("타임아웃시 폴드(체크)액션 끄기", config.Test.NoAutoHandCommit);
			GUILayout.BeginHorizontal();
			if (GUILayout.Button("보유금액 변경", GUILayout.Width(100)))
			{
				GUI.changed = false;
				if (Application.isPlaying)
				{
					NetDeveloperCmd net = new NetDeveloperCmd("ModMoney", _moneyMod.ToString());
					net.Send(() =>
					{
					});
				}

			}
			_moneyMod = System.Math.Max(0, EditorGUILayout.LongField(_moneyMod));
			GUILayout.EndHorizontal();
			/*--
			config.misc.contentsUnlock = EditorGUILayout.Toggle("컨텐츠 잠금해제", config.misc.contentsUnlock, checkBoxW);
			config.misc.dungeonFree = EditorGUILayout.Toggle("던전 조건체크해제", config.misc.dungeonFree, checkBoxW);
			config.misc.tutorialSkipBt = EditorGUILayout.Toggle("튜토리얼스킵버튼 켬", config.misc.tutorialSkipBt, checkBoxW);
			config.misc.battleTreakAlways = EditorGUILayout.Toggle("항상 연속전투 가능", config.misc.battleTreakAlways, checkBoxW);
			config.misc.useFastVictory = EditorGUILayout.Toggle("준비창에FastVictory버튼", config.misc.useFastVictory);
			config.misc.unlimitSweepBattle = EditorGUILayout.Toggle("소탕 3성클리어 제한없음", config.misc.unlimitSweepBattle);
			config.misc.neverClientSideCheck = EditorGUILayout.Toggle("클라에서 비용체크 끔(서버검증용)", config.misc.neverClientSideCheck);
            --*/
			if (GUI.changed)
				modified = true;
		}
		if (NGUIEditorTools.DrawHeader("일반", true))
		{
			config.aiTest.randomSeed = EditorGUILayout.IntField("랜덤Seed고정", config.aiTest.randomSeed);
			config.dontUseSceneAsyncLoad = EditorGUILayout.Toggle("씬 비동기 로딩 사용안함", config.dontUseSceneAsyncLoad);
			if (GuiManager.Instance && GUILayout.Button("Y플립 토글", GUILayout.Width(100)))
			{
				GUI.changed = false;
				GuiManager.Instance.YFlip = !GuiManager.Instance.YFlip;
			}
			/*--
			config.codeTest = EditorGUILayout.TextField("테스트 코드 ID", config.codeTest);
			config.misc.disableAssert = EditorGUILayout.Toggle("Disable Assert", config.misc.disableAssert, checkBoxW);
			//config.misc.supressTutUpdate = EditorGUILayout.Toggle("TutorialMgr Update막음", config.misc.supressTutUpdate);
			//삭제?//config.render.useRealShadow = EditorGUILayout.Toggle("UseRealShadow", config.render.useRealShadow, checkBoxW);
			config.misc.skillupFree = EditorGUILayout.Toggle("skillupFree", config.misc.skillupFree, checkBoxW);
			config.misc.simpleUnitTest = EditorGUILayout.Toggle("SimpleUnitTest", config.misc.simpleUnitTest, checkBoxW);
			
			config.misc.idleTimeOnPathFailed = EditorGUILayout.FloatField("경로실패시 휴지시간", config.misc.idleTimeOnPathFailed);
			
			GUILayout.Space(5);
			
			
			//제거?//DeveloperConfig.showConsoleLog = EditorGUILayout.Toggle("콘솔로그 켬", DeveloperConfig.showConsoleLog);
			//제거?//DeveloperConfig.checkmemoryProfile = EditorGUILayout.Toggle("메모리프로파일 켬", DeveloperConfig.checkmemoryProfile);

			
			config.misc.dontUseActorPool = EditorGUILayout.Toggle("액터풀링 안함", config.misc.dontUseActorPool);
			config.misc.dontUseSkillSfxPool = EditorGUILayout.Toggle("스킬SFX풀링 안함", config.misc.dontUseSkillSfxPool);
			config.misc.simulateAppPauseOnEditor = EditorGUILayout.Toggle("Pause시 ApplicationPause호출", config.misc.simulateAppPauseOnEditor);
			_forceTimeSync.value = EditorGUILayout.Toggle("Resume시 항상 TimeSync호출", _forceTimeSync.value);
			EditorFrameRateType editorFrameRateNew = (EditorFrameRateType)EditorGUILayout.EnumPopup("프레임레이트", config.misc.editorFrameRate);
			if (config.misc.editorFrameRate != editorFrameRateNew)
			{
				config.misc.editorFrameRate = editorFrameRateNew;
				if (MainFrame.Instance != null)
					MainFrame.Instance.ApplyFrameRate();
			}
			config.misc.guildUsuspation = EditorGUILayout.Toggle("국왕찬탈기능 제한없음", config.misc.guildUsuspation);
			config.misc.drawBones = EditorGUILayout.Toggle("Draw Bones", config.misc.drawBones, checkBoxW);

			if (GUILayout.Button("파티에서 수호신 제거", GUILayout.Width(200)))
			{
				GUI.changed = false;
				foreach (Party party in PartyManager.Instance.GetPartyToList())
				{
					NetJoinParty2 net = new NetJoinParty2((CharacterPartyType)party.type, party.charNos, Invalid.no, party.leaderNo);
					net.DoRequest(delegate()
					{
					});
				}
			}
            --*/
			if (GUI.changed)
				modified = true;
		}
		
		GUILayout.Space(5);
		GUILayout.BeginHorizontal();
		bool testClicked = GUILayout.Button("AppguardErrorTest");
		_appguardErrorTestVal.value = EditorGUILayout.IntField(_appguardErrorTestVal.value);
		if(testClicked)
		{
			string msg = "{\"info\" : {\"type\" : 2,\"data\" : \"" + _appguardErrorTestVal.value + "\"}}";
			msg = Convert.ToBase64String(Encoding.UTF8.GetBytes(msg));
			GameObject go = GameObject.Find("FrAndroidPlugin");
			if (go)
				go.SendMessage("Callback", msg);
			else
				FrEditorUtil.MsgBox("FrAndroidPlugin 오브젝트가 존재하지 않습니다. 이 오브젝트를 활성화하기 위해서 CIShow 씬부터 시작하십시오");
		}

		GUILayout.EndHorizontal();

		GUILayout.BeginHorizontal();
		if (GUILayout.Button("캐쉬 데이터 삭제", GUILayout.Width(120)))
		{
			if (FrEditorUtil.MsgBox_OkCancel("저장된 Offline 플레이어 데이터, 테스트번들, 게임설정 파일들를 삭제합니다"))
			{
				EditorUtility.DisplayProgressBar("Wait..", "", 0.5f);
				FileManager.DeletePersistentDataPath();
				PlayerPrefs.DeleteAll();
				
				EditorUtility.ClearProgressBar();
			}
			GUI.changed = false;
		}
		if (GUILayout.Button("에셋번들 삭제", GUILayout.Width(100)))
		{
			if (FrEditorUtil.MsgBox_OkCancel("에셋번들을 삭제합니다."))
			{
				EditorUtility.DisplayProgressBar("Wait..", "", 0.5f);
				FileManager.DeleteAllFilesRecursively(FrApplication.safeDataPath + "/Assets");
				if(Directory.Exists(FrApplication.safeDataPath + "/Assets"))
					Directory.Delete(FrApplication.safeDataPath + "/Assets");
				if(File.Exists(FrApplication.safeDataPath + "/BundleMasterFileInfo.bundlelist"))
					File.Delete(FrApplication.safeDataPath + "/BundleMasterFileInfo.bundlelist");
				EditorUtility.ClearProgressBar();
			}
			GUI.changed = false;
		}
		if (GUILayout.Button("폴더 열기..", GUILayout.Width(80)))
		{
			GUI.changed = false;
			System.Diagnostics.Process.Start(FrApplication.safeDataPath);
		}
		GUILayout.EndHorizontal();

		GUILayout.BeginHorizontal();
		if (GUILayout.Button("스샷저장", GUILayout.Width(150)))
		{
			FrUtil.SaveScreenshot();
		}
		GUILayout.EndHorizontal();

		GUILayout.BeginHorizontal();

		// 카메라를 지정하여 직접 렌더링.
		// ScreenCapture.CaptureScreenshot()와 다르게 배경을 투명하게 찍을 수 있다는 장점(단 Camera의 FillColor의 알파값을 투명하게 해둬야 한다).
		if (GUILayout.Button("카메라 스샷저장", GUILayout.Width(150)))
		{
			string dir = Application.dataPath + "/../Screenshots";
			if (Directory.Exists(dir) == false)
				Directory.CreateDirectory(dir);
			string fileName = Path.GetFullPath(string.Format("{0}/FR_{1}.png", dir, System.DateTime.Now.ToString("yyyy-MM-dd_HH-mm-ss")));
			_RenderCamera(_camForScreenshot, fileName);
		}
		GUILayout.Label("Camera");
		_camForScreenshot = EditorGUILayout.ObjectField(_camForScreenshot, typeof(Camera), true) as Camera;
		GUILayout.EndHorizontal();
		if (modified)
			GUI.changed = true;
	}	
	
	void _DrawVersionEdit()
	{
		GUILayout.BeginHorizontal();
		GUILayout.Label("에디터용 클라버전: ");
		GUILayout.Label(FrVersion.Current.ToString() + " (" + _ToVersionTagString(FrVersion.Current) + ")");
		GUILayout.EndHorizontal();

		
		GUILayout.BeginHorizontal();
		
		int[] versionIntArray = Enum.GetValues(typeof(VersionTag)) as int[];
		int matchIdx = versionIntArray.FindIndex(v => v == DeveloperConfig.Instance.versionOverride);
		bool overridenVersionMatches = DeveloperConfig.Instance.versionOverride != 0 && (matchIdx != -1);
		matchIdx = Mathf.Clamp(matchIdx, 0, versionIntArray.Length - 1);
		VersionTag matchVersionId = (VersionTag)versionIntArray[matchIdx];

		GUI.color = overridenVersionMatches ? Color.white : Color.gray;
		GUILayout.Label(" 열거된 버전: ");
		VersionTag versionNew = (VersionTag)EditorGUILayout.EnumPopup(matchVersionId);
		GUI.color = Color.white;

		if (matchVersionId != versionNew)
			DeveloperConfig.Instance.versionOverride = (int)versionNew;

		GUILayout.FlexibleSpace();

		bool useVersionOverride = DeveloperConfig.Instance.versionOverride != 0 && !overridenVersionMatches;
		GUI.color = useVersionOverride ? Color.white : Color.gray;
		GUILayout.Label(" 직접정의: ");
		DeveloperConfig.Instance.versionOverride = EditorGUILayout.IntField(DeveloperConfig.Instance.versionOverride);
		GUI.color = Color.white;

		GUILayout.EndHorizontal();

		_overrideBundleVer.value = EditorGUILayout.TextField("번들ID 직접정의", _overrideBundleVer.value);
	}

	/*--
	void _DrawLogTool()
	{
		//GUILayoutOption checkBoxW = GUILayout.Width(EditorGUIUtility.labelWidth + 15); // 체크박스의 오른영역을 클릭하면 체크박스가 동작해버려 일부러 Width를 지정.
		DeveloperConfig config = DeveloperConfig.Instance;

		//bool useTLogNew = EditorGUILayout.Toggle("Use TLog", config.misc.useTLog, checkBoxW);
		//if (useTLogNew != config.misc.useTLog)
		//{
		//	config.misc.useTLog = useTLogNew;
		//	ConsoleLogger.useTLog = useTLogNew;
		//}

		bool useCustomLogTagFlagsNew = EditorGUILayout.Toggle("로그플래그 직접 세팅", config.misc.useCustomLogTagFlags);
		//FrLogTagFlags newCustomLogTagFlags = (FrLogTagFlags)EditorGUILayout.EnumMaskField("Custom Log Flag", config.misc.customLogTagFlags);

		FrLogTagFlags newCustomLogTagFlags = (FrLogTagFlags)_DrawEnumMaskAsButtonList("로그플래그", config.misc.customLogTagFlags);
		if (useCustomLogTagFlagsNew != config.misc.useCustomLogTagFlags || newCustomLogTagFlags != config.misc.customLogTagFlags)
		{
			config.misc.useCustomLogTagFlags = useCustomLogTagFlagsNew;
			config.misc.customLogTagFlags = newCustomLogTagFlags;

			if (config.misc.useCustomLogTagFlags)
				LogService.LogTagMask = (int)DeveloperConfig.Instance.misc.customLogTagFlags;
			else
				LogService.LogTagMask = (int)LogSettings.Instance._tagFlags;
		}
	}
    --*/

	T _DrawEnumMaskAsButtonList<T>(string label, T val) where T : struct, IConvertible
	{
		
		string[] enumNames = System.Enum.GetNames(val.GetType());
		int enumLength = enumNames.Length;
		int intVal = (int)(object)val;

		GUILayout.BeginHorizontal();
		GUILayout.BeginVertical(GUILayout.Width(100));
		GUILayout.Label(label);
		GUILayout.EndVertical();
		GUILayout.BeginVertical();
		for (int i = 0; i < enumLength; i++)
		{
			int flag = 1 << i;
			bool hasBit = (intVal & flag) != 0;

			hasBit = EditorGUILayout.Toggle(enumNames[i], hasBit);
			if (hasBit)
				intVal |= flag;
			else
				intVal &= ~flag;
		}
		GUILayout.EndVertical();
		GUILayout.EndHorizontal();
		return (T)System.Enum.ToObject(typeof(T), intVal);
	}

	void _DrawLocalizeTool()
	{
		EditorGUILayout.EnumPopup("현재 언어", I18N.CurrentLang);
		if (GUILayout.Button("Kor")) { I18N.ChangeLanguage(LangType.KOR); }
		if (GUILayout.Button("Eng")) { I18N.ChangeLanguage(LangType.ENG); }
		if (GUILayout.Button("Jpn")) { I18N.ChangeLanguage(LangType.JPN); }
	}

	string[] factors = new string[] { "0.1", "0.2", "0.5", "1", "2", "5", "10", "50" };
	void _DrawTimeTool()
	{
		EditorGUIUtility.labelWidth = 120;

		TimeSystem timeSystem = TimeSystem.Instance;
		if (timeSystem == null)
		{
			//EditorGUILayout.LabelField("실행모드가 아닙니다");
			return;
		}

		GUILayout.BeginHorizontal();
		GUILayout.Label("Time Scale");
		timeSystem._globalTimeScale = EditorGUILayout.Slider(timeSystem._globalTimeScale, 0, 10);
		GUILayout.EndHorizontal();
		//float[] factors = new float[] { 0.1f, 0.2f, 0.5f, 1f, 2f, 5f, 10f, 50f };

		int select = GUILayout.SelectionGrid(-1, factors, 8, EditorStyles.miniButton);
		if (select >= 0)
		{
			float mag = float.Parse(factors[select]);
			timeSystem._globalTimeScale = mag;
		}

		//EditorGUILayout.LabelField("Instant Time Scale : " + timeSystem._instantTimeScale);

		if (GUI.changed)
		{
			PlayerPrefs.SetFloat("TimeTool.timeScale", timeSystem._globalTimeScale);
		}
		GUI.changed = false;
	}
    
	void _DrawTestTool()
	{
		EditorGUIUtility.labelWidth = 200;
		EditorGUILayout.HelpBox("아래 설정들은 인스턴트한 테스트를 위한 것입니다. 수시로 바뀔 수 있음", MessageType.Warning);

		DeveloperConfig config = DeveloperConfig.Instance;
		if (GUILayout.Button("랭킹을 더미로 채우기", GUILayout.Width(200)))
			GameObject.FindFirstObjectByType<RankingBoardUi>().Test_FillDummyPlayers();

		
		if (GUILayout.Button("Show LevelUp", GUILayout.Width(200)))
			GameEvents.OnLevelModified();
		if (GUILayout.Button("랭킹업 테스트", GUILayout.Width(200)))
			GameObject.FindFirstObjectByType<RankingBoardUi>().Test_RankingElevationTween();

		GUILayout.Space(10);
		if (GUILayout.Button("Refresh scrollview", GUILayout.Width(200)))
			GameObject.FindFirstObjectByType<RankingBoardUi>().RefreshScrollViewKeepingPos();
		GUILayout.Space(10);
		if (GUILayout.Button("Hide ActionBt", GUILayout.Width(200)))
			((RoomMainUi)GuiManager.Instance.FindUi(UiId.RoomMainUi)).setActionButtonState(RoomMainUi.ActionMenuState.None);
		if (GUILayout.Button("Show ActionBt", GUILayout.Width(200)))
			((RoomMainUi)GuiManager.Instance.FindUi(UiId.RoomMainUi)).setActionButtonState(RoomMainUi.ActionMenuState.ActionActive);
		if (GUILayout.Button("Show ReserveBt", GUILayout.Width(200)))
			((RoomMainUi)GuiManager.Instance.FindUi(UiId.RoomMainUi)).setActionButtonState(RoomMainUi.ActionMenuState.ReserveActive);
		GUILayout.Space(10);
		if (GUILayout.Button("Achivement 1", GUILayout.Width(200)))
			Tracking.OnAchievement("1", 1000);
		if (GUILayout.Button("Achivement 2", GUILayout.Width(200)))
			Tracking.OnAchievement("2", 2000);
		if (GUILayout.Button("Achivement 3", GUILayout.Width(200)))
			Tracking.OnAchievement("3", 3000);
		if (GUILayout.Button("Achivement 4", GUILayout.Width(200)))
			Tracking.OnAchievement("4", 4000);
		if (GUILayout.Button("Achivement 5", GUILayout.Width(200)))
			Tracking.OnAchievement("5", 5000);
		if (GUILayout.Button("level up", GUILayout.Width(200)))
			Tracking.OnLevelUp();

		//if (GUILayout.Button("Test", GUILayout.Width(200)))
		//	GameObject.Find("LobbyMainUi").GetComponent<RankingBoardUi>().RefreshScrollViewKeepingPos();
		/**
		TestToolOptions.synergyPowerOff = EditorGUILayout.Toggle("지원군에 의한 전투력 계산 끄기", TestToolOptions.synergyPowerOff);
		TestToolOptions.allAllySkillUseTeleportBehind = EditorGUILayout.Toggle("항상 아군 액티브스킬시 '뒤로 순간이동'", TestToolOptions.allAllySkillUseTeleportBehind);
		TestToolOptions.alwaysBackattackDmg = EditorGUILayout.Toggle("항상 백어택 판정 텍스트 보이기", TestToolOptions.alwaysBackattackDmg);
		TestToolOptions.exclusiveGearSkillItemId = EditorGUILayout.IntField("전용장비GearItemID", TestToolOptions.exclusiveGearSkillItemId);
		if (GUILayout.Button("Send Ping", GUILayout.Width(200)))
		{
			NetPing net = new NetPing();
			net.DoRequest(() =>
			{
			});
		}
		if (GUILayout.Button("Send BundleComplete", GUILayout.Width(200)))
		{
			NetProtocolGenericHTTP<CompleteBundleParam, DefaultResult> net = new NetProtocolGenericHTTP<CompleteBundleParam, DefaultResult>(RestUri2.CompleteBundle, NET_METHOD.HTTP_POST);
			net.param.hiveDeviceId = HiveLogic.did;
			net.param.accountId = HiveLogic.vid;
			net.param.osType = FrApplication.GetOsType();
			net.param.marketType = (int)FrApplication.marketType;

			net.url = FrontInfo.gameServerAddress + RestUri2.CompleteBundle;
			FrDebug.Log("CompleteBundle Send.");
			net.DoRequest(delegate ()
			{
			});
		}
		**/
	}
    
	bool _BeginHeader(string headerName)
	{
		return NGUIEditorTools.DrawHeader(headerName);
	}
	void _EndHeader()
	{
		if (GUI.changed)
			DeveloperConfig.Save();
	}

	string _ToVersionTagString(int version)
	{
		int[] versionIntArray = Enum.GetValues(typeof(VersionTag)) as int[];
		int matchIdx = versionIntArray.IndexOf(version);
		if (matchIdx == -1)
			return "NoTag";
		return ((VersionTag)version).ToString();
	}

	static Texture2D _CaptureCameraWithRenderTarget(Camera camera)
	{
		int resWidth = camera.pixelWidth;
		int resHeight = camera.pixelHeight;
		RenderTexture rt = new RenderTexture(resWidth, resHeight, 32);
		camera.targetTexture = rt;
		Texture2D screenShot = new Texture2D(resWidth, resHeight, TextureFormat.ARGB32, false);
		camera.Render();
		RenderTexture.active = rt;
		screenShot.ReadPixels(new Rect(0, 0, resWidth, resHeight), 0, 0);
		screenShot.Apply();
		camera.targetTexture = null;
		RenderTexture.active = null; // JC: added to avoid errors
		NGUITools.Destroy(rt);
		return screenShot;
	}

	// 
	public static void _RenderCamera(Camera camera, string fileName)
	{
		if (camera == null)
		{
			FrEditorUtil.MsgBox("카메라를 지정하세요");
			return;
		}
		Texture2D screenShot = _CaptureCameraWithRenderTarget(camera);
		byte[] bytes = screenShot.EncodeToPNG();
		System.IO.File.WriteAllBytes(fileName, bytes);
		NGUITools.Destroy(screenShot);
	}
}
