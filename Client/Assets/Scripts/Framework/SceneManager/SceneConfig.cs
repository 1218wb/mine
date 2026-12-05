using UnityEngine;
using System.IO;
using System.Collections;

public enum SceneType
{
	General,
	BattleMap,
}

public class SceneConfig : MonoBehaviour
{

	public SceneId _sceneId = SceneId.None;

	public UiId _mainUi = UiId.Invalid;

	public static SceneConfig Instance { get; private set; }

	bool _inited = false;

#if UNITY_EDITOR
	public static bool changeToSkillVisualTestScene = false;
	public static string skillVisualTestSceneBeaconSetId = string.Empty;
#endif

	//[HideInInspector]
	//public CameraPose _defaultCameraPose;

	Camera _worldCamera;

	public Camera worldCamera
	{
		get
		{
			if (_worldCamera == null)
			{
				Camera[] objs = GetComponentsInChildren<Camera>(true);
				if (objs.Length > 0)
					_worldCamera = objs[0];
			}
			return _worldCamera;
		}
	}

	void Awake()
	{
		Instance = this;
#if UNITY_EDITOR
		if (SceneConfig.changeToSkillVisualTestScene)
		{
			_sceneId = SceneId.SkillTestScene;
			_mainUi = UiId.Invalid;
		}
#endif

		//FrDebug.Log("SceneConfig.Awake");

		//if(GameApp.Instance == null)
		//	new GameApp();
		//GameApp.Instance.Init();

		//MainframeUtil.LoadGameSettings();
		//_AttachAudioListenerToCamera();

//#if UNITY_EDITOR
//		// 특별히 TitleScene인 경우엔 online모드 설정과 GameLogic 생성을, 게임내 버튼을 클릭하는 시점으로 미루게 되므로
//		// UI를 씬에 올려놓고 테스트하는 경우엔 GameLogic의 부재로 오류가 발생한다.
//		// 이를 방지하기 위해 UI가 발견되면 SceneConfig를 동작시키지 않는다.
		
//		if (SceneLoadingManager.GetLoadedSceneName() == SceneNames.Title)
//		{
//			UIPanel panel = GameObject.FindFirstObjectByType<UIPanel>();
//			if (panel != null)
//			{
//				FrDebug.Error("타이틀씬을 실행하기 위해서 'MainFrame'을 미리 삭제하고 시작하십시오!!");
//				_forceOfflineMode = true;
//			}
//		}	
//#endif

		if (MainFrame.Instance != null && MainFrame.Instance._started)
			_Init();
	}

	void Start ()
	{
		FrDebug.Log("SceneConfig.Start");
		if (!_inited)
			_Init();

		

		//_timeLeft = 0.5f;
	}

	void _Init()
	{
		// 첫 씬이 실행되는 경우 MainFrame을 생성한다.
		if (MainFrame.Instance == null)
		{
			bool skillTestSceneMode = (_sceneId == SceneId.SkillTestScene);
			MainframeUtil.CreateMainFrameTree(skillTestSceneMode);
			//FrDebug.Log("SceneConfig._Init - Call Init()");
			//MainFrame.Instance.Init();
		}

		// TitleScene이 아니거나 활성화된 SceneConfig가 없으면 Offline모드 확정
		if (!FrontInfo.HasSetOnlineMode() && FrUtil.CanStartOfflineMode())
		{
			FrontInfo.SetOnlineMode(false);
		}

		// 씬 매니저 생성
		SceneManager sm = null;
		if (_sceneId != SceneId.None)
		{
			sm = _CreateSceneManager();
			if (sm != null)
			{
				sm._sceneDataBase = GetComponent<SceneData>();
				sm._mainUiId = _mainUi;
			}
		}

		if(sm == null)
		{
			// 씬 매니저가 없는 경우는 여기서 직접 MainUI 생성
			if (_mainUi != UiId.Invalid)
				_LoadMainUi();
		}

		_inited = true;
	}
	
