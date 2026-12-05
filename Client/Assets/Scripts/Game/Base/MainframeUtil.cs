#define NO_CHECK_LOCALIZE // localize helper툴의 '로컬라이즈 안된 텍스트가 검색'에서 제외시킨다.
using UnityEngine;
using System.Collections;
using System;
using CodeStage.AntiCheat.Detectors;


public class MainframeUtil
{
	static MainFrame _mainFrame;

	public static MainFrame FindMainFrame()
	{
		if (MainFrame.Instance != null)
			return MainFrame.Instance;

		// Edit mode
		return GameObject.FindFirstObjectByType<MainFrame>();
	}
	static public bool CreateMainFrameTree(bool skillTestSceneMode = false)
	{
		// 이미 존재하나
		if (FindMainFrame() != null)
			return false;

		if (UIRoot.list.Count > 0)
			return false;
		//if (Camera.allCamerasCount > 0)
		//	return false;

		int uiLayer = LayerMask.NameToLayer("UI");

		// Create MainFrame Object
		MainFrame mainFrame = null;
		GameObject mainFrameGo = null;
		{
			mainFrameGo = new GameObject("MainFrame", typeof(MainFrame), typeof(TimeSystem), typeof(DontDestroyOnLoad));

			mainFrame = mainFrameGo.GetComponent<MainFrame>();
			MainFrame.Instance = mainFrame;
			mainFrame._createdAtRunTime = true;

			//GameObject.DontDestroyOnLoad(mainFrameGo);
			//mainFrameGo.layer = uiLayer;
		}
		_mainFrame = mainFrame;

		GuiManager guiManager = null;

		// Create RootUI
		GameObject rootGo = null;
		{
			rootGo = NGUITools.AddChild(mainFrameGo, false);
			//rootGo.transform.position = new Vector3(0, -100f, 0);
			UIRoot root = rootGo.AddComponent<UIRoot>();
			rootGo.layer = uiLayer;
			rootGo.name = "UI Root";
			root.scalingStyle = UIRoot.Scaling.ConstrainedOnMobiles;
			root.manualWidth = 1280;
			root.manualHeight = 720;
			root.fitHeight = true;
			root.fitWidth = true;

			//rootGo.AddComponent<UserInputHandler>();

			UiCtrl rootUiCtrl = rootGo.AddComponent<UiCtrl>();
			rootUiCtrl._isRootUi = true;
			UiCtrl.rootUiCtrl = rootUiCtrl;

			// UiCtrl.disabledUisRoot생성. UI용 ObjectPool들에 의해 풀링된 Object들이 모여있는 루트.
			GameObject disabledUiRootGo = new GameObject("DisabledUisRoot");
			disabledUiRootGo.transform.SetParent(UiCtrl.rootUiCtrl.transform);
			disabledUiRootGo.SetActive(false);
			FrUtil.ResetLocalTransform(disabledUiRootGo.transform);
			UiCtrl.disabledUisRoot = disabledUiRootGo.transform;

			guiManager = rootGo.AddComponent<GuiManager>();
			//guiManager._rootUiCtrl = rootUiCtrl;
			guiManager._uiSlot = null;
			guiManager._sfxSlot = null;
			guiManager._systemUiSlot = null;

			UIPanel panel = rootGo.AddComponent<UIPanel>();
			panel.renderQueue = UIPanel.RenderQueue.StartAt;
			panel.startingRenderQueue = (int)GuiLayer._RootUi;
			panel.depth = (int)GuiLayer._RootUi;
			// 앱가드 콜백 전달용 UILabel추가
			UILabel lb = NGUITools.AddChild<UILabel>(panel.gameObject);
			lb.enabled = false;
			lb.gameObject.name = "DeviceUTC";
		}

		// Create Clear Camera
		{
			Camera cam = NGUITools.AddChild<Camera>(mainFrameGo, false);
			cam.name = "ClearCamera";
			cam.clearFlags = CameraClearFlags.SolidColor;
			cam.backgroundColor = Application.isEditor ? new Color(0.5f, 0.5f, 0.5f) : Color.black;
			cam.cullingMask = 0;
			cam.useOcclusionCulling = false;
			cam.depth = CameraDepth.ClearCamera;
		}
		// Create Clear Camera2 (UI편집시 Manual 해상도의 경계를 분명하게 보여주기 위한 용도)
		//if (Application.isEditor)
		//{
		//	Camera cam = NGUITools.AddChild<Camera>(mainFrameGo, false);
		//	cam.name = "ClearCamera2 (Resolution Helper)";
		//	cam.clearFlags = CameraClearFlags.SolidColor;
		//	cam.backgroundColor = Color.gray;
		//	cam.cullingMask = 0;
		//	cam.useOcclusionCulling = false;
		//	cam.depth = CameraDepth.ClearCamera2_ForResolutionWork;
		//}

		// Create Main Camera
		//{
		//	Camera cam = NGUITools.AddChild<Camera>(mainFrameGo, false);
		//	cam.name = "WorldCamera";
		//	cam.tag = "MainCamera";
		//	cam.clearFlags = CameraClearFlags.Skybox;
		//	cam.backgroundColor = new Color32(49, 77, 121, 1);
		//	cam.cullingMask = -1;
		//	cam.cullingMask = (cam.cullingMask & ~(1 << uiLayer));
		//	cam.depth = CameraDepth.WorldCamera;

		//	cam.nearClipPlane = 0.1f;
		//	cam.farClipPlane = 1000f;
		//	cam.transform.localPosition = new Vector3(0f, 20f, -14f);
		//	cam.transform.localRotation = Quaternion.Euler(new Vector3(52f, -1.6f, 0f));
		//	cam.fieldOfView = 60;

		//	UICamera uiCam = cam.gameObject.AddComponent<UICamera>();
		//	uiCam.eventType = UICamera.EventType.World_3D;
		//	uiCam.eventReceiverMask = (1 << LayerMask.NameToLayer("Ground")) | (1 << LayerMask.NameToLayer("Characters"));

		//}
		// Create UI Camera
		{
			Camera cam = NGUITools.AddChild<Camera>(rootGo, false);
			cam.name = "UiCamera";
			cam.orthographic = true;
			cam.orthographicSize = 1;
			cam.clearFlags = CameraClearFlags.Depth;
			cam.cullingMask = (1 << uiLayer);
			cam.depth = CameraDepth.UICamera;
			cam.useOcclusionCulling = false;

			cam.nearClipPlane = -10f;
			cam.farClipPlane = 10f;

			UICamera uiCam = cam.gameObject.AddComponent<UICamera>();
			uiCam.eventType = UICamera.EventType.UI_2D;
			uiCam.eventReceiverMask = (1 << LayerMask.NameToLayer("UI"));
			// UICamera의 tooltipDelay에 대해서:
			// 기본값인 1로 세팅시 롱터치가 되면 OnClick이 호출되지 않아, 매우 높은 값을 지정했다.
			// 다시 말해서 NGUI의 tooltip기능은 사용하지 않는다. /ukyang
			uiCam.tooltipDelay = 9999999;
			uiCam.supressScrollByMouse = true; // mouse에 의한 scroll기능 끔
		}

		if (skillTestSceneMode)
			_CreateWorldSpaceUiDrawer();

		// Create UI Slot
		{
			GameObject uiSlotGo = NGUITools.AddChild(rootGo, false);
			uiSlotGo.name = "UiSlot";
			guiManager._uiSlot = uiSlotGo.transform;
		}
		// Create 2D SFX Slot
		{
			GameObject sfxSlotGo = NGUITools.AddChild(rootGo, false);
			sfxSlotGo.name = "UiSfxSlot";
			guiManager._sfxSlot = sfxSlotGo.transform;
		}
		// Create 3D SFX Slot
		{
			GameObject sfx3dRootGo = NGUITools.AddChild(mainFrameGo, false);
			sfx3dRootGo.name = "SFX Root";
			mainFrame._sfx3dRoot = sfx3dRootGo.transform;
		}
		// System UI Slot
		{
			GameObject systemUiSlotGo = NGUITools.AddChild(rootGo, false);
			systemUiSlotGo.name = "SystemUiSlot";
			guiManager._systemUiSlot = systemUiSlotGo.transform;
		}

		/*
		if (Application.isPlaying)
		{
			GameObject screenLoggerGo = FrUtil.InstantiatePrefabByName("ScreenLogger");
			ScreenLogger sl = screenLoggerGo.GetComponent<ScreenLogger>();
			LogService.AddLogger(sl);
		}
		/**/

		//_AddMainFrameFacilityPrefab<TutorialManager>("Tutorial/TutorialManagerGo", MainFrameFacilityFlags.TutorialMgr, rootGo);
		//try
		//{
		//	if (Application.isPlaying)
		//		TutorialManager.Instance.init();
		//}
		//catch (Exception e)
		//{
		//	FrDebug.Warning("TutorialManager Init Failed." + e.Message + " \n\n" + e.StackTrace);
		//}

		///////////////////////////////////////////////////////////////////////////////////
		// MainFrameFacility 추가
		//
		// 즉석 테스트(UI 또는 씬 단독테스트)에서 최소한으로 필요한 장치들을 여기에 추가합니다.
		//
		// 즉석 테스트시에는 실행시점이 아니라, 실행전에 MainFrame 및 그 하위요소들이 씬에 미리 구성되어 있으므로
		// '모'든' '장'치'들'이' '초'기'화'되'는' '정'확'한' '시'점'을 알기 어렵습니다. 따라서 'MainFrameFacilityFlags'와 연동하여
		// 초기화 여부를 수집하여 판단하게 됩니다.
		//
		// 주의: 모든 서브시스템들을 이곳에서 생성할 필요는 없습니다. 초기화 완료시점이 민감한 것들만 추가해야 합니다.
		// 일반적으로는 MainFrame.CreateSubsystem()을 이용하면 됩니다.

		var netMgr = _AddMainFrameFacility<NetworkManager>(MainFrameFacilityFlags.NetworkManager);
		netMgr.gameObject.SetActive(FrApplication.AppType == AppType.Client);

		_AddMainFrameFacility<ClockManager>(MainFrameFacilityFlags.ClockMgr);

		
		_AddMainFrameFacility<SfxManager>(MainFrameFacilityFlags.SfxManager);

		_AddMainFrameFacility<SfxPoolManager>(MainFrameFacilityFlags.SfxPoolManager);

		_AddMainFrameFacility<AssetBundleLoadModule>(MainFrameFacilityFlags.AssetBundleLoadModule);

		_AddMainFrameFacility<ResolutionManager>(MainFrameFacilityFlags.ResolutionMgr);		
#if GAMEVIL		
		_AddMainFrameFacility<GAManager>(MainFrameFacilityFlags.GAManager);
#endif

		mainFrameGo.AddComponent<AudioListener>();
#if GAMEVIL		
		mainFrameGo.AddComponent<CrittercismInit>();
#endif		
		mainFrame.TryPostInit();
		return true;
	}

