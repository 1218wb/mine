#define USE_SFX_DB_MGR
using UnityEngine;
using System.Collections;
using System.Collections.Generic;
#if UNITY_EDITOR
using UnityEditor;
#endif

public enum SfxEventType
{
	None,
	Impact,
	/// <summary>
	/// 주요연출이 끝났음을 의미. 명시적인 Decay이벤트가 없으면 Destroy 직전에 항상 생성된다.
	/// </summary>
	Decay,
	//ReplaceKaizin,
	Destroy,
	CutsceneStart, // 컷씬 시작됨 (컷씬은 시작에 시간이 걸린다)
}

public enum SfxAnimEventType
{
	LoadSfx,
	PlaySound,
	PlayParticle,
}

[System.Flags]
public enum SfxLoadFlags
{
	AttachToTarget = 1,
	UseTargetScale = 2,

}

[System.Flags]
public enum SfxAffectElement
{
	Position = 1 << 0,
	Scale = 1 << 1,
	Rotation = 1 << 2,
	Transform = Position | Scale | Rotation,

	ColorRGB = 1 << 3,
	ColorAlpha = 1 << 4,
	Color = ColorRGB | ColorAlpha,
	Shader = 1 << 5,

	Material = Color | Shader,
}

/// <summary>
/// Sfx 이벤트 콜백.
/// </summary>
/// <param name="slotName">SfxContainer에 정의된 gameObjectSlot 목록</param>
public delegate void SfxEventCallback(Sfx sfx, SfxEventType eventType, string slotName);

public delegate void SfxAnimEventCallback(Sfx sfx, SfxAnimEventType animEventType);

#if UNITY_EDITOR
[InitializeOnLoad]
public class SfxAutoRun
{

	public static Sfx[] testSfxes;

	static SfxAutoRun()
	{
		// 화면에 있는 SFX는 1초후에 active
		//testSfxes = GameObject.FindObjectsByType<SfxContainer>(UnityEngine.FindObjectsSortMode.InstanceID);
		//foreach(SfxContainer cont in testSfxes)
		//{
		//	NGUITools.SetActive(cont.gameObject, false);
		//}


		//SfxManager.ConnectPlaymodeStateChangedHandler();
		//FrDebug.Log("Application Playing Start");
	}

}
#endif

[ExecuteInEditMode]
public class SfxManager : MonoBehaviour// : Singleton<SfxManager>
{
	static SfxManager _instance;

	Transform m_sfxRoot2D = null;
	Transform m_sfxRoot3D = null;
	Dictionary<int, Transform> m_sfxRootsForRQ = new Dictionary<int, Transform>();

	[System.NonSerialized]
	Camera m_camera = null;

#if UNITY_EDITOR
	[System.NonSerialized]
	public float m_guideBoxWidth = 720;
	[System.NonSerialized]
	public float m_guideBoxHeight = 1280;
	[System.NonSerialized]
	public bool m_forceUpdate = true;
	static public bool s_showGuideBox = false;
	static public bool s_enableDragDrop = false;

	/// <summary>
	/// Sfx편집시, Application 'Start'시, 편집화면에 있는 Sfx의 버벅임을 방지하기 위해 1초정도 지연시키는 목적
	/// 
	/// </summary>
	static public bool CanStartInstantSfx()
	{
		return !Application.isEditor || Time.realtimeSinceStartup > 1.0f;
	}
#endif

	public static SfxManager Instance
	{
		get
		{
			if (_instance == null)
				MainframeUtil.CreateMainFrameTree();

			if (_instance == null)
			{
				GameObject go = GameObject.Find(@"SfxManager");
				if (go != null)
					_instance = go.GetComponent<SfxManager>();
			}
			ExceptionUtil.Throw(_instance != null, @"Cannot create the SfxManager Instance.");
			return _instance;
		}
	}



