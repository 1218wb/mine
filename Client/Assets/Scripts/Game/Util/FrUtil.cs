#pragma warning disable 0618 // obsolete feature
//#define USE_JSONFX
#define NO_CHECK_LOCALIZE // localize helper툴의 '로컬라이즈 안된 텍스트가 검색'에서 제외시킨다.
#if USE_JSONFX
using JsonFx.Json;
#else
using Newtonsoft.Json;
#endif
#if UNITY_EDITOR
using UnityEditor;
using UnityEditor.SceneManagement;
#endif
using UnityEngine;
using System.Collections;
using System.IO;
using System.Text;
using Holoville.HOTween;
using System.Collections.Generic;
using UnityEngine.SceneManagement;
using System.Security.Cryptography;
using System.Text.RegularExpressions;
using Basis.CDB;
using UnityEngine.Networking;

public static class LogColorTag // 현재 mono버전에선 enum 디폴트 인자가 컴파일 에러가 나기 때문에 할 수 없이 정수형으로.
{
	public const int None = -1;

	// 컬러값 볼려면 : http://docs.unity3d.com/Manual/StyledText.html
	public const int Black = 0;
	public const int Blue = 1;
	public const int Brown = 2;
	public const int Cyan = 3;
	public const int DarkBlue = 4;
	public const int Green = 5;
	public const int Grey = 6;
	public const int LightBlue = 7;
	public const int Lime = 8; // #00ff00
	public const int Magenta = 9;
	public const int Maroon	= 10;
	public const int Navy	= 11;
	public const int Olive	= 12;
	public const int Orange = 13;
	public const int Purple = 14;
	public const int Red = 15;
	public const int Silver = 16;
	public const int Teal = 17;
	public const int White = 18;
	public const int Yellow = 19;
}

public static class LogColorTagText
{
	public static string[] values = { "black", "blue", "brown", "cyan", "darkblue", "green",  "grey", "lightblue", "lime", "magenta", "maroon", "navy", "olive", "orange", "purple", "red", "silver",  "teal", "white", "yellow" };
}

public static class FrUtil 
{
	static System.Random _random = new System.Random();

	static FrUtil()
	{
	}

	static public int NextRandomInt(int maxVal)
	{
		return _random.Next(maxVal);
	}

	static public void CopyTransform(Transform dst, Transform src)
	{
	   dst.localPosition = src.localPosition;
	   dst.localRotation = src.localRotation;
	   dst.localScale = src.localScale;
	}
	static public void ResetLocalTransform(GameObject go, bool resetScale = true)
	{
		ResetLocalTransform(go.transform, resetScale);
	}
	static public void ResetLocalTransform(Transform t, bool resetScale = true)
	{
		t.localPosition = Vector3.zero;
		t.localRotation = Quaternion.identity;
		if(resetScale) t.localScale = Vector3.one;
	}

	static public void test()
	{
		FrDebug.Log(ObjToJson("test"));
	}

	static public string ExtractResPath(string assetPath)
	{
		if (assetPath.StartsWith("Assets", System.StringComparison.OrdinalIgnoreCase))
			assetPath = assetPath.Substring(7);

		int dot = assetPath.LastIndexOf('.');
		if (dot != -1)
			return assetPath.Substring(0, dot);
		return assetPath;
	}

	/// <summary>
	/// Scene내에서 gameObject의 경로를 '/'구분 문자열 형식으로 만들어 리턴한다.
	/// root가 지정되어 있으면 root로부터의 경로를, null이면 최상단 gameObject로부터의 경로를 리턴한다.
	/// </summary>
	static public string GetPathInScene(GameObject root, GameObject go, bool slashAtFirst = true)
	{
		if (go == null) return "";
		if (go == root)
			return slashAtFirst ? "/" : string.Empty;

		string path = go.name;
		Transform t = go.transform.parent;
		Transform tRoot = (root == null) ? null : root.transform;
		
		while (t != null && t != tRoot)
		{
			path = t.gameObject.name + "/" + path;
			t = t.parent;
		}
		if (slashAtFirst)
			return "/" + path;
		else
			return path;
	}
	static public string GetPathInScene(GameObject go, bool slashAtFirst = true)
	{
		return GetPathInScene(null, go, slashAtFirst);
	}

	static public string GetRelPathInScene(GameObject rootGo, GameObject go, bool includeRootGoName)
	{
		if (go == rootGo) return includeRootGoName ? rootGo.name : "";
		string path = go.name;
		Transform t = go.transform.parent;
		Transform tRoot = rootGo.transform;
		while (t != null && t != tRoot)
		{
			path = t.gameObject.name + "/" + path;
			t = t.parent;
			if (t == tRoot)
				break;
		}
		if (includeRootGoName)
			return rootGo.name + "/" + path;
		else
			return path;
	}


	static public bool HasCollider(GameObject go)
	{
		if (!go)
			return false;
		if (go.GetComponent<Collider>() == null && go.GetComponent<Collider2D>() == null)
			return false;
		return true;
	}

	/// <summary>
	/// RenderQueue가 Autometic타입이 아닌 첫 부모 panel을 찾는다.
	/// </summary>
	public static UIPanel FindRenderQueueStartingParentPanel(UIPanel panel)
	{
		Transform t = panel.transform;
		UIPanel lastPanel = panel;
		for (; ; )
		{
			UIPanel isPanel = t.GetComponent<UIPanel>();
			if (isPanel)
			{
				if (isPanel.renderQueue != UIPanel.RenderQueue.Automatic)
					return isPanel;
				lastPanel = isPanel;
			}
			Transform parent = t.parent;
			if (parent == null)
				break;
			t = parent;
		}
		return lastPanel;
	}

	static public string GetAssetPathFromFullPath(string fullPath)
	{
		int pos = fullPath.IndexOf("Assets/");
		if (pos == -1)
			pos = fullPath.IndexOf("Assets\\");
		if (pos == -1)
			return null;
		
		string assetPath = fullPath.Substring(pos);
		assetPath = assetPath.Replace('\\', '/');
		bool isDirectory = new DirectoryInfo(fullPath).Exists;
		if (isDirectory && assetPath.Length > 0 && assetPath[assetPath.Length - 1] != '/')
			assetPath += '/';
		return assetPath;
	}