	public static void SettingDevOption(bool enable)
	{
		var root = _mainFrame.transform.Find("UI Root");
		var devOption = root.Find("DevOptionOpenerPanel");
		if (enable == true && devOption == null)
		{
			// DevOption Opener button
			if (Application.isPlaying)
			{
				GameObject devOptionOpenerPanelGo = FrUtil.InstantiatePrefabByName("DevOptionOpenerPanel", root);
				devOptionOpenerPanelGo.name = "DevOptionOpenerPanel";
			}
		}
		else if (enable == false && devOption != null)
		{
			GameObject.DestroyImmediate(devOption.gameObject);
		}
        else if (enable == true && devOption != null)
        {
            devOption.gameObject.SetActive(true);
        }
	}

	static T _AddMainFrameFacility<T>(MainFrameFacilityFlags flag, string name = null, bool enabled = true) where T : Component
	{
		//_mainFrame.FacilityFlags |= flag;
		GameObject go = NGUITools.AddChild(_mainFrame.gameObject, false);
		go.name = name==null ? typeof(T).Name : name;
		if (!enabled)
			go.SetActive(false);

		return go.AddComponent<T>();
	}

	static T _AddMainFrameFacilityPrefab<T>(string prefabName, MainFrameFacilityFlags flag, GameObject parentGo = null, string name = null) where T : Component
	{
		//_mainFrame.FacilityFlags |= flag;
		var prefab = FrResources.Instance.Load(prefabName);
		var go = GameObject.Instantiate(prefab) as GameObject;
		go.transform.parent = (parentGo == null) ? _mainFrame.transform : parentGo.transform;
		go.transform.localPosition = new Vector3(0, 0, 0);
		go.transform.localRotation = Quaternion.identity;
		return go.GetComponent<T>();
	}