	//public override GameObject GetParent()
	//{
	//	MainframeUtil.CreateMainFrameTree();
	//	MainFrame mf = MainframeUtil.FindMainFrame();
	//	ExceptionUtil.Throw(mf != null, "Cannot find the Mainframe.");
	//	return mf.gameObject;
	//}

	void Awake()
	{
		_instance = this;
	}

	public void ResetContent()
	{
	}

	public void UpdateInEditMode()
	{
		Update();
	}

	public static bool _isAnimationMode = false;
	void Update()
	{
		//for (int i = m_deferredSfxes.Count-1; i >= 0; --i)
		//{
		//	if (m_deferredSfxes[i].resumeTime > Time.realtimeSinceStartup)
		//	{
		//		LoadSfx(m_deferredSfxes[i].prefab);
		//		m_deferredSfxes.RemoveAt(i);
		//	}
		//}
		for (int i = 0; i < m_sfxes.Count; i++)
		{
			Sfx sfx = m_sfxes[i];

			if (sfx.state == Sfx.State.Unloaded)
				continue;

			// delay타임에 의해 resumeTime이 세팅된 sfx는 지연되어 active시킨다.
			if (sfx.resumeTime > 0)
			{
				// 이미 decay되었으면 active하는 대신 바로 삭제한다.
				if (sfx.state >= Sfx.State.Decayed)
				{
					SfxManager.UnloadSfx(sfx);
					continue;
				}
				if (sfx.resumeTime < (Time.time - sfx.m_startTime) * sfx._playbackSpeed)
				{
					sfx.resumeTime = 0;
					sfx.UpdateAttachment();
					sfx.gameObject.SetActive(true);
					sfx.SetPlaybackSpeed(sfx._playbackSpeed);
				}
			}
		}
#if UNITY_EDITOR
		if (_isAnimationMode != AnimationMode.InAnimationMode())
		{
			string funcName = AnimationMode.InAnimationMode() ? @"OnStartAnimationMode" : @"OnStopAnimationMode";
			Sfx[] containers = GameObject.FindObjectsByType(typeof(Sfx), UnityEngine.FindObjectsSortMode.InstanceID) as Sfx[];
			foreach (Sfx container in containers)
				container.BroadcastMessage(funcName, SendMessageOptions.DontRequireReceiver);

			_isAnimationMode = AnimationMode.InAnimationMode();
		}

		//if (Application.isEditor && Application.isPlaying && SfxAutoRun.testSfxes != null && Time.realtimeSinceStartup > 1f)
		//{
		//	foreach (SfxContainer c in SfxAutoRun.testSfxes)
		//	{
		//		NGUITools.SetActive(c.gameObject, true);
		//	}
		//	SfxAutoRun.testSfxes = null;
		//}
#endif
		//if (SfxFaderController.s_count <= 0)
		{
			//SfxScreenFader.GetInstance(SfxLayerType.ScreenFader0).SetColorNow(Color.clear);
			//SfxScreenFader.GetInstance(SfxLayerType.ScreenFader1).SetColorNow(Color.clear);
			// 페이드 연출이 연이어 있을 경우 깜박임이 생기므로
			// 페이더를 사용하지 않을 경우 즉시 투명해지는 대신 0.3초 동안에 사라지게 한다 /ukyang

			//int fader0Count = 0;
			//int fader1Count = 0;

			//foreach (SfxFaderController c in SfxFaderController.s_activeFaderControllers)
			//{
			//    if (c.m_layer == SfxLayerType.ScreenFader0)
			//        fader0Count++;
			//    else if (c.m_layer == SfxLayerType.ScreenFader1)
			//        fader1Count++;
			//}

			//if (fader0Count == 0)
			//    SfxScreenFader.GetInstance(SfxLayerType.ScreenFader0).StartFade(Color.clear, 0.0f, 0.3f);
			//if (fader1Count == 0)
			//    SfxScreenFader.GetInstance(SfxLayerType.ScreenFader1).StartFade(Color.clear, 0.0f, 0.3f);
		}

		//--SfxProxyController.StaticUpdateAllTargetObjects();
	}

