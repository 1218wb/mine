#if UNITY_EDITOR
using UnityEditor;	
#endif
using UnityEngine;
using System;
using System.Collections;
using System.Collections.Generic;

public enum ScreenRatioType
{
	// 기존 목록은 순서를 바꾸지 말것. 추가는 맨밑으로.
	SR_16_9=0, 
	SR_16_10,
	SR_3_2,
	SR_4_3,
	SR_185_9, // 18.5 : 9
	SR_18_9, // = 2 : 1
	SR_19_9,
	SR_195_9,
	_NumOfTypes,
}

[System.Serializable]
public class ResolutionDef
{
	public ScreenRatioType ratioType;
	public bool enabled;
	public bool enabledInEditor;
	public int width;
	public int height;
	[Header("영지로비에서의 카메라 FOV")]
	public float fovLobby;
	[Header("전투씬에서의 카메라 FOV")]
	public float fovBattle;
	[Header("파티세팅창에서의 카메라 FOV")]
	public float fovPartySettingBackdrop;
	[Header("아레나 정보창 모델뷰에서의 카메라 FOV")]
    public float fovArenaInfoBackDrop;
	[Header("전투종료창에서 영웅을 오른쪽 화면으로 이동시키기 위한 카메라 회전값")]
	public float cameraSkewOnBattleVictoryUi;

	public bool GetEnabled() { return Application.isEditor ? enabledInEditor : enabled;  }
}

/// <summary>
/// 해상도 관리자.
/// 이전엔 정해진 해상도 목록만 허용했지만 이제는 자유롭게 대처한다. 
/// 16:9를 기준으로, 비율이 작으면(세로가 더 길면) 가로를 1280으로 고정,
/// 비율이 커지면(가로가 더 길면) 세로를 728로 고정시키는 방식.
/// </summary>
[ExecuteInEditMode]
public class ResolutionManager : MonoBehaviour 
{
	static ResolutionManager _instance;
	public static ResolutionManager Instance
	{
		get { return _instance; }
	}

	/// <summary>
	/// ResolutionManager의 동작타입
	/// </summary>
	public enum OpType
	{
		None, // 전혀관여 안함. 
		FixTo_16_9, // 항상 16:9로 고정.
		Dynamic, // 해상도 대응 켬.
	}
	
	/// <summary>
	/// ResolutionManager의 현재 동작타입
	/// </summary>
	public OpType _opType
	{ 
		get { return enableOverrideOpType ? overrideOpType : ResolutionSettings.Instance.opType; } 
	}

	/// <summary>
	/// 기준 해상도에 맞게 깍여진 Viewport Rect이 저장된다. 
	/// </summary>
	[HideInInspector]	public Rect _modCamRect = new Rect(0, 0, 1, 1);

	public const ScreenRatioType DefaultScreenRatioType = ScreenRatioType.SR_16_9;

	//[HideInInspector]	public ScreenRatioType _currRatioType = DefaultScreenRatio;

	//[HideInInspector]
	//public ResolutionDef _currResolutionDef { get { ResolutionDef def = ResolutionSettings.Instance.resolutions.Find(i => i.ratioType == _currRatioType); return def == null ? ResolutionSettings.Instance.resolutions[0] : def; } }

	public static Vector2 DefaultContentSize = new Vector2(1280, 720);

	public static float DefaultContentRatio = 1280f / 720f; // 1.777...
	/// <summary>
	/// Viewport커팅작업이 필요한가 (화면크기가 정확히 기준해상도라면 필요없을 것이다).
	/// </summary>
	[HideInInspector] public bool _needViewportCut = false;

	//public Bounds _currScreenBounds { get { return screenBounds[(int)_currRatioType]; } }

	public Vector2 CurrentContentSize = new Vector2(1280, 720);
	/// <summary>
	/// ViewportCut이 켜져 있다가 꺼지는 경우를 디텍트하기 위한 용도.
	/// </summary>
	bool _viewportHasCut = false;

	public int _currScreenWidth = 1280;
	public int _currScreenHeight = 720;

	public int _oldSW = 0;
	public int _oldSH = 0;
	OpType _oldOpType = OpType.None;