	static public UIRoot GetUIRoot(Transform trans, int layer)
	{
		CreateMainFrameTree();
		UIRoot root = (trans != null) ? NGUITools.FindInParents<UIRoot>(trans.gameObject) : null;
		
		if (root == null && UIRoot.list.Count > 0)
		{
			foreach (UIRoot r in UIRoot.list)
			{
				if (r.gameObject.layer == layer)
				{
					root = r;
					break;
				}
			}
		}
		return root;
	}
	// NGUITools.CreateUI를 변형
	static public UIPanel CreateUI(Transform trans, int layer)
	{
		if (layer == Layers.UI3D)
			return UI3DRootUtil.CreateUI(trans, layer);

		CreateMainFrameTree();

		if (layer != Layers.UI)
		{
			FrDebug.Error("UI 레이어가 아닙니다");
			return null;
		}
		//// Find the existing UI Root
		UIRoot root = (trans != null) ? NGUITools.FindInParents<UIRoot>(trans.gameObject) : null;

		if (root == null && UIRoot.list.Count > 0)
		{
			foreach (UIRoot r in UIRoot.list)
			{
				if (r.gameObject.layer == layer)
				{
					root = r;
					break;
				}
			}
		}
		
		//DummyUIRoot dummyUiRoot = CreateDummyUIRoot();
		//UIPanel panel = dummyUiRoot.GetComponentInChildren<UIPanel>();
		UIPanel panel = root.GetComponentInChildren<UIPanel>();

		if (trans != null)
		{
			// Find the root object
			while (trans.parent != null && trans.parent.GetComponent<MainFrame>() == null) trans = trans.parent;

			if (NGUITools.IsChild(trans, panel.transform))
			{
				// Odd hierarchy -- can't reparent
				panel = trans.gameObject.AddComponent<UIPanel>();
			}
			else
			{
				// Reparent this root object to be a child of the panel
				trans.parent = panel.transform;
				trans.localScale = Vector3.one;
				trans.localPosition = Vector3.zero;
				NGUITools.SetChildLayer(panel.cachedTransform, panel.cachedGameObject.layer);
			}
		}
		return panel;
	}