	static public string GetLastSegmentFromPath(string path)
	{
		int pos = path.LastIndexOf('/');
		if(pos == -1)
			return path;
		if (pos == path.Length - 1) // 마지막문자가 '/'인 경우 다시 찾는다
		{
			int pos2 = path.LastIndexOf('/', pos - 1);
			if(pos2 == -1)
				return path.Substring(0, pos);
			else
				return path.Substring(pos2 + 1, pos - pos2 - 1);
		}
		return path.Substring(pos + 1);
	}

	static public void ClearScene()
	{
		if (Application.isPlaying)
			ObsoleteUtil.Application_LoadLevel("Empty");
		else
		{
			while (true)
			{
				GameObject rootObj = (GameObject)UnityEngine.Object.FindFirstObjectByType(typeof(GameObject));
				if (rootObj == null)
					break;
				GameObject.DestroyImmediate(rootObj);
			}
		}
	}

	public static bool HasBomUTF8(byte[] bytes)
	{
		if (bytes.Length >= 3 && bytes[0] == 0xEF && bytes[1] == 0xBB && bytes[2] == 0xBF)
			return true;
		return false;
	}

	static public T LoadJsonSettings<T>(string name)
	{
		string path = ResourcesPath.GetSettingsPath(name);
		return LoadJsonFile<T>(path);
	}

	static public object LoadJsonSettings(string name)
	{
		string path = ResourcesPath.GetSettingsPath(name);
		return LoadJsonFile(path);
	}

	static public T LoadJsonFile<T>(string path)
	{
		string s = LoadTextFile(path);
		return JsonToObj<T>(s);
	}

	static public object LoadJsonFile(string path, bool forceNonBundle=false)
	{
		string s = LoadTextFile(path, forceNonBundle);
		return JsonToObj<object>(s);
	}

	static public string LoadTextFile(string path, bool forceNonBundle=false)
	{
		TextAsset textAsset = (forceNonBundle ? Resources.Load(path, typeof(TextAsset)) : FrResources.Instance.Load(path, typeof(TextAsset))) as TextAsset;
		int offset = FrUtil.HasBomUTF8(textAsset.bytes) ? 3 : 0;
		string s = Encoding.UTF8.GetString(textAsset.bytes, offset, textAsset.bytes.Length - offset);
		return s;
	}
	static public T LoadSettingsByName<T>(string name) where T: class
	{
		string path = ResourcesPath.GetSettingsPath(name);
		GameObject obj = FrResources.Instance.Load(path, typeof(GameObject)) as GameObject;
		return obj == null ? null : obj.GetComponent<T>();
	}
	static public GameObject InstantiateSettingsByName(string name, Transform parentT = null)
	{
		string path = ResourcesPath.GetSettingsPath(name);
		return InstantiatePrefab(path, parentT);
	}
	static public GameObject InstantiatePrefabByName(string name, Transform parentT = null)
	{
		string path = ResourcesPath.GetMiscPrefabPath(name);
		return InstantiatePrefab(path, parentT);
	}
	static public GameObject InstantiatePrefab(string path, Transform parentT = null, bool resetLocalPosAndRot = true)
	{
		FrDebug.Assert(string.IsNullOrEmpty(path) == false);

		UnityEngine.Object obj = FrResources.Instance.Load(path, typeof(GameObject));
		ExceptionUtil.Throw(obj != null, "Could not load prefab : " + path);
		
		GameObject go = resetLocalPosAndRot 
									? UnityEngine.Object.Instantiate(obj, Vector3.zero, Quaternion.identity) as GameObject
									: UnityEngine.Object.Instantiate(obj) as GameObject;

		if (parentT != null)
		{
			go.transform.parent = parentT;
			
		}
		if (resetLocalPosAndRot)
		{
			go.transform.localPosition = Vector3.zero;
			go.transform.localScale = Vector3.one;
		}
		go.transform.localScale = Vector3.one;
		
		return go;
	}

	public static Coroutine WaitForSeconds(MonoBehaviour mb, float waitTime, CallbackType cb)
	{
		if (waitTime == 0)
		{
			cb();
			return null;
		}
		else
			return mb.StartCoroutine(_WaitForSeconds(waitTime, cb));
	}
	static IEnumerator _WaitForSeconds(float waitTime, CallbackType cb)
	{
		yield return new WaitForSeconds(waitTime);
		cb();
	}

	public static Coroutine WaitForEndOfFrame(MonoBehaviour mb, CallbackType cb)
	{
		return mb.StartCoroutine(_WaitForEndOfFrame(cb));
	}
	static IEnumerator _WaitForEndOfFrame(CallbackType cb)
	{
		yield return new WaitForEndOfFrame();
		cb();
	}

	public static bool IsSameOrSubclass(System.Type baseType, System.Type testType)
	{
		return testType.IsSubclassOf(baseType)
			   || testType == baseType;
	}

	public static void EnableAllChildTweeners(GameObject go)
	{
		if(go == null)
			return;
		UITweener[] tweeners = go.GetComponentsInChildren<UITweener>(true);
		for (int i = 0; i < tweeners.Length; i++)
			tweeners[i].enabled = true;
	}

	/**
	 * 누적 테이블에서 diceVal에 해당하는 인덱스를 찾는다.
	 * Arrays.binarySearch()와 다른 점은 연속된 같은 값 구간은 결과에서 제외된다는 점이다.
	 * 
	 * Arrays.binarySearch의 한가지 단점은 연속된 같은 값이 존재하는 경우 원하는 인덱스를 찾지 못하는데에 있다
	 *  예로, 기회값이 [2,0,0,0,2]라면 accumTable로 입력되는 누적테이블은 [2,2,2,2,4]이며,  이때 diceVal = 2 라고 가정하면
	 *  인덱스 4을 반환하면 좋겠지만(기회값이 0인 인덱스를 제외하고 인덱스0, 또는 인덱스 4 중에서 선택되어 햐므로) 
	 *  binarySearch의 특징상 중간점인 인덱스2를 리턴한다.
	 *  		
	 *  결과적으로 기회값이 zero인 인덱스를 리턴하는 오류가 생긴다.
	 *  		
	 *  이것을 보완하기 위해 Arrays.binarySearch의 결과값에 해당하는 index로부터, 
	 *  현재 값과 다른 값이 나올때까지 누적테이블상에서 전진한다. 
	 *   
	 * @param accumTable
	 * @param diceVal
	 * @return
	 */
	public static int BinarySearchEx(int[] accumTable, int diceVal)
	{
		int idx0 = System.Array.BinarySearch(accumTable, diceVal);
		if (idx0 < 0)
			return -idx0 - 1;

		// 다음 인덱스 값과 같은 값인 동안 계속 전진!
		int idx = idx0;
		while (idx < accumTable.Length - 1 && accumTable[idx] == accumTable[idx + 1])
		{
			idx++;
		}
		if (idx < accumTable.Length - 1)
			return idx + 1;

		// 찾지 못했으면 idx0에서부터 후퇴!

		idx = idx0;
		while (idx > 0 && accumTable[idx] == accumTable[idx - 1])
		{
			idx--;
		}
		return idx;
	}