	//static SfxManager s_instance;

	//static public SfxManager instance
	//{
	//    get
	//    {
	//        if (s_instance)
	//            return s_instance;

	//        s_instance = GameObject.FindFirstObjectByType(typeof(SfxManager)) as SfxManager;
	//        if (s_instance)
	//            return s_instance;

	//        GameObject go = new GameObject("SfxManager.Instance", typeof(SfxManager));
	//        s_instance = go.GetComponent<SfxManager>();
	//        //DontDestroyOnLoad(go);

	//        if(s_instance)
	//            return s_instance;

	//        throw new System.Exception("'Cannot Create SfxManager");
	//    }
	//}

	/*protected override */
	void OnEnable()
	{
		//base.OnEnable();
#if UNITY_EDITOR
		LoadToolOptions();
		if (m_forceUpdate)
		{
			EnableForceUpdateInEditMode(false);
			EnableForceUpdateInEditMode(true);
		}

		//ConnectPlaymodeStateChangedHandler();
#endif
	}

	void OnDisable()
	{
#if UNITY_EDITOR
		SaveToolOptions();
#endif
	}

	void OnApplicationQuit()
	{
		for (int i = 0; i < m_sfxes.Count; i++)
		{
			Sfx sfx = m_sfxes[i];
			if (sfx != null)
			{
				sfx.eventCallback = null;
				sfx.animEventCallback = null;
			}
		}
		UnloadAllSfxes();
	}


#if USE_SFX_DB_MGR
	public Sfx LoadSfxById(string sfxId, ISfxPool pool = null)
	{
		/*--
		string resPath = SfxDB.Inst.FindSfxPrefabName(sfxId);
		if (resPath == null)
		{
			FrDebug.Assert(false, "Cannot find sfxId: " + sfxId);
			return _CreateDummySfx();
		}
		Sfx sfxContainer = LoadSfxByResPath(resPath, pool);
		FrDebug.Assert(sfxContainer != null, "Invalid sfx path(or SfxContainer NOT attached): " + resPath);
		sfxContainer.m_sfxId = sfxId;
		return sfxContainer;
        --*/
		return null;
	}

	//public Sfx LoadSfxByResPath(string resPath)
	//{
	//	return LoadSfxResPath(resPath, 0, /*null, SfxAttachType.None, */null);
	//}


	public Sfx LoadSfxBySfxId(string sfxId, ISfxPool pool = null, SfxEventCallback cb = null)
	{
		/*--
		string resPath = SfxDB.Inst.GetSfxPrefabName(sfxId);
		return LoadSfxByResPath(resPath, pool, cb);
        --*/
		return null;
	}

	public Sfx LoadSfxByResPath(string resPath, ISfxPool pool = null, SfxEventCallback cb = null)
	{
		return LoadSfxResPath(resPath, 0, /*null, SfxAttachType.None, */pool, cb);
	}

	//public Sfx LoadSfxBySfxId(string sfxId, float timeout, GameObject target, SfxEventCallback cb)
	//{
	//	string resPath = SfxDB.Inst.GetSfxPrefabName(sfxId);
	//	SfxAttachType attachType = target ? SfxAttachType.FixedPos : SfxAttachType.None;
	//	return LoadSfxResPath(resPath, 0, target, attachType, cb);
	//}

	//public Sfx LoadSfxByResPath(string resPath, float timeout, GameObject target, SfxEventCallback cb)
	//{
	//	SfxAttachType attachType = target ? SfxAttachType.FixedPos : SfxAttachType.None;
	//	return LoadSfxResPath(resPath, 0, target, attachType, cb);
	//}