	bool _oldEnableResolutionApplyInEditMode = false;

	public static bool _enableResolutionApplyInEditMode = false;


	static int _forceRatioType = int.MinValue;
	static int _enableOverrideOpType = -1;
	static int _overrideOpType = -1;

	int _numOfIgnoringResolutionChange = 0;
	Bounds[] _screenBounds = new Bounds[(int)ScreenRatioType._NumOfTypes];

	/// <summary>
	/// Resolution툴윈도우에서  화면비율 변경을 제공하기 위한용도.
	/// 현재 게임뷰의 크기와 무관하게 화면비율이 강제된다.
	/// </summary>
	public static int forceRatioType
	{
		get { 
			if (_forceRatioType == int.MinValue)
				_forceRatioType = PlayerPrefs.GetInt(@"ResolutionManager.ForceRatioType", -1);
			return _forceRatioType;
		}
		set {
			if(_forceRatioType == value)
				return;
			_forceRatioType = value;
			PlayerPrefs.SetInt(@"ResolutionManager.ForceRatioType", _forceRatioType);
		}
	}
	
	/// <summary>
	/// ResolutionSettings에 설정된 해상도대응 동작을 override할 것인가. (Resolution툴윈도우에서 설정된다)
	/// </summary>
	public static bool enableOverrideOpType
	{
		get
		{
			if (_enableOverrideOpType == -1)
				_enableOverrideOpType = PlayerPrefs.GetInt(@"ResolutionManager.EnableOverrideOpType", 0);
			return _enableOverrideOpType == 1;
		}
		set
		{
			int newValue = value ? 1 : 0;
			if (newValue == _enableOverrideOpType)
				return;
			_enableOverrideOpType = newValue;
			PlayerPrefs.SetInt(@"ResolutionManager.EnableOverrideOpType", _enableOverrideOpType);
		}
	}

	/// <summary>
	/// enableOverrideOpType이 켜진 경우, ResolutionSettings에 설정된 해상도대응 동작을 무시하고 이값으로 운용된다.
	/// </summary>
	public static ResolutionManager.OpType overrideOpType
	{
		get
		{
			if (_overrideOpType == -1)
				_overrideOpType = System.Math.Min(2, PlayerPrefs.GetInt(@"ResolutionManager.OverrideOpType", 1));
			return (ResolutionManager.OpType)_overrideOpType;
		}
		set
		{
			if (_overrideOpType == (int)value)
				return;
			_overrideOpType = (int)value;
			PlayerPrefs.SetInt(@"ResolutionManager.OverrideOpType", _overrideOpType);
		}
	}


	void Awake()
	{
		//FrDebug.Log("ResolutionManage.Awake()");

		ExceptionUtil.Throw(_instance == null, this.GetType().ToString() + @": Instance alreay exists.");
		_instance = this;

		// 비율별 해상도를 Bounds형태로 저장해 둔다.
		//for (int i = 0; i < (int)ScreenRatioType._NumOfTypes; i++)
		//	screenBounds[i] = _GetScreenBounds((ScreenRatioType)i);

		if(Application.isPlaying)
			MainFrame.OnMainFrameFacilityCreated(MainFrameFacilityFlags.ResolutionMgr);
	}

	void OnEnable()
	{
#if UNITY_EDITOR
		EditorApplication.update += UpdateInEditMode;
#endif
		// 편집모드에서도 동작가능하려면 컴파일시 사라지는 static멤버를 복구해야 한다.
		_instance = this;

		// 스크린 크기를 측정해 둔다.

		_currScreenWidth = Screen.width;
		_currScreenHeight = Screen.height;
		
	
		DoUpdate();
	}
	void OnDisable()
	{
#if UNITY_EDITOR
		EditorApplication.update -= UpdateInEditMode;
#endif
		_instance = null;
		//FrDebug.Log("ResolutionManager.OnDisable()");
	}

	void OnStart()
	{
		// OnEanble의 DoUpdate()에 의해 UIRoot Transform이 변경되고, 다시 여기서
		// DoUpdate호출하여 ResolutionAnchor들이 변경된 UIRoot Transform을 적용받게 한다.
		//DoUpdate();
	}
	void OnDestroy()
	{
		//FrDebug.Log("ResolutionManager.OnDestroy()");
	}