	public static string ObjToJson(object obj, bool prettyPrint = false)
	{
#if USE_JSONFX
		if (prettyPrint)
		{
			JsonWriterSettings jwsetting = new JsonWriterSettings();
			jwsetting.PrettyPrint = true;
			StringBuilder sb = new StringBuilder();
			JsonWriter writer = new JsonWriter(sb, jwsetting);
			writer.Write(obj);

			return sb.ToString();
		}
		else
		{
			return JsonWriter.Serialize(obj);
		}
#else
		return JsonConvert.SerializeObject(obj, prettyPrint ? Formatting.Indented : Formatting.None);
#endif
	}
	public static T JsonToObj<T>(string json)
	{
#if USE_JSONFX
		return JsonReader.Deserialize<T>(json);
#else
		return JsonConvert.DeserializeObject<T>(json);
		//object value = JsonConvert.DeserializeObject(json);
		//return (value is T) ? (T)value : default(T);
#endif
		
	}

	public static object JsonToObj(string json, System.Type type)
	{
#if USE_JSONFX
		return JsonReader.Deserialize(json, type);
#else
		return JsonConvert.DeserializeObject(json, type);
#endif
	}


	static Google.Protobuf.JsonFormatter _protobufJsonFormatter = new Google.Protobuf.JsonFormatter(new Google.Protobuf.JsonFormatter.Settings(true, Google.Protobuf.Reflection.TypeRegistry.Empty));

	public static string ProtoMsgToJson(Google.Protobuf.IMessage msg)
	{
#if UNITY_EDITOR
		//il2cpp에선 동작하지 않는다.
		return _protobufJsonFormatter.Format(msg);
#else
		return JsonConvert.SerializeObject(msg);
#endif
	}

	public static string ToRGBHex(Color32 color)
	{
		return string.Format("{0:X2}{1:X2}{2:X2}", color.r, color.g, color.b);
	}

	/// <summary>
	/// 씬에 존재하는 적절한 AudioListener를 생성하여 리턴한다.
	/// 
	/// 이슈: 상황에 따라 AudioListener를 항상 1개만 유지해야 하는데 현재 적절한 솔루션이 없다. 현재 위치에 따른 3DSound를 플레이하는 일은 없으므로
	/// Mainframe에 생성된 AudioListener만을 사용하도록 한다. Prefab에 포함된 camera에 attach된 Listener를 발견하면 disable화 시켜주세요. /ukyang 2015.6.15
	/// </summary>
	public static AudioListener CheckAudioListener(out bool isTempListener)
	{
		isTempListener = false;

		MainFrame mainFrame = MainFrame.Instance;
		if (mainFrame == null)
			return null;
		return mainFrame.gameObject.GetComponent<AudioListener>();

		/**
		AudioListener listener = null;// GameObject.FindFirstObjectByType(typeof(AudioListener)) as AudioListener;

		//if (listener != null)
		//	return listener;

		Camera cam = null;
		if (MainFrame.Instance != null)
		{
			cam = MainFrame.Instance.GetWorldCamera();
			if (cam == null)
			{
				// world cam이 없는 경우 MainFrame에 임시로 붙인다.
				MainFrame mainFrame = MainFrame.Instance;
				if (mainFrame == null)
					return null;
				listener = mainFrame.gameObject.GetComponent<AudioListener>();

				if(listener == null)
					listener = mainFrame.gameObject.AddComponent<AudioListener>();
				isTempListener = true;
				return listener;
			}

			listener = cam.GetComponent<AudioListener>();

			if(listener == null)
				listener = cam.gameObject.AddComponent<AudioListener>();

			if (listener != null)
				return listener;
		}
		else
		{
			cam = Camera.main;
			if (cam == null)
				cam = GameObject.FindFirstObjectByType(typeof(Camera)) as Camera;
			if (cam != null)
				listener = cam.gameObject.AddComponent<AudioListener>();

			if(listener != null)
				return listener;
		}

		return GameObject.FindFirstObjectByType(typeof(AudioListener)) as AudioListener;
		**/
	}

	public static void SaveScreenshot()
	{
		string dir = Application.dataPath + "/../Screenshots";
		if (Directory.Exists(dir) == false)
			Directory.CreateDirectory(dir);

		string fileName = Path.GetFullPath(string.Format("{0}/FR_{1}.png", dir,	System.DateTime.Now.ToString("yyyy-MM-dd_HH-mm-ss")));

		ScreenCapture.CaptureScreenshot(fileName);

		FrDebug.Log("Screenshot Saved: " + fileName);
	}

	public static bool CanStartOfflineMode()
	{
		// 타이틀 씬이 아닌 경우 offline시작가능
		if (!SceneLoadingManager.GetLoadedSceneName().Contains("TitleScene"))
		{
			FrDebug.Log("CanStartOffline reason1");
			return true;
		}
		// 타이틀 씬이라도 SceneConfig 오브젝트가 없으면 offline시작가능
		GameObject go = GameObject.Find("SceneConfig");
		if (go == null)
		{
			FrDebug.Log("CanStartOffline reason2");
			return true;
		}
		if (!go.GetComponent<SceneConfig>().enabled)
		{
			FrDebug.Log("CanStartOffline reason3");
			return true;
		}
		return false;
	}

	
	public static GameObject AddChild(GameObject parent, string name = null)
	{
		GameObject go = NGUITools.AddChild(parent, false);
		
		UiCtrl ui = go.GetComponent<UiCtrl>();
		if (ui != null)
			ui._Init();

		if (name != null)
			go.name = name;

		return go;
	}
	public static T AddChild<T>(GameObject parent, string name = null) where T : Component
	{
		GameObject go = AddChild(parent, name);

		UiCtrl ui = go.GetComponent<UiCtrl>();
		if (ui != null)
			ui._Init();

		if (name == null)
			go.name = NGUITools.GetTypeName<T>();

		return go.AddComponent<T>();
	}