	public Sfx LoadSfxResPath(string resPath, float timeout, /*GameObject target, SfxAttachType targetAttachType, */ISfxPool pool, SfxEventCallback cb)
	{
		GameObject sfxGo = FrResources.Instance.Load(resPath, typeof(GameObject)) as GameObject;
		if (sfxGo == null)
		{
			FrDebug.Assert(false, "Invalid sfx path: " + resPath);
			return null;
		}
		Sfx prefab = sfxGo.GetComponent<Sfx>();
		if (prefab == null)
		{
			FrDebug.Assert(false, "Prefab exists. but it has NO SfxContainer: " + resPath);
			return null;
		}

		SfxUtil.Log("LoadSfx(): " + resPath);

		return LoadSfx(prefab, timeout, pool, cb);
	}
#endif

	public void DeferredLoadSfx(Sfx prefab, float deferTime)
	{
		m_deferredSfxes.Add(new Deferred(prefab, deferTime));
	}

	//public Sfx LoadSfx(Sfx prefab)
	//{
	//	return LoadSfx(prefab, 0, null, SfxAttachType.None, null);
	//}

	//public Sfx LoadSfx(Sfx prefab, SfxEventCallback cb)
	//{
	//	return LoadSfx(prefab, 0, null, SfxAttachType.None, cb);
	//}

	//public Sfx LoadSfx(Sfx prefab, float timeout, GameObject target, SfxEventCallback cb)
	//{
	//	SfxAttachType attachType = target ? SfxAttachType.FixedPos : SfxAttachType.None;
	//	return LoadSfx(prefab, timeout, target, attachType, cb);
	//}

	Dictionary<int, List<Sfx>> _sfxPool = new Dictionary<int, List<Sfx>>();
	Transform _sfxPoolRoot;

	public void PreLoadSkillSfx(Sfx prefab)
	{
		if (_sfxPoolRoot == null)
			_sfxPoolRoot = (new GameObject("SfxPoolRoot")).transform;

		int id = prefab.GetInstanceID();
		List<Sfx> sfxList;
		if (!_sfxPool.TryGetValue(id, out sfxList))
		{
			sfxList = new List<Sfx>();
			_sfxPool.Add(id, sfxList);
		}
		Sfx instance = Instantiate(prefab) as Sfx;
		instance.gameObject.SetActive(false);

		sfxList.Add(instance);

		instance.transform.parent = _sfxPoolRoot;
	}

	public Sfx LoadSfx(Sfx prefab, float timeout = 0, ISfxPool pool = null, SfxEventCallback cb = null)
	{
		if (true)//if (ClientViewConst._setupData._sfxOn)
		{
			if (!prefab)
				return null;

			bool forUi = (prefab.gameObject.layer == Layers.UI);
			Transform sfxRoot = GetSfxRoot(forUi, prefab.m_layerForWidgets);
			if (sfxRoot == null)
			{
				SfxUtil.Log("LoadSfx() - threre isn't the SfxRootObj: " + prefab.name);
				return null;
			}


			Sfx sfx = Instantiate(prefab) as Sfx;

			if (sfx == null)
			{
				SfxUtil.Log("LoadSfx() - cannot instantiate: " + prefab.name);
				return null;
			}

			sfx._relatedScene = SceneLoadingManager.Instance == null ? SceneId.None : SceneLoadingManager.Instance.GetCurrSceneId();

			sfx.m_name = prefab.name;
			sfx.runtimeCreated = true;
			sfx.eventCallback = cb;
			Vector3 scaleBackup = sfx.transform.localScale;
			sfx.transform.parent = sfxRoot;
			sfx.transform.localScale = scaleBackup;
			sfx.transform.localPosition = Vector3.zero;

			if (timeout > 0)
				sfx.SetDecayTime(timeout);

			if (pool == null)
			{
				sfx.Initialize();
			}
			else
			{
				sfx.pool = pool;
			}

			return sfx;
		}
#if USE_SFX_DB_MGR
		//else
		//{

		//    prefab = RbResources.Instance.Load("SFXs/Dummy/Dummy", typeof(SfxContainer)) as SfxContainer;
		//    SfxContainer sfxContainer = Instantiate(prefab) as SfxContainer;
		//    sfxContainer.eventCallback = cb;
		//    return sfxContainer;
		//}
#endif
	}