	public void Update()
	{
#if UNITY_EDITOR
		if (!Application.isPlaying)
		{
			// 만약 ResolutionSettings에서 해상도 목록을 바꾸게 되는 경우에 대비해 비율별 해상도 Bounds의 갱신이 필요하다.
			//for (int i = 0; i < (int)ScreenRatioType._NumOfTypes; i++)
			//	screenBounds[i] = _GetScreenBounds((ScreenRatioType)i);
		}
#endif
		
		// 현재 스크린 크기를 측정해 둔다. (툴윈도우에서 호출된 코드에서는 Screen크기는 툴윈도우의 크기가 되므로 위험)
		// 이하 코드에서는 이 시점에서 측정한 값을 사용한다.

		if (_currScreenWidth != Screen.width || _currScreenHeight != Screen.height)
		{
			FrDebug.Log(string.Format("[ResolutionManager] Resolution will be changed from [{0},{1}] to [{2},{3}].", _currScreenWidth, _currScreenHeight, Screen.width, Screen.height));

			// Sleep모드복구시에 해상도가 세로모드로 잠깐 변경되었다가 가로모드로 돌아오는데, 이를 무시하기 위해 1프레임은 건너뛰어본다.
			if (_numOfIgnoringResolutionChange < 1)
			{
				_numOfIgnoringResolutionChange++;
			}
			else
			{
				_numOfIgnoringResolutionChange = 0;
				_currScreenWidth = Screen.width;
				_currScreenHeight = Screen.height;
			}

		}
	}

	public float GetScreenWidthRatio() { return (float)_currScreenWidth / _currScreenHeight; }

	public void OnUpdate(bool callByUIRoot)
	{
		// DoUpdate() 보통 게임 초기화시 한번 호출되지만 에디터에서는 지속적으로 필요여부를 감시한다.
		bool needUpdate = (_opType != _oldOpType || _currScreenWidth != _oldSW || _currScreenHeight != _oldSH || _oldEnableResolutionApplyInEditMode != _enableResolutionApplyInEditMode);

		if (needUpdate)
			DoUpdate();

		_UpdateCameraRect();
	}

#if UNITY_EDITOR
	void UpdateInEditMode()
	{
		OnUpdate(false);
	}
#endif

	/// <summary>
	/// 기준해상도를 결정하고 Viewport를 알맞게 설정한다. 이때 화면에 ResolutionAnchor들이 있다면 갱신해 준다.
	/// </summary>
	public void DoUpdate()
	{
		FrDebug.Log("[ResolutionManager] DoUpdate()");

		//// 화면비율을 결정한다.

		if (_opType == OpType.Dynamic)
		{
			if (forceRatioType >= 0) // ResolutionTool에서 강제 지정할 때
			{
				CurrentContentSize = DefaultContentSize;
				ResolutionDef def = ResolutionSettings.Instance.resolutions.Find(entry => entry.ratioType == (ScreenRatioType)forceRatioType);
				CurrentContentSize = new Vector2(def.width, def.height);
				_needViewportCut = true;
			}
			else
			{
				bool exactMatch;
				CurrentContentSize = DetermineContentSize(out exactMatch, _currScreenWidth, _currScreenHeight);
				// 정확한 비율이라면 cutout기능을 동작시킬 필요가 없다.
				_needViewportCut = !exactMatch;
			}
		}
		else if (_opType == OpType.FixTo_16_9)
		{
			CurrentContentSize = DefaultContentSize;
			_needViewportCut = true;
		}
		else
		{
			_needViewportCut = false;
			return;
		}

		//// UIRoot의 manualWidth, manulHeight를 갱신한다.

		UIRoot uiRoot = UIRoot.list.Count > 0 ? UIRoot.list[0] : null;
		if (uiRoot == null)
			return;

		bool justChanged_enableResolutionApplyInEditMode = (_oldEnableResolutionApplyInEditMode != _enableResolutionApplyInEditMode);

		_oldOpType = _opType;
		_oldSW = _currScreenWidth;
		_oldSH = _currScreenHeight;
		_oldEnableResolutionApplyInEditMode = _enableResolutionApplyInEditMode;
		/*
		ResolutionDef resDef = null;
		if (_opType != OpType.None)
		{
			ResolutionDef[] defs = ResolutionSettings.Instance.resolutions;
			resDef = defs.Find(i => i.ratioType == _currRatioType && i.GetEnabled());
		}

		if (resDef != null)
		{
			uiRoot.manualWidth = resDef.width;
			uiRoot.manualHeight = resDef.height;
		}
		else
		{
			uiRoot.manualWidth = 1280;
			uiRoot.manualHeight = 720;
		}
		*/
		uiRoot.manualWidth = (int)CurrentContentSize.x;
		uiRoot.manualHeight = (int)CurrentContentSize.y;

		uiRoot.UpdateScale();

		//// 모든카메라의 Viewport를 수정한다.

		_ModifyCameraViewport();

		//// 화면에 ResolutionAnchor들이 있으면 Update시킨다.
		if (Application.isPlaying || _enableResolutionApplyInEditMode || justChanged_enableResolutionApplyInEditMode)
		{
			Vector2 curSize = CurrentContentSize;
			if (!_enableResolutionApplyInEditMode && justChanged_enableResolutionApplyInEditMode)
				curSize = DefaultContentSize;

			for (int i = 0; i < ResolutionAnchor.list.Count; i++)
			{
				ResolutionAnchor anchor = ResolutionAnchor.list[i];
				if (anchor != null)
					anchor.ApplyValue(curSize);
			}
			for (int i = 0; i < UIAnchor.list.Count; i++)
			{
				var anchor = UIAnchor.list[i];
				if (anchor != null)
					anchor.enabled = true;
			}
		}

		//UIRoot.Broadcast("UpdateAnchors");

		//if (UICamera.onScreenResize != null)
		//	UICamera.onScreenResize();
	}