	public static GameObject AddChild(GameObject parent, GameObject prefab)
	{
		GameObject go = NGUITools.AddChild(parent, prefab);
		go.SetActive(true);
		UiCtrl ui = go.GetComponent<UiCtrl>();
		if (ui != null)
			ui._Init();

		return go;
	}

	static public T FindInParents<T>(GameObject go) where T : Component
	{
		return NGUITools.FindInParents<T>(go);
	}

	public static Transform FindChildRecursively(Transform parent, string name)
	{
		if (parent.name.Equals(name)) return parent;
		foreach (Transform child in parent)
		{
			Transform result = FindChildRecursively(child, name);
			if (result != null) return result;
		}
		return null;
	}

	public static T FindTypeInScene<T>(string name) where T : Component
	{
		Object[] objs = GameObject.FindObjectsByType(typeof(T), UnityEngine.FindObjectsSortMode.InstanceID);
		for (int i = 0; i < objs.Length; i++)
			if (objs[i].name == name)
				return objs[i] as T;
		return null;
	}

	public static void RemoveNulls(List<Tweener> list)
	{
		if (list != null)
		{
			for (int i = list.Count - 1; i >= 0; i--)
			{
				if (list[i] == null)
					list.RemoveAt(i);
			}
		}
	}

	public static void SafeKill(List<Tweener> objList)
	{
		if (objList != null)
		{
			for (int i = 0; i < objList.Count; i++)
				if (objList[i] != null)
					objList[i].Kill();
			objList.Clear();
		}
	}
	public static void SafeKill(ref Tweener obj)
	{
		if (obj != null)
		{
			obj.Kill();
			obj = null;
		}
	}

	public static bool IsAncestor(GameObject child, GameObject ancestorTest)
	{
		Transform t = child.transform.parent;
		while (t != null)
		{
			if (t.gameObject == ancestorTest)
				return true;
			t = t.parent;
		}
		return false;
	}


	public static void ChangeGameObjectLayersRecursively(Transform trans, int layer)
	 {
		 trans.gameObject.layer = layer;
		 foreach(Transform child in trans)
		 {
			 child.gameObject.layer = layer;
			 ChangeGameObjectLayersRecursively(child, layer);
		 }
	 }

	public static Rect RectClamp(Rect rc, Rect clamper)
	{
		Rect ret = new Rect();
		ret.xMin = Mathf.Max(rc.xMin, clamper.xMin);
		ret.yMin = Mathf.Max(rc.yMin, clamper.yMin);
		ret.xMax = Mathf.Min(rc.xMax, clamper.xMax);
		ret.yMax = Mathf.Min(rc.yMax, clamper.yMax);
		return ret;
	}

	public static void SetDirty(Object target)
	{
#if UNITY_EDITOR
		SetDirty(target, true);
#endif
	}
	public static void SetDirty(Object target, bool setSceneDirty)
	{
#if UNITY_EDITOR
		EditorUtility.SetDirty(target);

		if (setSceneDirty)
		{
			if (PrefabType.Prefab == PrefabUtility.GetPrefabType(target))
				return;
			Scene currScene = EditorSceneManager.GetActiveScene();
			if(!Application.isPlaying)
				EditorSceneManager.MarkSceneDirty(currScene);
		}
#endif
	}

	public static void SetActive(GameObject go, bool value)
	{
		if (go) go.SetActive(value);
	}

	public static void SetActive(Component compo, bool value)
	{
		if (compo) compo.gameObject.SetActive(value);
	}
	public static void SetActiveEx(this GameObject go, bool value)
	{
		if (go) go.SetActive(value);
	}

	public static void SetActiveEx(this Component compo, bool value)
	{
		if (compo) compo.gameObject.SetActive(value);
	}

	//public static string GetDefaultAccountNameForEditor()
	//{
	//	if (string.IsNullOrEmpty(DeveloperConfig.Instance.loginId))
	//		return System.Environment.MachineName;
	//	else
	//		return DeveloperConfig.Instance.loginId;
	//}

	//static VersionInfo _versionInfo = null;

	//public static VersionInfo GetVersionInfo()
	//{
	//	if (_versionInfo == null)
	//	{
	//		string json = LoadTextFile("VersionInfo", true);
	//		_versionInfo = (VersionInfo)FrUtil.JsonToObj<VersionInfo>(json);
	//	}
	//	return _versionInfo;
	//}
	//public static string GetVersionSimpleText()
	//{
	//	VersionInfo versionInfo = GetVersionInfo();
	//	return string.Format("{0}.{1}.{2}", versionInfo.major, versionInfo.minor / 10, versionInfo.minor %10);
	//}

	public static string GetMD5HashString(byte[] bytes)
	{
		MD5CryptoServiceProvider md5 = new MD5CryptoServiceProvider();
		byte[] hash = md5.ComputeHash(bytes);
		StringBuilder sb = new StringBuilder();
		for (int i = 0; i < hash.Length; i++)
			sb.Append(hash[i].ToString("X2"));
		return sb.ToString();
	}

	/// <summary>
	/// 어떤 property getter를 리턴값 사용없이 호출만 하고자 하는 경우 사용.
	/// 예) Bounds bounds = scrollView.bounds; // 'unused variable' 경고 유발됨.
	///      FrUtil.Call(scrollView.bounds); // 경고가 생기지 않음.
	/// </summary>
	public static T Call<T>(T t)
	{
		return t;
	}

	public static void ShowWebview(string url)
	{
		if (Application.isMobilePlatform)
		{/*
			var webViewGameObject = GameObject.Find("WebView");
			if (webViewGameObject == null)
			{
				webViewGameObject = new GameObject("WebView");
			}
			var webView = webViewGameObject.AddComponent<UniWebView>();
			webView.toolBarShow = true;
			webView.url = url;
			webView.Load();
			webView.Show();
			*/
		}
	}

	static public bool IsChildOfAPKCoreUi(Transform trans)
	{
		Transform t = trans;
		while(t != null)
		{
			UiCtrl uiCtrl = t.GetComponent<UiCtrl>();
			if(uiCtrl != null && uiCtrl._isAPKCoreUi)
				return true;
			t = t.parent;
		}
		return false;
	}