	// Update is called once per frame
	//void Update () {
	//	_timeLeft -= Time.deltaTime;
	//	_accum += Time.timeScale / Time.deltaTime;
	//	++_frames;
	//	if (_timeLeft <= 0.0)
	//	{
	//		// display two fractional digits (f2 format)
	//		_fps = _accum / _frames;
	//		_timeLeft = 0.5f;
	//		_accum = 0.0F;
	//		_frames = 0;
	//	}
	//}

	void _LoadMainUi()
	{
		//Camera cam = MainFrame.Instance.GetWorldCamera();
		//if (cam != null && _defaultCameraPose.fov > 0)
		//{
		//	cam.transform.localPosition = _defaultCameraPose.position;
		//	cam.transform.localRotation = Quaternion.Euler(_defaultCameraPose.rotation);
		//	cam.nearClipPlane = _defaultCameraPose.nearClip;
		//	cam.farClipPlane = _defaultCameraPose.farClip;
		//	cam.fieldOfView = _defaultCameraPose.fov;
		//}

		if (_mainUi != UiId.Invalid)
			GuiManager.Instance.LoadMainUi(_mainUi, null);
		
	}

	//TODO 적절한 곳으로 옮겨야 함.
	SceneManager _CreateSceneManager()
	{
		SceneManager sm = null;
		switch (_sceneId)
		{
            case SceneId.TitleScene:
            	sm = NGUITools.AddChild<TitleScene>(MainFrame.Instance.gameObject);
            	break;
            //case SceneId.BattleScene:
            //	sm = NGUITools.AddChild <BattleSceneManager>(MainFrame.Instance.gameObject);
            //	break;
            case SceneId.LobbyScene:
            	sm = NGUITools.AddChild<LobbyScene>(MainFrame.Instance.gameObject);
            	break;
            case SceneId.RoomScene:
            	sm = NGUITools.AddChild<RoomScene>(MainFrame.Instance.gameObject);
            	break;
            //case SceneId.SkillTestScene:
            //	sm = NGUITools.AddChild<SkillTestSceneManager>(MainFrame.Instance.gameObject);
            //	break;
            ////case SceneId.SizMapScene:
            ////	sm = NGUITools.AddChild<SizMapSceneManager>(MainFrame.Instance.gameObject);
            ////	break;
            //case SceneId.GuildwarScene:
            //	sm = NGUITools.AddChild<GuildwarSceneManager>(MainFrame.Instance.gameObject);
            //	break;
            default:
                ExceptionUtil.Throw("Invalid call.");
                break;
		}
		if(sm != null)
			sm._sceneId = _sceneId;
		return sm;
	}

	void _FixCameraHierarchy()
	{
		// World Camera의 씬계층 수정: SceneConfig -- World Camera 사이에 'CameraController'오브젝트를 끼워넣는다.
		// 이유: CameraShaker를 포함한 복수개의 지점에서 camera의 transform을 건드리게 되어 원치않는 카메라동작이 발생하는게 문제.
		// 동작원리:
		// - World Camera의 위치를 CameraController가 표현한다(Camera의 local transform은 identity로 유지).
		// - 카메라 흔들기는 CameraController에 의해 Camera의 로컬 position을 건드리게 된다.
		// - 기타 WorldCamera를 제어하는 스크립트(SkillFocus연출 등) Camera의 transform대신 'CameraController'의 transform를 변경시켜야 한다.

		// 기존 Shaker는 제거
		CameraShaker shaker = worldCamera.GetComponent<CameraShaker>();
		if (shaker != null)
			Object.Destroy(shaker);

		// SceneConfig와 Camera사이에 CameraController 추가.
		Transform camParent = worldCamera.transform.parent;
		Transform controllerT = new GameObject(@"CameraController").transform;
		CameraController controller = controllerT.GetComponent<CameraController>();
		if (controller == null)
		{
			controller = controllerT.gameObject.AddComponent<CameraController>();
			controller._targetCamera = worldCamera.transform;
			controllerT.parent = camParent;
			controllerT.localPosition = worldCamera.transform.localPosition;
			controllerT.localRotation = worldCamera.transform.localRotation;
			controllerT.localScale = worldCamera.transform.localScale;
			// Camera의 parent를 controller로 이전시킨다.
			worldCamera.transform.parent = controllerT;
		}

		//if (_sceneId == SceneId.BattleScene)
		//{
		//	CameraResolutionAnchor anchor = worldCamera.gameObject.AddComponent<CameraResolutionAnchor>();
		//	anchor._type = CameraResolutionAnchor.Type.Battle;
		//}

		worldCamera.useOcclusionCulling = false;
	}