	void _UnloadSfx(Sfx sfx)
	{
		if (sfx != null)
			sfx.Unload();
	}

	static public void UnloadSfx(Sfx sfx)
	{
		if (SfxManager.Instance != null)
			SfxManager.Instance._UnloadSfx(sfx);
	}
	public void UnloadAllFontMove()
	{
		for (int i = m_sfxes.Count - 1; i >= 0; i--)
		{
			if (m_sfxes[i].isFontMove)
				_UnloadSfx(m_sfxes[i]);
		}
	}

	public void UnloadPopUpSfx(Sfx sfx)
	{
		if (sfx != null)
		{
			sfx.Unload();
		}
	}

	/// <summary>
	/// 현재 시간보다 최소 safeTime만큼 전에 실행된 모든 무한재생 SFX들을 Destroy함.
	/// </summary>
	/// <param name="safeTime"></param>

	public void UnloadAllInfiniteSfxes(float safeTime)
	{
		List<Sfx> sfxesClone = new List<Sfx>(m_sfxes);

		for (int i = 0; i < sfxesClone.Count; i++)
		{
			Sfx sfx = sfxesClone[i];
			if (!sfx)
				continue;

			if (sfx.runtimeCreated && sfx.IsInfiniteSfx() && sfx.GetLocalTime() > safeTime)
				sfx.Unload();
		}
	}

	public void UnloadAllSfxes(SceneId sceneId = SceneId.None)
	{
		List<Sfx> sfxesClone = new List<Sfx>(m_sfxes);

		for (int i = 0; i < sfxesClone.Count; i++)
		{
			Sfx sfx = sfxesClone[i];

			if (sfx)
			{
				if ((sceneId == SceneId.None || sceneId == sfx._relatedScene) && sfx._isDestorySceneLoading == true)
					sfx.Unload();
			}
		}
	}

	public Transform GetSfxRoot(bool for2D, GuiLayer defaultLayer = GuiLayer.Undefined)
	{
		if (for2D)
		{
			if (m_sfxRoot2D == null)
			{
				FrDebug.Assert(GuiManager.Instance._sfxSlot != null);
				m_sfxRoot2D = GuiManager.Instance._sfxSlot;
			}
			// 기본 SfxRoot2D는 RenderQ가 0이기 때문에 다른 RenderQ가 필요한 SFX인 경우는 Panel서브폴더를 만든다.
			if (defaultLayer > GuiLayer._RootUi)
			{
				Transform childRoot;
				if (m_sfxRootsForRQ.TryGetValue(3000 + (int)defaultLayer, out childRoot))
					return childRoot;

				string name = @"RQ" + (3000 + (int)defaultLayer);
				childRoot = m_sfxRoot2D.Find(name);
				if (childRoot == null)
				{
					UIPanel panel = NGUITools.AddChild<UIPanel>(m_sfxRoot2D.gameObject);
					panel.renderQueue = UIPanel.RenderQueue.StartAt;
					panel.startingRenderQueue = 3000 + (int)defaultLayer;
					panel.depth = (int)defaultLayer;
					childRoot = panel.transform;
					childRoot.name = name;
				}
				m_sfxRootsForRQ[3000 + (int)defaultLayer] = childRoot;
				return childRoot;
			}
			return m_sfxRoot2D;
		}
		else
		{
			if (m_sfxRoot3D)
				return m_sfxRoot3D;
			MainFrame mainFrame = MainFrame.Instance;
			if (mainFrame == null)
			{
				GameObject go = GameObject.Find(@"MainFrame");
				if (go != null)
					mainFrame = go.GetComponent<MainFrame>();
			}
			if (mainFrame != null)
				m_sfxRoot3D = mainFrame._sfx3dRoot;
			return m_sfxRoot3D;
		}
	}