	public const int SIZE_KB = 1024;
	public const int SIZE_MB = 1024 * 1024;
	public static long maxUsedMemSize = 0;
#if UNITY_5_5_OR_NEWER
	static public string GetSystemInfo(bool bShowSubMemory = false)
	{
		// make string with builder
		StringBuilder text = new StringBuilder();

		long totalMemory = System.GC.GetTotalMemory(false);

		if (totalMemory > maxUsedMemSize)
		{
			maxUsedMemSize = totalMemory;
		}
		
		// current memory
		text.Append("  Used Mem : ")
			.Append(I18N.Number(totalMemory / SIZE_MB) + " MB");
					
		// max used memory
		text.Append("  Max Used Mem : ")
			.Append(I18N.Number(maxUsedMemSize / SIZE_MB) + " MB");

		text.Append("\n");

		// Profiler.usedHeapSize
		text.Append("  Used Prog Heap  : ")
			.Append(I18N.Number(UnityEngine.Profiling.Profiler.usedHeapSizeLong / SIZE_MB) + " MB")
			.AppendLine();
		
		// GetMonoUsedSize (byte)
		text.Append("  Mono Used  : ")
			.Append(I18N.Number(UnityEngine.Profiling.Profiler.GetMonoUsedSizeLong() / SIZE_MB) + " MB");
					
		// GetMonoHeapSize (byte)
		text.Append("  Mono Heap  : ")
			.Append(I18N.Number(UnityEngine.Profiling.Profiler.GetMonoHeapSizeLong() / SIZE_MB) + " MB")
			.AppendLine();
		
		// GetTotalAllocatedMemory (byte)
		text.Append("  Total Alloc Mem : ")
			.Append(I18N.Number(UnityEngine.Profiling.Profiler.GetTotalAllocatedMemoryLong() / SIZE_MB) + " MB");
					
		// SystemInfo.systemMemorySize (mb)
		text.Append(" / Total System Memory : ")
			.Append(I18N.Number(SystemInfo.systemMemorySize) + " MB")
			.AppendLine();

		// sub memory
		if (bShowSubMemory)
		{
			// GetTotalReservedMemory (byte)
			text.Append("  Total Reserved Mem  :")
				.Append(I18N.Number(UnityEngine.Profiling.Profiler.GetTotalReservedMemoryLong() / SIZE_MB) + " MB")
				.AppendLine();
			
			// GetTotalUnusedReserved (byte)
			text.Append("  Total Unused Res-Mem :")
				.Append(I18N.Number(UnityEngine.Profiling.Profiler.GetTotalUnusedReservedMemoryLong() / SIZE_MB) + " MB")
				.AppendLine();
				
			// graphicMemorySize
			text.Append("  Graphic Memory :")
				.Append(I18N.Number(SystemInfo.graphicsMemorySize) + " MB")
				.AppendLine();
		}
	

		return text.ToString();
	}

	static public string ProfileResource(System.Type type,bool bDetail = false)
	{
		var sortedAll = Resources.FindObjectsOfTypeAll(type);

		sortedAll.Sort(delegate(Object a, Object b)
		{
			long runtimeMemorySize_a = UnityEngine.Profiling.Profiler.GetRuntimeMemorySizeLong(a);
			long runtimeMemorySize_b = UnityEngine.Profiling.Profiler.GetRuntimeMemorySizeLong(b);

			return runtimeMemorySize_a.CompareTo(runtimeMemorySize_b);
		});

		StringBuilder sb = new StringBuilder("");
		StringBuilder tsb = new StringBuilder("");
        long memTexture = 0;

		int i = 0;

		sortedAll.ForEach(s => 
		{
			if (!s.name.StartsWith("d_"))
			{
				long mem = UnityEngine.Profiling.Profiler.GetRuntimeMemorySizeLong(s);

				memTexture += mem;

				if (bDetail == true)
				{
					sb.Append(type.ToString());
					sb.Append(" Size#");
					sb.Append(i);
					sb.Append(" : ");
					sb.Append(s.name);
					sb.Append(" / Instance ID : ");
					sb.Append(s.GetInstanceID());
					sb.Append(" / Mem : ");

					int nValue = (int)System.Math.Log(mem, 1024);

					mem = mem / (int)System.Math.Pow(1024, nValue);
					sb.Append(mem.ToString());

					if (nValue >= 2)
					{
						sb.Append("MB ");
					}
					else if (nValue == 1)
					{
						sb.Append("KB ");
					}
					else
					{
						sb.Append("B ");
					}

					sb.Append("\n");
				}
				
				i = i + 1;
			}     
		
		});


		int nTotalValue = (int)System.Math.Log(memTexture, 1024);

		long _memTotal = memTexture / (int)System.Math.Pow(1024, nTotalValue);
		tsb.Append(_memTotal.ToString());

		if (nTotalValue >= 2)
		{
			tsb.Append("MB ");
		}
		else if (nTotalValue == 1)
		{
			tsb.Append("KB ");
		}
		else
		{
			tsb.Append("B ");
		}

		return type.ToString() + " total : " + tsb.ToString() + "\n" + sb.ToString();
	}
#else
		static public string GetSystemInfo(bool bShowSubMemory = false)
	{
		// make string with builder
		StringBuilder text = new StringBuilder();

		long totalMemory = System.GC.GetTotalMemory(false);

		if (totalMemory > maxUsedMemSize)
		{
			maxUsedMemSize = totalMemory;
		}
		
		// current memory
		text.Append("  Used Mem : ")
			.Append(I18N.Number(totalMemory / SIZE_MB) + " MB");
					
		// max used memory
		text.Append("  Max Used Mem : ")
			.Append(I18N.Number(maxUsedMemSize / SIZE_MB) + " MB");

		text.Append("\n");

		// Profiler.usedHeapSize
		text.Append("  Used Prog Heap  : ")
			.Append(I18N.Number(Profiler.usedHeapSize / SIZE_MB) + " MB")
			.AppendLine();
		
		// GetMonoUsedSize (byte)
		text.Append("  Mono Used  : ")
			.Append(I18N.Number(Profiler.GetMonoUsedSize() / SIZE_MB) + " MB");
					
		// GetMonoHeapSize (byte)
		text.Append("  Mono Heap  : ")
			.Append(I18N.Number(Profiler.GetMonoHeapSize() / SIZE_MB) + " MB")
			.AppendLine();
		
		// GetTotalAllocatedMemory (byte)
		text.Append("  Total Alloc Mem : ")
			.Append(I18N.Number(Profiler.GetTotalAllocatedMemory() / SIZE_MB) + " MB");
					
		// SystemInfo.systemMemorySize (mb)
		text.Append(" / Total System Memory : ")
			.Append(I18N.Number(SystemInfo.systemMemorySize) + " MB")
			.AppendLine();

		// sub memory
		if (bShowSubMemory)
		{
			// GetTotalReservedMemory (byte)
			text.Append("  Total Reserved Mem  :")
				.Append(I18N.Number(Profiler.GetTotalReservedMemory() / SIZE_MB) + " MB")
				.AppendLine();
			
			// GetTotalUnusedReserved (byte)
			text.Append("  Total Unused Res-Mem :")
				.Append(I18N.Number(Profiler.GetTotalUnusedReservedMemory() / SIZE_MB) + " MB")
				.AppendLine();
				
			// graphicMemorySize
			text.Append("  Graphic Memory :")
				.Append(I18N.Number(SystemInfo.graphicsMemorySize) + " MB")
				.AppendLine();
		}
	

		return text.ToString();
	}