	/// <summary>
	/// ResolutionManager에서 결정된 해상도(manualWidth x manualHeight)에서 벗어나는 영역을 렌더링되지 않게 하기 위해
	/// 카메라의 viewport를 커팅한다.
	/// </summary>
	void _ModifyCameraViewport()
	{
		// 
		// 
		_modCamRect = new Rect(0, 0, 1, 1);

		if (_needViewportCut/* && Application.isPlaying*/)
		{
			if (UICamera.list.size == 0 || UIRoot.list.Count == 0)
				return;

			UICamera uiCam = UICamera.list.buffer[0];
			UIRoot uiRoot = UIRoot.list[0];

			if (uiCam == null || uiRoot == null)
				return;

			//if (Application.isPlaying)
			{
				FrDebug.Log("ModifyCamViewport() screen.Width:" + Screen.width + " screen.Height:" + Screen.height);

				float widthRate = (float)_currScreenWidth * uiRoot.manualHeight / (_currScreenHeight * uiRoot.manualWidth);
				if (widthRate > 1)
				{
					float gameWidth = (float)uiRoot.manualWidth * _currScreenHeight / uiRoot.manualHeight;
					float vertMargin = Mathf.Max(0f, _currScreenWidth - gameWidth);
					float viewPortX = vertMargin * 0.5f / _currScreenWidth;
					float viewPortWidth = gameWidth / _currScreenWidth;
					_modCamRect = new Rect(viewPortX, 0f, viewPortWidth, 1f);
				}
				else
				{
					float gameHeight = uiRoot.manualHeight * _currScreenWidth / uiRoot.manualWidth;
					float horzMargin = Mathf.Max(0f, _currScreenHeight - gameHeight);
					float viewPortY = horzMargin * 0.5f / _currScreenHeight;
					float viewPortHeight = gameHeight / _currScreenHeight;
					_modCamRect = new Rect(0, viewPortY, 1, viewPortHeight);
				}
			}
		}
	}

	public static float lastCameraRectUpdateTime = 0;