	List<GameObject> m_editingSfxes = new List<GameObject>();
	public List<GameObject> GetEditingSfxes() { return m_editingSfxes; }

	struct Deferred
	{
		public Sfx prefab;
		public float resumeTime;
		public Deferred(Sfx prefab, float resumeTime) { this.prefab = prefab; this.resumeTime = resumeTime; }
	}
	List<Deferred> m_deferredSfxes = new List<Deferred>();
	List<Sfx> m_sfxes = new List<Sfx>();
	public List<Sfx> GetSfxes() { return m_sfxes; }

	public void RegisterEditingSfx(Sfx sfx)
	{
		m_editingSfxes.Add(sfx.gameObject);
	}
	public void UnregisterEditingSfx(Sfx sfx)
	{
		m_editingSfxes.Remove(sfx.gameObject);
	}

	public static void RegisterSfx(Sfx sfx)
	{
		// SfxManager는 editMode에서도 사용되기 때문에 editMode와 playMode전환시 발생하는 문제를 해결하기 위한 임시 방편으로 _instace의 유무를 체크
		if (_instance)
		{
			//Debug.Log(sfx.GetHashCode() + " Resistered to SfxManager.");
			_instance.m_sfxes.Add(sfx);
		}
	}

	public static void UnregisterSfx(Sfx sfx)
	{
		// SfxManager는 editMode에서도 사용되기 때문에 editMode와 playMode전환시 발생하는 문제를 해결하기 위한 임시 방편으로 _instace의 유무를 체크
		if (_instance)
		{
			//Debug.Log(sfx.GetHashCode() + " Removed from SfxManager.");
			_instance.m_sfxes.Remove(sfx);
		}
	}


	//public void RegItem(GameObject obj)
	//{
	//    //FrDebug.Log("RegItem:" + obj.name);
	//    //m_items.Add(obj);
	//}
	//public void UnregItem(GameObject obj)
	//{
	//    //FrDebug.Log("UnRegItem:" + obj.name);
	//    //m_items.Remove(obj);
	//}

	static public float s_timeDeltaInEditMode = 0;

#if UNITY_EDITOR
	void OnDrawGizmos()
	{
		//Camera cam = GameObject.FindFirstObjectByType(typeof(Camera)) as Camera;
		UIRoot uiRoot = (UIRoot.list.Count > 0) ? UIRoot.list[0] : null;

		if (uiRoot != null && s_showGuideBox)
		{
			//Rect rc = new Rect(0,0,cam.orthographicSize,cam.orthographicSize * cam.aspect);
			//Rect rc = new Rect(0, 0, m_gridWidth, m_gridHeight);
			//GUI.Button(new Rect(0, 0, 200, 100), "button");
			//GUI.Box(rc, "test");

			Gizmos.matrix = uiRoot.transform.localToWorldMatrix;// Matrix4x4.identity;
			Gizmos.color = Color.white;
			float hw = m_guideBoxWidth / 2f;
			float hh = m_guideBoxHeight / 2f;
			Gizmos.DrawLine(new Vector3(-hw, -hh, 0), new Vector3(hw, -hh, 0));
			Gizmos.DrawLine(new Vector3(-hw, hh, 0), new Vector3(hw, hh, 0));
			Gizmos.DrawLine(new Vector3(-hw, hh, 0), new Vector3(-hw, -hh, 0));
			Gizmos.DrawLine(new Vector3(hw, hh, 0), new Vector3(hw, -hh, 0));
			Gizmos.color = Color.grey;

			//Gizmos.DrawCube(new Vector3(0,0,0), new Vector3(110,110,110));
			Gizmos.DrawLine(new Vector3(0, -m_guideBoxHeight / 2f, 0), new Vector3(0, m_guideBoxHeight / 2f, 0));
			Gizmos.DrawLine(new Vector3(-m_guideBoxWidth / 2f, 0, 0), new Vector3(m_guideBoxWidth / 2f, 0, 0));
		}
	}
	static double s_prevTimeInEditMode = 0;