    [ContextMenu("LoadManifest")]
    public void LoadPatchList()
    {
        //WWW로 받아서 테스트 해보자
        //StartCoroutine(LoadManifest());
        //FileStream fs = File.OpenRead("C:/Users/jhpark/AppData/LocalLow/Playearth/Kingdom Of War/PatchData/DevTest/DevTest");

        string path = @"C:/Users/jhpark/AppData/LocalLow/Playearth/Kingdom Of War/PatchData/DevTest/DevTest";
        string path2 = @"C:/Users/jhpark/AppData/LocalLow/Playearth/Kingdom Of War/PatchData/DevTest/" + @"AssetbundleManifest.frab";
        string savepath = @"C:/Users/jhpark/AppData/LocalLow/Playearth/Kingdom Of War/PatchData/DevTest/" + @"AssetbundleManifest.frzp";

        if (File.Exists(path2))
        {
            File.Delete(path2);
        }
        File.Move(path, path2);
        //zip.AddFile(path2); // 두번째인자는 압축안에 들어가는 디렉토리 강제 설정임
        //zip.Save(savepath);
        
        if(File.Exists(savepath))
        {
            Debug.Log("File.Exists(savepath)");
        }

     
    }

#if UNITY_EDITOR
	string _errorMsg;
	GUIStyle _textStyle;
	public void ShowErrorOnGUI(string errorMsg)
	{
		_errorMsg = errorMsg;
	}
	void OnGUI()
	{
		if (_errorMsg != null)
		{
			if (_textStyle == null)
			{
				_textStyle = new GUIStyle(GUI.skin.label);
				_textStyle.fontSize = Screen.width / 30;
			}
			GUILayout.Space(Screen.height / 3 - _textStyle.fontSize);
			GUILayout.Label(_errorMsg, _textStyle);
		}
	}
#endif


	//public IEnumerator LoadManifest()
	//   {
	//       WWW wwwManifest = new WWW(@"file://" + @"C:/Users/jhpark/AppData/LocalLow/Playearth/Kingdom Of War/PatchData/DevTest/DevTest");
	//       yield return wwwManifest;
	//       AssetBundle manifestBundle = wwwManifest.assetBundle;

	//       // Load AssetBundleManifest Object
	//       AssetBundleManifest manifest = manifestBundle.LoadAsset(@"AssetBundleManifest") as AssetBundleManifest;

	//	#pragma warning disable 0219 // unused variable

	//	string[] bundleNames = manifest.GetAllAssetBundles();
	//       string[] bundleTem = manifest.GetAllDependencies(bundleNames[0]);

	//	#pragma warning restore 0219

	//	manifestBundle.Unload(false);
	//   }


	//void _AttachAudioListenerToCamera()
	//{
	//	Camera mainCamera = GetComponentInChildren<Camera>();
	//	if (mainCamera != null)
	//	{
	//		AudioListener listener = mainCamera.GetComponent<AudioListener>();
	//		if (listener == null)
	//			mainCamera.gameObject.AddComponent<AudioListener>();
	//	}
	//}
}