	public static void ResetContent()
	{
		//if(NetServiceWebsocket.Instance != null)
		//	NetServiceWebsocket.Instance.Close();
		//if(NetServiceWebsocket2.Instance != null)
		//	NetServiceWebsocket2.Instance.Close();
		//Networks.netBehaviours[NetworkIndex.Main].ResetContent();
		ClockManager.Instance.ResetContent();
		SfxManager.Instance.ResetContent();
		AssetBundleLoadModule.Instance.ResetContent();
	}
	public static void LoadGameSettings()
	{
		if (GameSettings.Instance != null)
			return;

		FrUtil.InstantiateSettingsByName("GameSettings", MainFrame.Instance.transform).AddComponent<DontDestroyOnLoad>();
	}

	//public static void MoveToDummyRoot(UiCtrl uiCtrl)
	//{
	//	UIRoot root = NGUITools.FindInParents<UIRoot>(uiCtrl.transform.gameObject);
	//	if (root == null)
	//	{
	//		//DummyUIRoot dummyRoot = NGUITools.FindInParents<DummyUIRoot>(uiCtrl.transform.gameObject);

	//		//if (dummyRoot == null)
	//		{
	//			int layer = uiCtrl.gameObject.layer;
	//			if (layer == -1) layer = LayerMask.NameToLayer("UI");
	//			if (layer == -1) layer = LayerMask.NameToLayer("2D UI");
	//			MainframeUtil.CreateUI(uiCtrl.transform, layer);
	//		}
	//	}		
	//}

	//public static DummyUIRoot CreateDummyUIRoot()
	//{
	//	UIRoot uiRoot = UIRoot.list[0];

	//	DummyUIRoot dummyUiRoot = GameObject.FindFirstObjectByType<DummyUIRoot>();
	//	//GameObject dummyRootGo = GameObject.Find("DummyUIRoot");
	//	if (dummyUiRoot == null)
	//	{
	//		GameObject go = new GameObject("DummyUIRoot", typeof(DummyUIRoot));
	//		dummyUiRoot = go.GetComponent<DummyUIRoot>();

	//		int layer = LayerMask.NameToLayer("UI");
	//		if (layer == -1) layer = LayerMask.NameToLayer("2D UI");
	//		go.layer = layer;
	//		go.transform.position = uiRoot.transform.position;
	//		go.transform.rotation = uiRoot.transform.rotation;
	//		go.transform.localScale = uiRoot.transform.lossyScale;
	//	}


	//	// Find the first panel
	//	UIPanel panel = dummyUiRoot.GetComponentInChildren<UIPanel>();

	//	if (panel == null)
	//	{
	//		panel = dummyUiRoot.gameObject.AddComponent<UIPanel>();
	//	}

	//	return dummyUiRoot;
	//}


	static void _CreateWorldSpaceUiDrawer()
	{
		// Create WorldSpaceUiDrawer (스킬 테스트씬)
		SceneConfig sceneConfig = GameObject.FindFirstObjectByType(typeof(SceneConfig)) as SceneConfig;
		if (sceneConfig != null && sceneConfig._sceneId == SceneId.SkillTestScene)
		{
			GameObject wsUiDrawer = new GameObject("WorldSpaceUiDrawer.");
			wsUiDrawer.SetActive(false);

			wsUiDrawer.layer = Layers.UI;
			wsUiDrawer.transform.parent = UIRoot.list[0].transform;
			FrUtil.ResetLocalTransform(wsUiDrawer);

			UIPanel panel = wsUiDrawer.AddComponent<UIPanel>();
			panel.renderQueue = UIPanel.RenderQueue.StartAt;
			panel.startingRenderQueue = (int)GuiLayer.WorldBattleNameplate;
			panel.depth = (int)GuiLayer.WorldBattleNameplate;

			
			
		}
	}
}
