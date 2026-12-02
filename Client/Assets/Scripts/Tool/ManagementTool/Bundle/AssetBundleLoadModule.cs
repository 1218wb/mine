#pragma warning disable 0618 // obsolete feature
//#define DONT_USE_CACHE
//#define __BUNDLE_LOG__
//#define __UnitProject__
using UnityEngine;
using System.IO;
using System.Text.RegularExpressions;
using System.Collections;
using System.Collections.Generic;

#if UNITY_EDITOR
using UnityEditor;
using System.Runtime.Serialization.Formatters.Binary;
#endif

//public class AssetBundleLoadInfo
//{
//	public delegate void OnAssetBundleLoadCompleteDelegate();
//	public OnAssetBundleLoadCompleteDelegate m_FunOnAssetBundleLoadComplete = null;

//	public List<AssetBundleInfo> m_LoadAssetBundleList = new List<AssetBundleInfo>();

//	public void Clear()
//	{
//		m_FunOnAssetBundleLoadComplete = null;
//		m_LoadAssetBundleList.Clear();
//	}
//}

#if __UnitProject__
public class AssetBundleLoadModule : MonoSingleton<AssetBundleLoadModule>
#else
public class AssetBundleLoadModule : MonoBehaviour
#endif
{
#if! __UnitProject__
	static AssetBundleLoadModule _instance;
	public static AssetBundleLoadModule Instance { get { return _instance; } }
#endif

    //번들 관련 새로운 시스템
    public static AssetBundleMasterInfo _master = new AssetBundleMasterInfo();
    public static AssetBundleManifest m_AssetBundleManifest = null;

	const float EXPIRE_SECONDS = 60f;

	public class BundleInfo
	{
		/// <summary>
		///  씬로드 - LoadLevel() - 에 의해 로딩되는 번들 또는 종속 번들인 경우 해당 sceneName이 지정된다.
		///  sceneName이 지정된 번들은 LoadLevel()에 의해 다른 씬이 로드될 때, 일괄 unload된다.
		/// </summary>
		public string sceneName;

		/// <summary>
		/// Load()에 호출되는 최상단 번들인 경우 켜진다. 하지만 다른 번들의 종속 관계로 사용되는 순간 꺼진다.
		/// isTop이 켜진 번들은 캐쉬시간이 만료되면 unload가능상태가 된다. 
		/// unload가능상태인 번들은 좋은 기회를 봐서(씬로드 시점 또는 ui를 로딩하는 시점) 일괄 unload된다.
		/// </summary>
		public bool isTopLevelBundle;

		/// <summary>
		/// 캐쉬시간 만료 여부 판별을 위해 로딩시각 또는 액세스시각 저장.
		/// </summary>
		public float loadTime;

		public AssetBundle bundle = null;

		public string parentBundleKey = null;
		public bool IsExpired() { return loadTime + EXPIRE_SECONDS < Time.unscaledTime; }
	}

	public static Dictionary<string, BundleInfo> m_LoadAssetBundle = new Dictionary<string, BundleInfo>();
	
	bool _useBundle = false;
     
  	
	void Awake()
	{
		
#if !__UnitProject__
		ExceptionUtil.Throw(_instance == null, this.GetType().ToString() + @": Instance alreay exists.");
		_instance = this;
		MainFrame.OnMainFrameFacilityCreated(MainFrameFacilityFlags.AssetBundleLoadModule);
#endif
	}

	public void ResetContent()
	{
		UnLoadAllBundles();

		m_AssetBundleManifest = null;

		_master = new AssetBundleMasterInfo();
		_useBundle = false;
		AssetBundleConfig.ResetContent();
	}

	public bool GetUseBundle()
	{
		return _useBundle;
	}

	public void UnLoadAllBundles()
	{
		foreach (var entry in m_LoadAssetBundle)
			entry.Value.bundle.Unload(false);
		m_LoadAssetBundle.Clear();
	}

	public void OnSceneUnloaded()
	{
	}

	

	public void OnSceneLoadComplete(string sceneName)
	{
		// sceneName과 일치하지 않는 scene번들들을 모두 unload
		//_UnloadSceneMismatchBundles(sceneName);
		
		//_UnloadExpiredBundles();
	}
	public void OnMainUiLoadComplete()
	{
		//_UnloadExpiredBundles();
	}

	List<string> _willDelete = new List<string>();

	void _UnloadSceneMismatchBundles(string sceneName)
	{
		foreach (var entry in m_LoadAssetBundle)
		{
			BundleInfo info = entry.Value;

			if (info.sceneName != null && info.sceneName != sceneName 
				&& info.parentBundleKey == null)
			{
				_willDelete.Add(entry.Key);
				info.bundle.Unload(false);
				Debug.Log("<color=white>Unload Scene Mismatch Bundle: " + entry.Key + "</color>");
			}
		}

		foreach (string key in _willDelete)
			m_LoadAssetBundle.Remove(key);

		_willDelete.Clear();
	}

	void _UnloadExpiredBundles()
	{
		foreach (var entry in m_LoadAssetBundle)
		{
			BundleInfo info = entry.Value;

			if (info.isTopLevelBundle // TopLevel번들만 가능. 종속번들은 임의로 unload하면 안됨.
				&& info.sceneName == null // 씬관련 번들은 _UnloadSceneMismatchBundles()에 의해서만 unload됨.
				&& info.IsExpired()
				&& info.parentBundleKey == null
				)
			{
				info.bundle.Unload(false);
				_willDelete.Add(entry.Key);
				Debug.Log("<color=white>Unload Expired Bundle: " + entry.Key + "</color>");
			}
		}

		foreach (string key in _willDelete)
			m_LoadAssetBundle.Remove(key);

		_willDelete.Clear();
	}

	//public void UnLoadAssetBundle(string fullName)
	//{
	//	if (m_AssetBundleManifest == null)
	//	{
	//		AssetBundleFileInfo manifestfile = _master.bundleEntries[@"assets/assetbundlemanifest"];
	//		AssetBundle bundle = AssetBundle.LoadFromFile(manifestfile.GetLoadBundleFilePath());
	//		if(bundle == null)
	//			ExceptionUtil.Throw("Failed To Load:" + Path.GetFileName(manifestfile.GetLoadBundleFilePath()));
	//		m_AssetBundleManifest = bundle.LoadAsset(manifestfile.m_bundleName) as AssetBundleManifest;
	//		bundle.Unload(false);
	//	}

	//	string strLowerPathName = fullName.ToLower();
	//	string assetbundleKey = strLowerPathName.Substring(0, fullName.LastIndexOf('/'));
	//	string bundleName = strLowerPathName.Replace(assetbundleKey + @"/", @"");

	//	AssetBundleFileInfo file = null;

	//	if (_master.bundleEntries.ContainsKey(strLowerPathName))
	//	{
	//		file = _master.bundleEntries[strLowerPathName];
	//	}
	//	else if (_master.bundleEntries.ContainsKey(assetbundleKey))
	//	{
	//		file = _master.bundleEntries[assetbundleKey];
	//	}
	//	else if (_master.bundleEntries.ContainsKey(string.Format(@"{0}/{1}", strLowerPathName, bundleName)))
	//	{
	//		file = _master.bundleEntries[string.Format(@"{0}/{1}", strLowerPathName, bundleName)];
	//	}

	//	if (file == null)
	//	{
	//		return;
	//	}

	//	//1차로 번들목록에 있는지부터 검사한다
	//	if (m_LoadAssetBundle.ContainsKey(file.m_fileName))
	//	{
	//		//이미 로드한 번들이니까 쓰자
	//		if (m_LoadAssetBundle[file.m_fileName.ToLower()] != null)
	//		{
	//			m_LoadAssetBundle[file.m_fileName.ToLower()].Unload(true);
	//			m_LoadAssetBundle[file.m_fileName.ToLower()] = null;
	//			m_LoadAssetBundle.Remove(file.m_fileName.ToLower());

	//			return;
	//		}
	//	}

	//	return;
	//}

	//public void UnLoadLevel(string sName)
	//{
	//	string fullName = m_strLevelPath + sName;
	//	UnLoadAssetBundle(fullName);
	//}
	
	//bool _LoadBundleFile(AssetBundleInfo info)
	//{
	//	string strAssetBundleLocalPath = info.GetBundleLocalPath();

	//	if (!File.Exists(strAssetBundleLocalPath))
	//		return false;

	//	//using(FileStream fs = File.Open(strAssetBundleLocalPath, FileMode.Open))
	//	//{
	//	//	// 우리가 정의한 헤더 크기를 건너뛰고 로드.
	//	//	int bundleSize = (int)fs.Length - AssetBundleConfig.BundleFileHeaderSize;
	//	//	byte[] binary = new byte[bundleSize];
	//	//	fs.Seek(AssetBundleConfig.BundleFileHeaderSize, SeekOrigin.Begin);
	//	//	fs.Read(binary, 0, bundleSize);

	//	//	info.m_AssetBundle = AssetBundle.LoadFromMemory(binary);
	//	//}
	//	info.m_AssetBundle = AssetBundle.LoadFromFile(strAssetBundleLocalPath);
	//	return true;
	//}

	/// <summary>
	/// '에셋번들사용모드'로 전환한다.
	/// </summary>
	/// <param name="onComplete"></param>
	/// <param name="RequestList"></param>
	public void StartUsingBundle()
	{
		if (m_AssetBundleManifest == null)
			m_AssetBundleManifest = _LoadManifest();

		if (m_AssetBundleManifest == null)
		{
			GuiManager.Instance.ShowSystemMsgBox(null, "Failed to load the assetBundleManifest file.").SetResultCb(delegate(UiResult uiResult)
			{
				MainFrame.Instance.QuitApplication();
			});
			return;
		}
		_useBundle = true;
	}

	/// <summary>
	/// 에셋경로에 의해 번들에서 에셋을 로드한다.
	/// </summary>
	/// <param name="name">에셋경로</param>
	/// <param name="tryVarResSuffix">variation로딩 시도를 위한 리소스접미사. null이 아닌 접미사 문자열을 지정할 경우, 접미사를 붙인 경로를 우선 시도하게 된다.</param>
	public Object Load(string name, string tryVarResSuffix)
    {
		return Load(name, typeof(Object), tryVarResSuffix);
    }
	
	/// <summary>
	/// 에셋경로에 의해 번들에서 특정타입의 에셋을 로드한다.
	/// </summary>
	/// <param name="name">에셋경로</param>
	/// <param name="tryVarResSuffix">variation로딩 시도를 위한 리소스접미사. null이 아닌 접미사 문자열을 지정할 경우, 접미사를 붙인 경로를 우선 시도하게 된다.</param>
	public Object Load(string name, System.Type type, string tryVarResSuffix)
	{
        if(m_AssetBundleManifest == null)
        {
			m_AssetBundleManifest = _LoadManifest();
			if (m_AssetBundleManifest == null)
				ExceptionUtil.Throw("Failed To Load AssetBundleManifest.");
		}
        //FrDebug.Log("Bundle Load Name: " + name);

		string fullName = FrameworkConst.RESOURCE_ROOT_DIR + name;

		string strLowerPathName = fullName.ToLower();

		int lastSlash = fullName.LastIndexOf('/');
		string assetbundleKey = strLowerPathName.Substring(0, lastSlash);
		string resourceName = strLowerPathName.Substring(lastSlash + 1);
		if (resourceName.Length == 0)
			return null;

        AssetBundleFileInfo file = null;

		// 일반 번들은 이 키 형식이 가장 많으니 우선적으로 시도
		if (!_master.bundleEntries.TryGetValue(assetbundleKey, out file))
		{
			if (!_master.bundleEntries.TryGetValue(string.Format(@"{0}/{1}", strLowerPathName, resourceName), out file))
			{
				_master.bundleEntries.TryGetValue(strLowerPathName, out file);
			}
		}

        if (file == null)
            return null;

		// 종속번들 로딩
		string[] depNames = file.GetCachedBundleDependences();
        for (int i = 0; i < depNames.Length; i++)
			_LoadDependentBundle(depNames[i], file.bundleName, null);

#if DONT_USE_CACHE
		bool isNewLoaded = false;
#endif

		BundleInfo bundleInfo = null;
		if (m_LoadAssetBundle.TryGetValue(file.bundleName, out bundleInfo))
		{
			// 'bundleInfo.isTopLevelBundle'은 꺼져 있다고 해도  다시 켜지 않는다.

			// 만약 씬로딩에 사용된 종속번들인 경우 sceneName이 들어있다. 이를 지워버려 다음 씬로딩시 지워지지 않게 한다.
			bundleInfo.sceneName = null;
			// loadTime은 항상 갱신한다.
			bundleInfo.loadTime = Time.realtimeSinceStartup;
		}
		else
        {
            AssetBundle bundle = AssetBundle.LoadFromFile(file.GetLoadBundleFilePath());

            if (bundle != null)
            {
				bundleInfo = new BundleInfo() { bundle = bundle, isTopLevelBundle = true, loadTime = Time.realtimeSinceStartup, sceneName = null };

#if DONT_USE_CACHE
				isNewLoaded = true;
#else
				// 캐시목록에 추가한다.
				m_LoadAssetBundle.Add(file.bundleName, bundleInfo);
#endif
			}
			else
			{
				ExceptionUtil.Throw("Failed To Load:" + Path.GetFileName(file.GetLoadBundleFilePath()));
			}
		}

		if (file.sourceName == @"DB")
        {
			resourceName = resourceName + @".bytes";
        }

		UnityEngine.Object obj = null;

		if (tryVarResSuffix != null)
		{
			string resNameTry = resourceName + tryVarResSuffix;
			if (bundleInfo.bundle.Contains(resNameTry))
				obj = bundleInfo.bundle.LoadAsset(resNameTry.ToLower());
			if (obj == null)
				obj = bundleInfo.bundle.LoadAsset(resourceName.ToLower());
			return obj;
		}
		
		obj = bundleInfo.bundle.LoadAsset(resourceName.ToLower());

#if DONT_USE_CACHE
		if(isNewLoaded)
			bundleInfo.bundle.Unload(false);
#endif
		//if (_unloadBundleAlways)
		//{
		//	if (!SceneLoadingManager.Instance.IsLoadingSceneResources())
		//	{
		//		foreach (var entry in m_LoadAssetBundle)
		//			entry.Value.Unload(false);
		//		m_LoadAssetBundle.Clear();
		//	}
		//}

		return obj;
	}

	public AssetBundleRequest _LoadScene(string sceneName)
    {
		string fullName = FrameworkConst.SCENE_ROOT_DIR + sceneName;
        
        if (m_AssetBundleManifest == null)
        {
            AssetBundleFileInfo manifestfile = _master.bundleEntries[@"assets/assetbundlemanifest"];
            AssetBundle bundle = AssetBundle.LoadFromFile(manifestfile.GetLoadBundleFilePath());
			if(bundle == null)
				ExceptionUtil.Throw("Failed To Load:" + Path.GetFileName(manifestfile.GetLoadBundleFilePath()));
            m_AssetBundleManifest = bundle.LoadAsset(manifestfile.sourceName) as AssetBundleManifest;
        }

        string strLowerPathName = fullName.ToLower();
        string assetbundleKey = strLowerPathName.Substring(0, fullName.LastIndexOf('/'));
        string bundleName = strLowerPathName.Replace(assetbundleKey + @"/", @"");

        AssetBundleFileInfo file = null;

		if (!_master.bundleEntries.TryGetValue(string.Format(@"{0}/{1}", strLowerPathName, bundleName), out file))
		{
			if (!_master.bundleEntries.TryGetValue(assetbundleKey, out file))
			{
				_master.bundleEntries.TryGetValue(strLowerPathName, out file);
			}
		}

		// 종속번들 로딩
		string[] depNames = file.GetCachedBundleDependences();
        for (int i = 0; i < depNames.Length; i++)
			_LoadDependentBundle(depNames[i], file.bundleName, sceneName);

		BundleInfo bundleInfo = null;

		// 이미 존재하는 경우
		if (m_LoadAssetBundle.TryGetValue(file.bundleName, out bundleInfo))
		{
			// bundleInfo.isTopLevelBundle은 꺼져 있다고 해도  다시 켜지 않는다.

			// 씬로딩인 경우 기존 sceneName을 덮어 쓴다.
			if (sceneName != null)
				bundleInfo.sceneName = sceneName;
			// loadTime은 항상 갱신한다.
			bundleInfo.loadTime = Time.realtimeSinceStartup;
		}
		else // 새로 로딩
        {
            AssetBundle bundle = AssetBundle.LoadFromFile(file.GetLoadBundleFilePath());
			if (bundle != null)
				m_LoadAssetBundle.Add(file.bundleName, new BundleInfo() { bundle = bundle, isTopLevelBundle = true, loadTime = Time.realtimeSinceStartup, sceneName = sceneName });
			else
				ExceptionUtil.Throw("Failed To Load:" + Path.GetFileName(file.GetLoadBundleFilePath()));
        }

        return null;
    }

    void _LoadDependentBundle(string AssetBundleKey, string parentBundleKey, string sceneName = null)
    {
        //1차로 번들목록에 있는지부터 검사한다
		BundleInfo bundleInfo = null;
		if (m_LoadAssetBundle.TryGetValue(AssetBundleKey, out bundleInfo))
		{
			// 종속번들로 사용되는 경우 topLevel을 항상 끈다.
			bundleInfo.isTopLevelBundle = false;
			// 씬로딩인 경우 기존 sceneName을 덮어 쓴다.
			if (sceneName != null)
				bundleInfo.sceneName = sceneName;
			// loadTime은 항상 갱신한다.
			bundleInfo.loadTime = Time.realtimeSinceStartup;
			bundleInfo.parentBundleKey = parentBundleKey;
		}
		else
        {
            string path = string.Format(@"{0}Assets/{1}", AssetBundleConfig.m_LocalPath, AssetBundleKey);

            AssetBundle bundle = AssetBundle.LoadFromFile(path);

			if (bundle != null)
			{
				// 목록에 추가한다.
				m_LoadAssetBundle.Add(AssetBundleKey, new BundleInfo() { bundle = bundle, parentBundleKey = parentBundleKey, isTopLevelBundle = false, loadTime = Time.realtimeSinceStartup, sceneName = sceneName });
			}
			else
			{
				ExceptionUtil.Throw("Failed To Load:" + Path.GetFileName(path));
			}
        }
    }

	//public void DependenciesBundleUnLoad(string AssetBundleKey)
	//{
	//	//1차로 번들목록에 있는지부터 검사한다
	//	if (m_LoadAssetBundle.ContainsKey(AssetBundleKey))
	//	{
	//		string path = string.Format(@"{0}Assets/{1}", AssetBundleConfig.m_LocalPath, AssetBundleKey);

	//		//혹시모르니 디펜더시 확인합시당
	//		string[] temp = m_AssetBundleManifest.GetAllDependencies(path);

	//		//관련된 번들을 쭈루룩 로드한다.
	//		for (int i = 0; i < temp.Length; i++)
	//		{
	//			DependenciesBundleUnLoad(temp[i]);
	//		}

	//		m_LoadAssetBundle[AssetBundleKey].Unload(false);
	//		m_LoadAssetBundle[AssetBundleKey] = null;
	//		m_LoadAssetBundle.Remove(AssetBundleKey);
	//	}
	//}

	private static AsyncOperation SimulatedLoadLevel(string fullName)
	{
#if UNITY_EDITOR
		return EditorApplication.LoadLevelAsyncInPlayMode(fullName + ".unity");
#else
		return null;
#endif
//		AsyncOperation _async = null;


//#if UNITY_EDITOR
//		//*
//		// 리소스 
//		if (m_AssetBundleMgr.m_ResourceList.Count == 0)
//		{
//			if (File.Exists(AssetBundleInfoMgr.GetMasterFilePathInProject(AssetBundleConfig.INITIAL_BUNDLE_VERSION, @"current")) == true)
//			{
//				byte[] fileContent = File.ReadAllBytes(AssetBundleInfoMgr.GetMasterFilePathInProject(AssetBundleConfig.INITIAL_BUNDLE_VERSION, @"current"));
//				FileStream file = File.Open(AssetBundleInfoMgr.GetBundleFileListPathInProject(AssetBundleConfig.INITIAL_BUNDLE_VERSION, @"current"), FileMode.Open);
//				BinaryFormatter bf = new BinaryFormatter();

//				if (fileContent.Length > 0)
//				{
//					//--MemoryStream deserialize = new MemoryStream(fileContent);
//					m_AssetBundleMgr = (AssetBundleInfoMgr)bf.Deserialize(file);
//					file.Close();
//				}
//			}
//		}

//		string strLowerPathName = fullName.ToLower();

//		if (m_AssetBundleMgr.m_ResourceList.ContainsKey(strLowerPathName) == false)
//		{
//			FrDebug.Warning("not exists resource in assetbundle : " + fullName);
//			return null;
//		}

//		AssetBundleResourceInfo resourceInfo = m_AssetBundleMgr.m_ResourceList[strLowerPathName];

//		if (resourceInfo == null)
//		{
//			FrDebug.Warning("resource null in assetbundle : " + fullName);
//			return null;
//		}

//		string szResourceName = resourceInfo.m_szResourcePath + resourceInfo.m_szResourceName;

//		_async = EditorApplication.LoadLevelAsyncInPlayMode(szResourceName);

//#endif
//		return _async;
	}

	public AsyncOperation LoadScene(string sceneName)
	{
		_LoadScene(sceneName);

		return ObsoleteUtil.Application_LoadLevelAsync(sceneName);

	}

	public static AsyncOperation LoadLevelLocal(string name)
	{
		AsyncOperation _async = null;

		string fullName = FrameworkConst.SCENE_ROOT_DIR + name;
		
		DirectoryInfo path = new DirectoryInfo(Path.GetDirectoryName(fullName));

		if (Directory.Exists(path.FullName) == false)
			return null;

		// simulate 확인
		_async = SimulatedLoadLevel(fullName);

		if (_async != null)
			return _async;

		// 패치 리스트에 씬 파일이 없을 경우 강제로 동작시킴
#if UNITY_EDITOR
		string strSceneFileName = fullName + @".unity";
		_async = EditorApplication.LoadLevelAsyncInPlayMode(strSceneFileName);
#endif
		return _async;
	}

	// 전체 로딩 
	//public List<string> GetDependencies(string strAssetBundleKey)
	//{
	//	List<string> strDependencies = new List<string>();

	//	if (m_AssetBundleMgr.m_Dependencies.ContainsKey(strAssetBundleKey) == true)
	//	{
	//		List<string> strBundleKeys = m_AssetBundleMgr.m_Dependencies[strAssetBundleKey];
			
	//		// 여기서 죽는 경우가 생기는데, 디펜던시 리스트가 null 인경우는 번들 빌드시 dependecies에서 없애야한다
	//		if (strBundleKeys != null)
	//		{
	//			strBundleKeys.ForEach(s => strDependencies.Add(s));
	//		}	
	//	}
		
	//	return strDependencies;
	//}

	// 개발자용 유틸리티.
	public string ConvertBundleKeyToPathName(string bundleKey)
	{
		AssetBundleFileInfo fileInfo;
		if (_master.bundleEntries.TryGetValue(bundleKey, out fileInfo))
		{
			return fileInfo.bundleDir + "/" + fileInfo.sourceName;
		}
		foreach (var entry in _master.bundleEntries)
		{
			if (entry.Value.bundleName == bundleKey)
				return entry.Value.bundleDir + "/" + entry.Value.sourceName;
		}
		return string.Empty;
	}


	AssetBundleManifest _LoadManifest()
	{
		AssetBundleFileInfo manifestfile = _master.bundleEntries[@"assets/assetbundlemanifest"];
		AssetBundle bundle = AssetBundle.LoadFromFile(manifestfile.GetLoadBundleFilePath());
		if (bundle == null)
			return null;
		AssetBundleManifest obj = bundle.LoadAsset(manifestfile.sourceName) as AssetBundleManifest;
		bundle.Unload(false);
		return obj;
	}
}