	static public string ProfileResource(System.Type type,bool bDetail = false)
	{
		var sortedAll = Resources.FindObjectsOfTypeAll(type);

		sortedAll.Sort(delegate(Object a, Object b)
		{
			int runtimeMemorySize_a = Profiler.GetRuntimeMemorySize(a);
			int runtimeMemorySize_b = Profiler.GetRuntimeMemorySize(b);

			return runtimeMemorySize_b - runtimeMemorySize_a;
		});

		StringBuilder sb = new StringBuilder("");
		StringBuilder tsb = new StringBuilder("");
        int memTexture = 0;

		int i = 0;

		sortedAll.ForEach(s => 
		{
			if (!s.name.StartsWith("d_"))
			{
				int mem = Profiler.GetRuntimeMemorySize(s);

				memTexture += mem;

				if (bDetail == true)
				{
					sb.Append(type.ToString());
					sb.Append(" Size#");
					sb.Append(i);
					sb.Append(" : ");
					sb.Append(s.name);
					sb.Append(" / Instance ID : ");
					sb.Append(s.GetInstanceID());
					sb.Append(" / Mem : ");

					int nValue = (int)System.Math.Log(mem, 1024);

					mem = mem / (int)System.Math.Pow(1024, nValue);
					sb.Append(mem.ToString());

					if (nValue >= 2)
					{
						sb.Append("MB ");
					}
					else if (nValue == 1)
					{
						sb.Append("KB ");
					}
					else
					{
						sb.Append("B ");
					}

					sb.Append("\n");
				}
				
				i = i + 1;
			}     
		
		});


		int nTotalValue = (int)System.Math.Log(memTexture, 1024);

		int _memTotal = memTexture / (int)System.Math.Pow(1024, nTotalValue);
		tsb.Append(_memTotal.ToString());

		if (nTotalValue >= 2)
		{
			tsb.Append("MB ");
		}
		else if (nTotalValue == 1)
		{
			tsb.Append("KB ");
		}
		else
		{
			tsb.Append("B ");
		}

		return type.ToString() + " total : " + tsb.ToString() + "\n" + sb.ToString();
	}

#endif

	public static void SplitLog(string msg, System.Action<string> logCb)
	{
		// 너무 길면 유니티 콘솔에서 잘리므로 적절히 분할해 출력하게 해준다.
		const int MaxIter = 100;
		const int SegmentSize = 15000;
		if(msg.Length <= SegmentSize)
		{
			logCb(msg);
			return;
		}
		int prevPos = 0;
		int pos = 0;
		for (int i = 0; i < MaxIter && prevPos < msg.Length; i++)
		{
			pos += Mathf.Min(msg.Length - pos, SegmentSize);

			while (pos < msg.Length && msg[pos] != ' ' && msg[pos] != '\"') // 시퀀스문자에서 끊으면 출력오류나므로 스페이스문자에서 끊는다.
				pos++;

			// 메시지 출력
			logCb(msg.Substring(prevPos, pos - prevPos));
			prevPos = pos;
		}
	}

	public static List<FileInfo> FindAllFiles(string fileNamePattern, params string[] rootDirs)
	{
		List<FileInfo> listAll = new List<FileInfo>();
		foreach (string rootDir in rootDirs)
		{
			DirectoryInfo dirInfo = new DirectoryInfo(rootDir);
			List<FileInfo> fileInfoList = new List<FileInfo>();
			FindAllFilesRecursively(fileNamePattern, fileInfoList, dirInfo);
			listAll.AddRange(fileInfoList);
			//foreach (FileInfo info in fileInfoList)
			//	FrDebug.Log(info.FullName);
		}
		return listAll;
	}

	public static void FindAllFilesRecursively(string fileNamePattern, List<FileInfo> fileInfoes, DirectoryInfo dirInfo)
	{
		FileInfo[] info = dirInfo.GetFiles(fileNamePattern);
		fileInfoes.AddRange(info);

		DirectoryInfo[] subfolders = dirInfo.GetDirectories();
		foreach (DirectoryInfo subDirInfo in subfolders)
			FindAllFilesRecursively(fileNamePattern, fileInfoes, subDirInfo);
	}