	void _UpdateCameraRect()
	{
		if(_needViewportCut)
		{
			foreach (Camera cam in Camera.allCameras)
			{
				if (cam.depth == CameraDepth.ClearCamera)
					continue;
				if (cam.GetComponent<UIViewport>())
					continue;
				cam.rect = _modCamRect;
			}
			_viewportHasCut = true;
			lastCameraRectUpdateTime = Time.unscaledTime;
		}
		else
		{
			// cutoutViewport 기능이 꺼질 때 viewport들을 원상복귀하기 위함.
			if (_viewportHasCut)
			{
				_viewportHasCut = false;
			//	foreach (Camera cam in Camera.allCameras)
			//	{
			//		if (Application.isPlaying && cam.depth != CameraDepth.ClearCamera)
			//			cam.rect = new Rect(0f, 0f, 1f, 1f);
			//	}
			}

			// 뷰포트가 갱신안되는 현상이 있어 항상 실행해본다.
			foreach (Camera cam in Camera.allCameras)
			{
				if (Application.isPlaying && cam.depth != CameraDepth.ClearCamera)
				{
					if (cam.GetComponent<UIViewport>()) // 자체 제어하는 경우는 스킵
						continue;
					cam.rect = new Rect(0f, 0f, 1f, 1f);
				}
			}
		}
	}

	/// <summary>
	/// 화면비율을 결정한다. ResolutionSettings에 있는 목록에서 가장 오차가 작은 항목을 선택한다.
	/// </summary>
	public static Vector2 DetermineContentSize(out bool exactMatch, int screenWidth, int screenHeight)
	{
		exactMatch = false;
		float currRatio = (screenHeight == 0) ? 0 : ((float)screenWidth / screenHeight);
		
		if (currRatio == 0)
			currRatio = DefaultContentRatio;

		// 1280 x 720 이 기준
		Vector2 contentSize = DefaultContentSize;

		// 더 길쭉한 해상도면 세로(720을 고정) 후, 가로를 늘린다.
		if (currRatio > DefaultContentRatio)
		{
			contentSize.x = Mathf.CeilToInt(contentSize.y * currRatio);
		}
		// 더 짧은 해상도면 가로(1280을 고정)
		else if (currRatio < DefaultContentRatio)
		{
			contentSize.y = Mathf.CeilToInt(contentSize.x / currRatio);
		}
		exactMatch = true;
		return contentSize;


		//int minDiff = int.MaxValue;
		//ResolutionDef foundDef = null;

		//ResolutionDef[] defs = ResolutionSettings.Instance.resolutions;
		//for (int i = 0; i < defs.Length; i++)
		//{
		//	ResolutionDef def = defs[i];
		//	if (!def.GetEnabled())
		//		continue;

		//	int ratio = def.width * 1000 / def.height;
		//	int diff = Math.Abs(currRatio - ratio);
		//	if (minDiff > diff)
		//	{
		//		minDiff = diff;
		//		foundDef = def;

		//		// 정확히 같은가
		//		if (def.width * screenHeight == def.height * screenWidth)
		//		{
		//			exactMatch = true;
		//			break;
		//		}
		//	}
		//}
		//return foundDef == null ? ScreenRatioType.SR_16_9 : foundDef.ratioType;
	}

	/// <summary>
	/// 화면비율에 해당하는 해상도 크기를 Bounds구조체 형식으로 리턴해 준다.
	/// </summary>
	Bounds _GetScreenBounds(ScreenRatioType ratioType)
	{
		ResolutionSettings settings = ResolutionSettings.Instance;
		for(int i=0; i<settings.resolutions.Length; i++)
			if (settings.resolutions[i].ratioType == ratioType)
			{
				return new Bounds(Vector3.zero, new Vector3(settings.resolutions[i].width, settings.resolutions[i].height));
			}
		return new Bounds(Vector3.zero, new Vector3(1280, 720));
	}

	public void ForceSetOpDynamic(bool enable, bool force3_2)
	{
		_oldSW = 0;
		_oldSH = 0;
		_oldOpType = OpType.None;
		_oldEnableResolutionApplyInEditMode = false;

		if (enable)
		{
			_enableOverrideOpType = 1;
			_overrideOpType = (int)OpType.Dynamic;
			_forceRatioType = force3_2 ? (int)ScreenRatioType.SR_3_2 : -1;
		}
		else
		{
			_forceRatioType = -1;
			_enableOverrideOpType = 0;
			_overrideOpType = -1;
		}
	}

}