	//static public void ConnectPlaymodeStateChangedHandler()
	//{
	//	EditorApplication.playModeStateChanged -= s_ApplicationPlaymodeStateChangeCallback;
	//	EditorApplication.playModeStateChanged += s_ApplicationPlaymodeStateChangeCallback;
	//}

	//static void OnApplicationPlaymodeStateChange(PlayModeStateChange stateChange)
	//{
	//	FrDebug.Log("OnApplicationPlaymodeStateChange");
	//}

	static public void EnableForceUpdateInEditMode(bool enable)
	{
		if (enable)
		{
			s_prevTimeInEditMode = EditorApplication.timeSinceStartup;
			EditorApplication.update = System.Delegate.Combine(EditorApplication.update, s_updateCallback) as EditorApplication.CallbackFunction;
		}
		else
		{
			EditorApplication.update = System.Delegate.RemoveAll(EditorApplication.update, s_updateCallback) as EditorApplication.CallbackFunction;
			SfxManager.s_timeDeltaInEditMode = 0;
		}
	}

	static EditorApplication.CallbackFunction s_updateCallback = new EditorApplication.CallbackFunction(OnCallbackEditModeUpdate);
	//static System.Action<PlayModeStateChange> s_ApplicationPlaymodeStateChangeCallback = new EditorApplication.CallbackFunction(OnApplicationPlaymodeStateChange);

	static void OnCallbackEditModeUpdate()
	{
		if (Application.isPlaying)
			return;

		SfxManager.s_timeDeltaInEditMode = (float)(EditorApplication.timeSinceStartup - s_prevTimeInEditMode);
		s_prevTimeInEditMode = EditorApplication.timeSinceStartup;

		if (_instance)
			_instance.UpdateInEditMode();

		Sfx[] containers = GameObject.FindObjectsByType(typeof(Sfx), UnityEngine.FindObjectsSortMode.InstanceID) as Sfx[];
		foreach (Sfx container in containers)
			container.BroadcastMessage(@"UpdateInEditMode", SendMessageOptions.DontRequireReceiver);
	}
	public void LoadToolOptions()
	{
		m_forceUpdate = !EditorPrefs.GetBool(@"SfxEditor.DontForceUpdateInEditMode");
		m_guideBoxHeight = EditorPrefs.GetFloat(@"SfxEditor.GuideBoxHeight");
		m_guideBoxWidth = EditorPrefs.GetFloat(@"SfxEditor.GuideBoxWidth");
	}
	public void SaveToolOptions()
	{
		EditorPrefs.SetBool(@"SfxEditor.DontForceUpdateInEditMode", !m_forceUpdate);
		EditorPrefs.SetFloat(@"SfxEditor.GuideBoxHeight", m_guideBoxHeight);
		EditorPrefs.SetFloat(@"SfxEditor.GuideBoxWidth", m_guideBoxWidth);
	}
#endif

	public static SfxEventCallback eventCallback;
	public static SfxAnimEventCallback animEventCallback;

	public Camera FindCamera()
	{
		if (!m_camera)
			m_camera = GameObject.FindFirstObjectByType(typeof(Camera)) as Camera;
		return m_camera;
	}

	//public IEnumerator DestroyAfterFrame(GameObject go)
	//{
	//	yield return new WaitForEndOfFrame();
	//	Destroy(go);
	//}

	Sfx _dummySfx = null;
	Sfx _CreateDummySfx()
	{
		if (_dummySfx == null)
		{
			GameObject go = new GameObject(@"Dummy SFX", typeof(Sfx));
			_dummySfx = go.GetComponent<Sfx>();
		}
		return _dummySfx;
	}
}