	public static LangType GetDeviceLanguage()
	{
		FrDebug.Log("Application.systemLanguage: " + Application.systemLanguage);

		// 언어 제한
		LangLimitType limit = FrVersion.Current.GetLangLimitType();
		if (limit == LangLimitType.EngOnly)
			return LangType.ENG;
		else if (limit == LangLimitType.EngKorOnly)
			return Application.systemLanguage == SystemLanguage.Korean ? LangType.KOR : LangType.ENG;

		switch (Application.systemLanguage)
		{
			case SystemLanguage.English:
				return LangType.ENG;
			case SystemLanguage.Korean:
				return LangType.KOR;
			case SystemLanguage.Arabic:
				return LangType.ARA;
			//case SystemLanguage.Japanese:
			//	return LangType.JPN;
			//case SystemLanguage.ChineseSimplified:
			//	return LangType.SCN;
			//case SystemLanguage.ChineseTraditional:
			//             return LangType.TCN;
			//         case SystemLanguage.Chinese:
			//             {
			//                 if (FrApplication.IsMobileIPhone == true)
			//                 {
			//                     //임시로 처리한것이고 나중에 직접 언어 가져오는 함수를 만들어야합니다.
			//                     string lang = "zh-hans";

			//                     if (lang.Contains("zh-tw"))
			//                     {
			//                         return LangType.TCN;
			//                     }
			//                     else if (lang.Contains("zh-hans"))
			//                     {
			//                         return LangType.SCN;
			//                     }

			//                 }

			//                 return LangType.TCN;
			//             }
			//case SystemLanguage.Spanish:
			//	return LangType.SPA;
			//case SystemLanguage.German:
			//	return LangType.GER;
			//case SystemLanguage.French:
			//	return LangType.FRE;
			//case SystemLanguage.Russian:
			//	return LangType.RUS;
			//case SystemLanguage.Portuguese:
			//	return LangType.POR;
			//case SystemLanguage.Vietnamese:
			//	return LangType.VIE;
			//case SystemLanguage.Thai:
			//	return LangType.THA;
			default:
                return LangType.ENG;
		}
	}

    public static string GetDeepLinkLang()
    {
        LangType langType = DeviceConfig.Instance.Lang;

        string text = "en";

        switch (langType)
        {
            case LangType.ENG:
                {
                    text = "en";
                }
                break;

            case LangType.JPN:
                {
                    text = "ja";
                }
                break;

            case LangType.KOR:
                {
                    text = "ko";
                }
                break;

            case LangType.SCN:
                {
                    text = "zh-han";
                }
                break;

            case LangType.TCN:
                {
                    text = "zh-hant";
                }
                break;

            case LangType.SPA:
                {
                    text = "es";
                }
                break;

            case LangType.GER:
                {
                    text = "de";
                }
                break;

            case LangType.FRE:
                {
                    text = "fr";
                }
                break;

            case LangType.RUS:
                {
                    text = "ru";
                }
                break;

            case LangType.POR:
                {
                    text = "pt";
                }
                break;

            case LangType.VIE:
                {
                    text = "vi";
                }
                break;

            case LangType.THA:
                {
                    text = "th";
                }
                break;

            case LangType.ARA:
                {
                    text = "ar";
                }
                break;
        }

        return text;
    }

	static string _plateformName = null;

    public static string GetPlatformName()
    {
		if (_plateformName != null)
			return _plateformName;

        if (FrApplication.IsAndroid)
        {
			_plateformName = @"android";
#if UNITY_EDITOR
			PrefBool testIosBundle = new PrefBool("Editor.TestIosbundleDownload", false);
			if (testIosBundle.value)
				_plateformName = @"ios";
#endif
		}
		else if (FrApplication.IsIPhone)
		{
			_plateformName = @"ios";
		}
		else
		{
			_plateformName = @"";
		}
		return _plateformName;
    }

	public static string Unescape(string s)
	{
		if (s == null)
			return string.Empty;
		return Regex.Unescape(s);
	}


	// 한중일 문자면 3웨이트, 그 이외는 2웨이트씩 부여한 '웨이트길이'를 계산.
	public static int CalcTextWeightLength(string s)
	{
		int weight = 0;
		for (int i = 0; i < s.Length; i++)
		{
			char c = s[i];
			
			if (UnicodeRangeUtil.Contains(UnicodeRangeFilterType.KorJpnChi, c))
				weight += 3;
			else
				weight += 2;
		}
		return weight;
	}

	// 지정한weightLimit를 넘어가지 않는 안전한 문자열 길이를 판단한다.
	public static int CalcSafeLengthWithWeight(string s, int weightLengthLimit)
	{
		int weightSum = 0;
		for (int i = 0; i < s.Length; i++)
		{
			char c = s[i];
			// 한중일 문자면 3웨이트, 그 이외는 2웨이트
			int w = (UnicodeRangeUtil.Contains(UnicodeRangeFilterType.KorJpnChi, c)) ? 3 : 2;
			if (weightSum + w > weightLengthLimit)
				return i;
			weightSum += w;
		}
		return s.Length;
	}


	public static int VersionStringToInt(string version)
	{
		string[] tokens = version.Split(new char[] {'.'});
		if (tokens.Length != 3)
			return 0;
		int versionNo = int.Parse(tokens[0]) * 100 + int.Parse(tokens[1]) * 10 + int.Parse(tokens[2]);
		return versionNo;
	}

	public static string GetCurrencyCodeByLangType(LangType langType)
	{
		switch (langType)
		{
			case LangType.ENG:
			case LangType.INVALID:
				return "USD";

			case LangType.KOR:
				return "KRW";

			case LangType.JPN:
				return "JPY";

			case LangType.SCN:
				return "CNY";

			case LangType.TCN:
				return "TWD";

			case LangType.RUS:
				return "RUB";

			case LangType.VIE:
				return "VND";

			case LangType.THA:
				return "THB";

			case LangType.ARA:
				return "IDR";

			case LangType.SPA:
			case LangType.GER:
			case LangType.FRE:
			case LangType.POR:
				return "EUR";
		}

		return "USD";
	}

	public static string GetCurrencyCode_ServerRegion()
	{
		// AppStore는 국가에 상관없이 무조건 $로 표시되어야 함
		if (FrApplication.marketType == MarketType.AppStore)
		{
			return @"USD";
		}
		else
		{
			switch (FrontInfo.activeServerRegion)
			{
				case ServerRegion.KR:
					return @"KRW";
			}

			return @"USD";
		}
	}

	/// <summary>
	/// 와일드카드('?', '*') 패턴을 regex 패턴문자열로 변환.
	/// 현재 파일이름 필터링 용도로 사용.
	/// </summary>
	public static string WildcardToRegex(string pattern)
	{
		return "^" + Regex.Escape(pattern)
						  .Replace(@"\*", ".*")
						  .Replace(@"\?", ".")
				   + "$";
	}

	/// <summary>
	/// 32bit정수 최대값 근처에 있더라도 안전하게 퍼센트를 계산한다.
	/// </summary>
	public static int SafePercent(int val, int max)
	{
		return (int)((long)val * 100 / max);
	}

	// 만분율 계산. 32bit정수용. 최대값 근처에 있더라도 안전하게 만분율(per ten thousant)를 계산한다.
	public static int SafePertth(int val, int max)
	{
		return (int)((long)val * 10000 / max);
	}

	// 만분율 계산.
	public static long SafePertth(long val, long max)
	{
		return (val * 10000 / max);
	}

	// 32bit 정수에 백분율 퍼센트를 곱하여 리턴한다. oldVal이 큰 값이면 연산중 int범위를 넘어설 가능성이 있으므로 long으로 연산한다.
	public static int SafePercentMul(int oldVal, int percent)
	{
		return (int)((long)oldVal * percent / 100);
	}

	// 정수에 백분율 퍼센트를 곱하여 리턴한다.
	public static long SafePercentMul(long oldVal, int percent)
	{
		return (oldVal * percent / 100);
	}

	// 32bit 정수에 만분율 퍼센트를 곱하여 리턴한다. oldVal이 큰 값이면 연산중 int범위를 넘어설 가능성이 있으므로 long으로 연산한다.
	// 아이템 스텟 계산용. 
	public static int SafePertthMul(int oldVal, int pertth)
	{
		if (pertth == 0)
			return 0;
		else
			return (int)((long)oldVal * pertth / 10000);
	}

	// 정수에 만분율 퍼센트를 곱하여 리턴한다.
	public static long SafePertthMul(long oldVal, int pertth)
	{
		if (pertth == 0)
			return 0;
		else
			return (oldVal * pertth / 10000);
	}

	static AppBuildInfo _cachedBuildInfo = null;
	public static string GetBuildDateInfo()
	{
		if (_cachedBuildInfo == null)
		{
			TextAsset textAsset = Resources.Load("BuildInfo", typeof(TextAsset)) as TextAsset;
			if(textAsset != null)
				_cachedBuildInfo = FrUtil.JsonToObj<AppBuildInfo>(textAsset.text);
		}
		return (_cachedBuildInfo == null) ? string.Empty : _cachedBuildInfo.date;
	}

	public static string GetVersionText(bool withExtraInfo)
	{
		string ret = FrVersion.Current.ToString();
		if(withExtraInfo)
			ret += @" " + FrUtil.GetBuildDateInfo() + @" " + (FrApplication.BuildMode==BuildMode.Live ? "LIVE" : FrApplication.BuildMode==BuildMode.QA ? "QA" : "DEV");
		return ret;
	}

	public static T AddOrGetComponent<T>(this GameObject go) where T : Component
	{
		T c = go.GetComponent<T>();
		if (c == null)
			c = go.AddComponent<T>();
		return c;
	}

	public static bool IsDiskFullException(System.Exception e)
	{
		const int ERROR_HANDLE_DISK_FULL = 0x27;
		const int ERROR_DISK_FULL = 0x70;

		int win32ErrorCode = System.Runtime.InteropServices.Marshal.GetHRForException(e) & 0xFFFF;
		if (win32ErrorCode == ERROR_HANDLE_DISK_FULL || win32ErrorCode == ERROR_DISK_FULL)
			return true;
		return false;
	}

	public static string MakeShortNickname(string fullName, string firstName, string lastName)
	{
		string name = string.Empty;
		if (!string.IsNullOrEmpty(firstName))
			name = firstName;
		if (!string.IsNullOrEmpty(lastName))
			name += " " + lastName.ToUpper()[0] + ".";
		if (name == string.Empty)
			return fullName;
		else
			return name;
	}

	public static void SetLocalPositionX(this Transform transform, float val)
	{
		SetLocalPositionXYZ(transform, val, null, null);
	}
	public static void SetLocalPositionY(this Transform transform, float val)
	{
		SetLocalPositionXYZ(transform, null, val, null);
	}
	public static void SetLocalPositionZ(this Transform transform, float val)
	{
		SetLocalPositionXYZ(transform, null, null, val);
	}

	public static void SetLocalPositionXYZ(this Transform transform, float? x, float? y, float? z)
	{
		Vector3 pos = transform.localPosition;
		if (x != null) pos.x = (float)x;
		if (y != null) pos.y = (float)y;
		if (z != null) pos.z = (float)z;
		transform.localPosition = pos;
	}

	static readonly char[] codeKeys = { '2', '3', '4', '6', '7', '9', 'A', 'C', 'D', 'E', 'F', 'G', 'H', 'J', 'K', 'L', 'M', 'N', 'P', 'Q', 'R', 'T', 'U', 'V', 'W', 'X', 'Y', 'Z' };

	public static string PlayerIdToCode(int id)
	{
		int BASE = codeKeys.Length;
		List<char> result = new List<char>(10);
		do
		{
			int mod = id % BASE;
			id = id / BASE;
			result.Insert(0, codeKeys[mod]);
		}
		while (id != 0);

		return new string(result.ToArray());
	}

	public static int PlayerCodeToId(string code)
	{
		if (string.IsNullOrEmpty(code))
			return -1;
		int id = 0;
		for (int i = code.Length - 1, BASE = 1;
			i >= 0;
			--i, BASE *= codeKeys.Length)
		{
			int idx = System.Array.IndexOf(codeKeys, code[i]);
			if (id == -1)
				return -1;
			id += idx * BASE;
		}
		return id;
	}

	public static void OpenInqueryEmail(int playerId)
	{
		System.DateTime time = System.DateTime.Now;
		// 문의 구별 편의용. 
		string timeId = string.Format("{0:00}{1:00}{2:00}{3:00}{4:00}{5:00}", time.Year%100, time.Month, time.Day, time.Hour, time.Minute, time.Second);

		// 타이틀 - "유저문의 [1A34F-170304010122]"
		string title = string.Format(I18N.Translate(LC.INGAME_INQUERY_MAIL_TITLE), PlayerIdToCode(playerId), timeId);
		string body = string.Format(I18N.Translate(LC.INGAME_INQUERY_MAIL_BODY), PlayerIdToCode(playerId), SystemInfo.deviceModel, SystemInfo.operatingSystem);
		body = body.Replace("\\n", "\n");
		string mailto = MiscCDB.Instance.InqueryEmailAddress;
		string subject = EscapeURL(title);
		body = EscapeURL(body);
			
		Application.OpenURL("mailto:" + mailto + "?subject=" + subject + "&body=" + body);
	}

	public static string EscapeURL(string url)
	{
		return UnityWebRequest.EscapeURL(url).Replace("+", "%20");
	}

	public static int ForceCrash()
	{
		string dummy = null;
		return dummy.Length;
	}
}

