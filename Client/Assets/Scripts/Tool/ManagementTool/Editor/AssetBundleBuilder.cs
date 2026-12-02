//#define SAVE_DEBUG
using UnityEngine;
using System.Collections;
using System;
using System.Collections.Generic;
using System.IO;
using System.Net;
//using Ionic.Zip;
//using Ionic.Crc;
using System.Runtime.Serialization.Formatters.Binary;
using UnityEditor;
using System.Text.RegularExpressions;
using System.Text;
using Framework.Utils;

public class AssetBundleIcon
{
	public enum IconType
	{
		NONE,
		HAVE,
		NORMAL,
		INDIVIDUAL,
		LIBRARY,
		MAX
	};

	public static int m_IconSize = 9;
	public static string m_IconPath = "Assets/Scripts/Tool/EditorAssets/";

	public Texture2D m_Icon;

	public AssetBundleIcon(Texture2D icon)
	{
		m_Icon = icon;
	}

	public static Rect GetPosition(Rect rect)
	{
		rect.width = m_IconSize;
		rect.height = m_IconSize;
		rect.x = rect.x - 3;
		rect.y = rect.y + m_IconSize;
		return rect;
	}


}


////////////////////////////////////////////////////////////////////////////////////////////////
[InitializeOnLoad]
public class AssetBundleBuilder : EditorWindow
{
	static Color colorHave = new Color(0f, 1f, 0f, 1f);
	static Color colorNormal = new Color(1f, 0f, 0f, 1f);
	static Color colorIndividual = new Color(0f, 0f, 1f, 1f);
	static Color colorLibrary = new Color(1f, 0f, 1f, 1f);

	public static string _testFilter;

	static WebClient m_UploadClient = new WebClient();

	static Dictionary<string, int> pathList = new Dictionary<string, int>();

	static public Dictionary<string, AssetBundleResourceInfo> _resourceMap = new Dictionary<string, AssetBundleResourceInfo>();
	static public Dictionary<string, AssetBundleInfoEx> _bundleMap = new Dictionary<string, AssetBundleInfoEx>();

	public class BundleIncludeInfo
	{
		public string type;		// normal, individual
		public string folder;
		public string[] filters;
	}

	class NameFilterAttrib
	{
		static readonly char[] WILDCARDS = new char[] { '*', '?' };

		public string origPattern; // 오리지널 패턴 ("MyFolder/Material" 등의 부분 경로명 또는 "*MyFile.*" 등의  wildcard를 사용한 경로명을 사용할 수 있다)
		public string regexPattern; // 오리지널 패턴이 wildcard를 사용한 경우, regex패턴으로 변환하여 여기 담아둔다)
		public bool hasWildcard; // 오리지널 패턴이 wildcard를 사용하고 있나
		public string ext; // 오리지널 패턴이 wildcard를 사용하고 있지 않는 경우, 확장자를 보관해둔다.
		public NameFilterAttrib(string pattern)
		{
			origPattern = pattern.ToLower();
			hasWildcard = origPattern.IndexOfAny(WILDCARDS) != -1;
			if (hasWildcard)
			{
				regexPattern = FrUtil.WildcardToRegex(origPattern.Trim());
				ext = null;
			}
			else
			{
				regexPattern = null;
				ext = Path.GetExtension(origPattern);
			}
		}
		public bool IsMatch(string filePathWithLower)
		{
			if (this.hasWildcard) // wildcard 필터인 경우
			{
				if (Regex.IsMatch(filePathWithLower, this.regexPattern))
					return true;
			}
			else // plain 필터인 경우
			{
				if (filePathWithLower.Contains(this.origPattern))
				{
					// 필터에 확장자가 있는 경우는 확장자가 정확히 일치해야 true
					if (string.IsNullOrEmpty(this.ext))
						return true;
					else if (this.ext == Path.GetExtension(filePathWithLower))
						return true;
				}
			}
			return false;
		}
	}
	static NameFilterAttrib[] _ignoreFileFilters;

	static string _osType = "android";
	static string _bundleOutputPathRoot = @"PatchData";
	static string _serviceType = "Dev";
	static string _bundleVersion = AssetBundleConfig.INITIAL_BUNDLE_VERSION;
	static bool _useLZMA = false;
	static bool _cleanBuild = false;

	public static string _bundleOutputPathOverride = null;

	static List<string> _dependentResourcesLog = new List<string>();
	static List<string> _dependentBundlesLog = new List<string>();

	public static string bundleOutputPath
	{
		get
		{
			if (!string.IsNullOrEmpty(_bundleOutputPathOverride))
				return _bundleOutputPathOverride + "/" + _serviceType;
			else
				return Application.persistentDataPath + "/" + _bundleOutputPathRoot + "/" + _serviceType;
		}
	}

	static AssetBundleBuilder()
	{
		//EditorApplication.projectWindowItemOnGUI -= ProjectWindowListElementOnGUI;
		//EditorApplication.projectWindowItemOnGUI += ProjectWindowListElementOnGUI;
	}

	static void DrawStatusIcon(UnityEngine.Object obj, Rect rect, AssetBundleIcon.IconType iconType)
	{
		DrawIcon(AssetBundleIcon.GetPosition(rect), iconType, obj);
	}

	static void DrawIcon(Rect rect, AssetBundleIcon.IconType iconType, UnityEngine.Object obj)
	{
		Color oldColor = GUI.color;

		GUI.color = colorNormal;

		if (iconType == AssetBundleIcon.IconType.HAVE)
			GUI.color = colorHave;

		if (iconType == AssetBundleIcon.IconType.INDIVIDUAL)
			GUI.color = colorIndividual;

		if (iconType == AssetBundleIcon.IconType.LIBRARY)
			GUI.color = colorLibrary;

		rect.y -= 10;
		rect.width += 10;
		rect.height += 10;

		GUI.Label(rect, "B");

		GUI.color = oldColor;
	}

	// isNewFolderStructure : // 마스터파일이 번들파일이 포함된 폴더 안에 저장할 경우 true, 기존처럼 폴더 밖에 저장할 경우 false
	public static void StartBuild(string bundleVersion, string serviceType, string osType, bool forceRebuild, bool useLZMA, bool cleanBuild, bool isNewFolderStructure = false)
	{
		BuildUtil.SetupSDKRoots();

		_bundleVersion = bundleVersion;
		_serviceType = serviceType;
		_osType = osType;
		_useLZMA = useLZMA;
		_cleanBuild = cleanBuild;

		Directory.CreateDirectory(AssetBundleBuilder.bundleOutputPath);

		if (_cleanBuild)
			_ClearOutputFolder();

		_resourceMap.Clear();
		_bundleMap.Clear();

		_dependentResourcesLog.Clear();
		_dependentBundlesLog.Clear();

		try
		{
			_BuildBundleInfoList();

#if SAVE_DEBUG
			_SaveDebugContext();
#endif
			DateTime currentTime = DateTime.Now;

			if (_bundleMap.Count == 0)
			{
				Debug.Log("no need build");
				return;
			}

			List<AssetBundleInfoEx> rebuildList = new List<AssetBundleInfoEx>();
			foreach (var item in _bundleMap)
				rebuildList.Add(item.Value);

			if (!Directory.Exists(AssetBundleBuilder.bundleOutputPath))
				throw new Exception("BundleOutputPath를 생성할 수 없습니다: " + AssetBundleBuilder.bundleOutputPath);

			AssetBundleManifest manifest = null;

			if (osType == "android")
			{
				manifest = _BuildAssetBundles(rebuildList, currentTime, BuildTarget.Android, forceRebuild);
			}
			else if (osType == "ios")
			{
				manifest = _BuildAssetBundles(rebuildList, currentTime, BuildTarget.iOS, forceRebuild);
			}
			else
			{
				FrDebug.Log("Not Android and IOS");
			}

			if (manifest == null)
				return;

			// 몇개만 빌드하는 개인 테스트인 경우
			if (!string.IsNullOrEmpty(_testFilter))
				return;

			// 모든 번들 압축 및 업로드
			_CompressAndUploadAllBundles(rebuildList, isNewFolderStructure);

			// 마스터 파일 저장 및 업로드
			_SaveAndUploadMasterFile(rebuildList, manifest, AssetBundleBuilder.bundleOutputPath, _serviceType, isNewFolderStructure);

			// AssetBundleManifest파일 업로드
			_UploadAssetBundleManifest(useLZMA, bundleVersion, isNewFolderStructure);

			EditorUtility.ClearProgressBar();

			FrDebug.Log("build complete: " + rebuildList.Count + " assetbundles updated");
			FrDebug.Log("save resource list:" + AssetBundlePathUtil.GetAssetBundleListRemoteUploadPath(_bundleVersion, "", osType, isNewFolderStructure));

		}
		catch (Exception)
		{
			EditorUtility.ClearProgressBar();
			throw;
		}
	}

	static List<AssetBundleResourceInfo> _AddDependentResource(AssetBundleResourceInfo resInfo, int depencencyDepth)
	{
		List<AssetBundleResourceInfo> addedResInfoes = new List<AssetBundleResourceInfo>();

		UnityEngine.Object[] g = new UnityEngine.Object[1];
		g[0] = AssetDatabase.LoadMainAssetAtPath(resInfo.fullPath);

		// All objects
		UnityEngine.Object[] depndencies = EditorUtility.CollectDependencies(g);

		List<string> paths = new List<string>();

		depndencies.ForEach(s =>
		{
			string path = AssetDatabase.GetAssetPath(s);
			string extention = Path.GetExtension(path);

			if (!path.EndsWith(".cs", System.StringComparison.OrdinalIgnoreCase)
				&& !path.EndsWith(".dll", System.StringComparison.OrdinalIgnoreCase)
				&& !path.EndsWith(".asset", System.StringComparison.OrdinalIgnoreCase) // editor only object 임 
				&& !path.EndsWith(".exr", System.StringComparison.OrdinalIgnoreCase) // 쓸모없는 lightmap 파일
				&& !string.IsNullOrEmpty(extention)
				&& (path.ToLower() != resInfo.fullPath.ToLower()))
			{
				paths.Add(path);
			}
		});


		List<string> removeList = new List<string>();

		// 중복되는 이름의 경우 prefab 제외하고 지운다. (같은 폴더의 같은 이름인 경우는 prefab만 추가)
		// atlas의 경우 이름이 png 와 material이 같기 때문에 prefab만 저장한다.

		paths.ForEach(s =>
		{
			string v = AssetBundleResourceInfo.GetRemoveExtPath(s).ToLower();

			List<string> __v = paths.FindAll(q =>
			{
				string qv = AssetBundleResourceInfo.GetRemoveExtPath(q).ToLower();

				return (s != q) && (v == qv) && (q.Contains(".prefab") == false);


			});

			removeList.AddRange(__v);

		});

		removeList.ForEach(v =>
		{
			paths.Remove(v);
		});


		string[] pathArray = paths.ToArray().Distinct();


		pathArray.ForEach(s =>
		{
			if (_IsInIgnoreList(s))
				return;

			AssetBundleResourceInfo addedResInfo = _AddResource(s, depencencyDepth);
			if (addedResInfo != null)
			{
				//nCount++;
				Debug.Log("<color=orange>AddDependentResource(" + depencencyDepth + "차):" + s + "</color>");
#if SAVE_DEBUG
				if (_dependentResourcesLog.Count == 0)
					_dependentResourcesLog.Add("Depth\tBundle\tAsset\tUsedBy"); 
				_dependentResourcesLog.Add(string.Format("{0}\t{1}\t{2}\t{3}", depencencyDepth, addedResInfo.m_szResourcePath, addedResInfo.m_szResourceName, resInfo.GetResourceFullPath().Substring(7)));
#endif
				addedResInfoes.Add(addedResInfo);
			}
		});
		return addedResInfoes;
	}

	public static void _BuildBundleInfoList()
	{
		AssetDatabase.Refresh();

		string path = AssetBundleConfig.m_projectPath + "BundleIncludeList.txt";
		if (File.Exists(path) == true)
		{
			BundleIncludeInfo[] includeList = null;

			string fileContent = File.ReadAllText(path);
			if (fileContent.Length > 0)
			{
				includeList = FrUtil.JsonToObj<BundleIncludeInfo[]>(fileContent);

				foreach (var info in includeList)
				{
					if (!System.IO.Directory.Exists(AssetBundleConfig.m_projectPath + info.folder))
						continue;

					NameFilterAttrib[] filterAttribs = new NameFilterAttrib[info.filters.Length];
					for (int i = 0; i < info.filters.Length; i++)
						filterAttribs[i] = new NameFilterAttrib(info.filters[i]);

					string[] assetPathes = Directory.GetFiles(AssetBundleConfig.m_projectPath + info.folder, "*", SearchOption.AllDirectories);
					for (int iPath = 0; iPath < assetPathes.Length; iPath++)
					{
						string assetPath = assetPathes[iPath];
						if (assetPath.Contains(".meta") || assetPath.Contains(".xls"))
							continue;

						string lastAssetPath = @"Assets/" + (assetPath.Replace(AssetBundleConfig.m_projectPath, "")).Replace(@"\", "/");
						if (_resourceMap.ContainsKey(_RemoveExt(lastAssetPath).ToLower()))
							continue;	// 이미 포함되어 있는 리소스

						// 필터에 매치되지 않으면 SKIP
						string assetPathLower = assetPath.ToLower();
						if (filterAttribs.Find(filter => filter.IsMatch(assetPathLower)) == null)
							continue;

						if (_IsInIgnoreList(lastAssetPath))
							continue;

						EditorUtility.DisplayProgressBar("번들목록 구축 [" + info.folder + "] 폴더", (iPath + 1).ToString() + "/" + assetPathes.Length + " " + FrUtil.GetAssetPathFromFullPath(assetPath), (float)(iPath + 1) / assetPathes.Length);

						//LoadPatchList();
						//_AddResourceByAssetPath(lastAssetPath, null, info.type == "normal" ? 0 : 1);
						_AddResource(lastAssetPath, 0, info.type == "normal" ? 0 : 1);

						//SavePatchList();
					}
				}
			}
		}
		
		// 디펜던시 체크하여 추가 리소스 확인

		//{
		//	int iter = 0;
		//	List<AssetBundleResourceInfo> checkList = new List<AssetBundleResourceInfo>();
		//	foreach (var entry in _resourceMap)
		//		checkList.Add(entry.Value);



		//	for (int nTh = 1; nTh <= 10; nTh++)
		//	{
		//		List<AssetBundleResourceInfo> totalAdded = new List<AssetBundleResourceInfo>();

		//		int total = checkList.Count;
		//		for (int i = 0; i < checkList.Count; i++)
		//		{
		//			AssetBundleResourceInfo info = checkList[i];
		//			EditorUtility.DisplayProgressBar("번들목록 구축 (" + nTh + "차 종속성 검사)", (i + 1).ToString() + "/" + total + " " + info.fullPath, (float)(iter + 1) / total);

		//			List<AssetBundleResourceInfo> added = _AddDependentResource(info, nTh);
		//			totalAdded.AddRange(added);
		//		}
		//		checkList = totalAdded;
		//		if (checkList.Count == 0)
		//			break;
		//	}
		//}
		
		EditorUtility.ClearProgressBar();

		if (_resourceMap.Count <= 0)
		{
			return;
		}

		foreach (var assetBundle in _bundleMap)
		{
			bool modified = false;

			foreach (var resource in assetBundle.Value.m_ResourceList)
			{
				string assetName = resource.Value.m_szResourcePath + resource.Value.m_szResourceName;

				if (!File.Exists(assetName))
					ExceptionUtil.Throw("File not found:" + assetName);

				if (_IsInIgnoreList(assetName) == true)
				{
					//Debug.Log("Ignored - " + assetName);
					//DeleteResourceList.Add(assetName);
					continue;
				}

				int nProperty = resource.Value.m_nProperty;

				string sGUID = AssetDatabase.AssetPathToGUID(assetBundle.Key);

				if (nProperty == 1)
				{
					sGUID = AssetDatabase.AssetPathToGUID(assetName);
				}

				if (assetBundle.Value.m_szAssetBundleName.Contains(sGUID) == false)
				{
					Debug.Log("ModifiedAsset - " + assetName);
				}

				// 특성이 normal 인경우는 리소스 한번만 갱신하고 , 특성이 개별로 되어있는 리소스는 계속 들어간다.
				if ((nProperty != 1 && modified == false) || nProperty == 1)
				{
					// 번들 이름을 재생성 한다.
					assetBundle.Value.GenerateBundleName(assetName, assetBundle.Key, nProperty);

					modified = true;
				}
			}
		}

		_RebuildPathList();
	}

	static bool _IsInIgnoreList(string assetName)
	{
		if (_ignoreFileFilters == null)
		{
			string path = AssetBundleConfig.m_projectPath + "BundleIgnoreList.txt";
			if (File.Exists(path) == true)
			{
				string fileContent = File.ReadAllText(path);

				if (fileContent.Length > 0)
				{
					string[] wildcardPatterns = fileContent.Split(new string[] { "\r\n", "\n" }, StringSplitOptions.RemoveEmptyEntries);

					_ignoreFileFilters = new NameFilterAttrib[wildcardPatterns.Length];

					for (int i = 0; i < _ignoreFileFilters.Length; i++)
						_ignoreFileFilters[i] = new NameFilterAttrib(wildcardPatterns[i]);
				}
			}
		}
		string assetNameLower = assetName.ToLower();

		// filter가 와일드카드 문자를 사용하다면 regex를 사용
		// 그렇지 않다면 단순 포함 여부로 판단.
		for (int i = 0; i < _ignoreFileFilters.Length; i++)
		{
			if (_ignoreFileFilters[i].IsMatch(assetNameLower))
				return true;
		}
		return false;
	}

#if SAVE_DEBUG
	static void _SaveDebugContext()
	{
		using (StreamWriter streamWriter = new StreamWriter(AssetBundleConfig.m_projectPath + "BundleBuildTest_BundleList.txt"))
		{
			foreach (var item in _bundleMap)
			{
				streamWriter.WriteLine(item.Value.GetAssetBundleKey());
			}
		}
		using (StreamWriter streamWriter = new StreamWriter(AssetBundleConfig.m_projectPath + "BundleBuildTest_BundleList_Detail.txt"))
		{
			foreach (var item in _bundleMap)
			{
				streamWriter.WriteLine(item.Value.GetAssetBundleKey());
				foreach (var res in item.Value.m_ResourceList)
				{
					streamWriter.WriteLine("\t" + res.Value.m_szResourceName);
				}
			}
		}
		using (StreamWriter streamWriter = new StreamWriter(AssetBundleConfig.m_projectPath + "BundleBuildTest_DependentResources.csv", false, Encoding.Unicode))
		{
			foreach (var item in _dependentResourcesLog)
			{
				streamWriter.WriteLine(item);
			}
		}
		
	}
#endif

	static void _SaveAndUploadMasterFile(List<AssetBundleInfoEx> rebuildList, AssetBundleManifest manifest, string buildOutputDir, string serviceType, bool isNewFolderStructure = false)
	{
		string masterFilePath = AssetBundlePathUtil.GetMasterFileSavePath(buildOutputDir, _bundleVersion, "", _osType, isNewFolderStructure);
		Debug.Log("Save MasterFile: " + masterFilePath);
		StreamWriter streamWriter = new StreamWriter(masterFilePath);
		int crc = 0;

		//버전 정보
		streamWriter.WriteLine(_bundleVersion);

		//AssetbundleManifest파일 추가
		string manifestPath = buildOutputDir + "/" + serviceType;
		if (File.Exists(manifestPath))
		{
			using (FileStream stream = new FileStream(manifestPath, FileMode.Open))
			{
				byte[] bytes = new byte[stream.Length];
				stream.Read(bytes, 0, bytes.Length);
				crc = CRC32.GetHash(bytes);
			}

			FileInfo fileInfo = new FileInfo(manifestPath);

			streamWriter.WriteLine("Assets" + "\t" + "AssetbundleManifest.frab" + "\t" + "AssetbundleManifest" + "\t" + crc + "\t" + fileInfo.Length);
		}

		for(int i=0; i<rebuildList.Count; i++)
		{
			AssetBundleInfoEx info = rebuildList[i];
			//번들파일이 있는가 확인
			if (File.Exists(buildOutputDir + info.FormatBundleName()))
			{
				//있으면 CRC 정보를 빼온다

				using (FileStream stream = new FileStream(buildOutputDir + info.FormatBundleName(), FileMode.Open))
				{
					byte[] bytes = new byte[stream.Length];
					stream.Read(bytes, 0, bytes.Length);
					crc = CRC32.GetHash(bytes);
				}

				//string[] stringLineArray = FileManager.LoadTextLineArray(path + info.FormatBundleName() + ".manifest");
				//string hashOld = stringLineArray[5].Replace("    Hash: ", "");

				Hash128 hash = manifest.GetAssetBundleHash(info.FormatBundleName().Substring(1).ToLower());
				//if (hash.ToString() != hashOld)
				//	throw new Exception("Hash mismatch.");

				streamWriter.WriteLine(info.GetBundleMidPath() + "\t" + info.FormatBundleName().Substring(1).ToLower() 
							+ "\t" + info.m_szAssetRealBundleName.Substring(1) + "\t" + crc + "\t" + info.m_size + "\t" + info.m_compressedSize + "\t" + hash.ToString());
			}
		}

		streamWriter.Flush();
		streamWriter.Close();

		// 업로드
		byte[] writeData = File.ReadAllBytes(masterFilePath);
		m_UploadClient.Credentials = new NetworkCredential(AssetBundleConfig.m_UploadID, AssetBundleConfig.m_UploadPW);
		m_UploadClient.UploadData(AssetBundlePathUtil.GetAssetBundleListRemoteUploadPath(_bundleVersion, "", _osType, isNewFolderStructure), writeData);
	}

	static void _UploadAssetBundleManifest(bool useLZMA, string nVersion, bool isNewFolderStructure = false)
	{
		string path = AssetBundleBuilder.bundleOutputPath + "/" + _serviceType;
		string path2 = AssetBundleBuilder.bundleOutputPath + "/" + "AssetbundleManifest.frab";
		string savePath = AssetBundleBuilder.bundleOutputPath + "/" + "AssetbundleManifest.frzp";

		if (File.Exists(path2))
		{
			File.Delete(path2);
		}

		File.Move(path, path2);

		if (useLZMA)
		{
			lzma.setProps(5);
			lzma.LzmaUtilEncode(path2, savePath);
		}
		else
		{
			//ionic안쓰는 버전으로 재작성 필요.
			//using (ZipFile zip = new ZipFile())
			//{
			//	zip.AddFile(path2, ""); // 두번째인자는 압축안에 들어가는 디렉토리 강제 설정임
			//	zip.Save(savePath);
			//}
		}
		byte[] writeData = File.ReadAllBytes(savePath);

		string uploadPath = AssetBundlePathUtil.GetAssetBundleManifestUploadPath(nVersion, _osType, isNewFolderStructure);
		m_UploadClient.Credentials = new NetworkCredential(AssetBundleConfig.m_UploadID, AssetBundleConfig.m_UploadPW);
		m_UploadClient.UploadData(uploadPath, writeData);
	}

	private static void _RebuildPathList()
	{
		pathList.Clear();

		foreach (var item in _resourceMap)
		{
			string[] array = item.Value.GetResourceFullPath().Split('/');

			for (int i = 0; i < array.Length - 1; ++i)
			{
				string strValue = "";

				for (int j = 0; j < array.Length - 1 - i; ++j)
				{
					strValue += array[j] + "/";
				}

				if (pathList.ContainsKey(strValue.ToLower()) == false)
				{
					pathList.Add(strValue.ToLower(), 0);
				}
			}
		}

		Debug.Log("pathlist build complete count:" + pathList.Count);
	}

	private static AssetBundleManifest _BuildAssetBundles(List<AssetBundleInfoEx> rebuildList, DateTime currentTime, BuildTarget eBuildTarget, bool forceRebuild)
	{
		BuildAssetBundleOptions options = BuildAssetBundleOptions.DeterministicAssetBundle
														| BuildAssetBundleOptions.UncompressedAssetBundle;

		if (forceRebuild)
			options |= BuildAssetBundleOptions.ForceRebuildAssetBundle;

		if (!string.IsNullOrEmpty(_testFilter))
		{
			string[] keywords = _testFilter.Split(new char[] { ';', ' ', ',' });
			// 키워드가 포함된 bundle만 빌드
			for (int i = rebuildList.Count - 1; i >= 0; i--)
			{
				string s = rebuildList[i].m_szAssetBundleName.ToLower();
				bool contains = false;
				foreach (var kw in keywords)
					if (kw.Length > 0 && s.Contains(kw))
					{
						contains = true;
						break;
					}
				if (!contains)
					rebuildList.RemoveAt(i);
			}
		}

		List<AssetBundleBuild> buildList = new List<AssetBundleBuild>();

		// 일단 로컬에 어셋번들을 만든다 
		foreach (var item in rebuildList)
		{
			//if (!AssetBundleInfo.HasIgnoreExtension (item.m_szAssetBundlePath)) 
			{
				AssetBundleBuild newBuild = new AssetBundleBuild();

				string[] assetNames = new string[item.m_ResourceList.Count];
				int i = 0;
				foreach (var resource in item.m_ResourceList)
				{
					assetNames[i] = resource.Value.m_szResourcePath + resource.Value.m_szResourceName;
					i++;
				}

				newBuild.assetNames = assetNames;
				newBuild.assetBundleName = item.FormatBundleName(_osType);
				newBuild.assetBundleName = newBuild.assetBundleName.Replace("/", "").ToLower();

				buildList.Add(newBuild);

				Debug.Log("build assetbundle:" + _GetBundleBuildOutputPath(item, true));
			}
		}

		//  번들 빌드
		AssetBundleManifest manifest = BuildPipeline.BuildAssetBundles(AssetBundleBuilder.bundleOutputPath + "/", buildList.ToArray(), options, eBuildTarget);

		if (manifest != null)
		{
			_RefreshEachBundlesVersionAndDate(rebuildList);

			//foreach (var item in rebuildList)
			//{
			//	string assetBundleName = item.FormatBundleName(_osType);
			//	assetBundleName = assetBundleName.Replace("/", "");

			//	string[] bundleNames = manifest.GetAllDependencies(assetBundleName);

			//	m_CurrentMgr.AddDependenciesFromBundleName(assetBundleName, bundleNames, _osType);
			//}
		}
		else
		{
			Debug.Log("mainfest null-------");
		}
		return manifest;
	}

	public static void FtpDeleteFile(string path)
	{
	}

	static void _CompressAndUploadAllBundles(List<AssetBundleInfoEx> buildList, bool isNewFolderStructure = false)
	{
		float fProgress = 0.0f;

		int nCount = 0;

		// ftp 업로드 한다

		for (int i = 0; i < buildList.Count; i++)
		{
			AssetBundleInfoEx item = buildList[i];
			Debug.Log("FtpCreateDir:" + item.GetBundleMidPath(true, isNewFolderStructure));
			FtpCreateDirectory("", item.GetBundleMidPath(true, isNewFolderStructure));

			_CompressAndUploadEachBundle(item, _serviceType, _osType, _useLZMA, isNewFolderStructure);

			fProgress = (nCount / (float)buildList.Count) * 100.0f;
			nCount = nCount + 1;

			Debug.Log("Upload ... : " + item.GetBundleUploadUrl(_osType) + " progress :" + fProgress);
			EditorUtility.DisplayProgressBar("AssetBundleBuilder", "Upload ... : " + item.GetBundleUploadUrl(_osType), fProgress);
		}

		Debug.Log("upload complete rebuild");
	}

	static void _CompressAndUploadEachBundle(AssetBundleInfoEx item, string serviceType, string szOsType, bool useLZMA, bool isNewFolderStructure = false)
	{
		string srcFileName = _GetBundleBuildOutputPath(item);
		string destFileName = _GetBundleBuildOutputPath(item, true);

		File.Delete(destFileName);

		if (useLZMA)
		{
			lzma.setProps(5);
			lzma.LzmaUtilEncode(srcFileName, destFileName);
		}
		else
		{
			// ionic안쓰는 버전으로 재작성 필요.
			//using (ZipFile zip = new ZipFile())
			//{
			//	zip.AddFile(srcFileName, ""); // 두번째인자는 압축안에 들어가는 디렉토리 강제 설정임
			//	zip.Save(destFileName);
			//}
		}

		FileInfo fileInfo = new FileInfo(destFileName);
		item.m_compressedSize = (int)fileInfo.Length;

		string uploadUrl = item.GetBundleUploadUrl(szOsType, true, isNewFolderStructure);
		if (uploadUrl.ToLower().StartsWith("ftp"))
			FtpUpload(uploadUrl, destFileName);
		else
		{
			CopyFile(destFileName, uploadUrl);
		}

		//}
		//else
		//{
		//	FtpUpload(item.GetBundleUploadUrl(szOsType, false), _GetBundleBuildOutputPath(item, false));
		//}
	}


	public static void FtpUpload(string remotepath, string localpath)
	{
		FileInfo fileInf = new FileInfo(localpath);
		FtpWebRequest reqFTP;
		try
		{
			reqFTP = (FtpWebRequest)FtpWebRequest.Create(remotepath);
			reqFTP.Credentials = new NetworkCredential(AssetBundleConfig.m_UploadID, AssetBundleConfig.m_UploadPW);
			reqFTP.KeepAlive = true;
			reqFTP.Method = WebRequestMethods.Ftp.UploadFile;
			reqFTP.UseBinary = true;
			reqFTP.ContentLength = fileInf.Length;
			
			int buffLength = 2048;
			byte[] buff = new byte[buffLength];
			int contentLen;
			FileStream fs = fileInf.Open(FileMode.Open, FileAccess.Read, FileShare.ReadWrite);

			Stream strm = reqFTP.GetRequestStream();
			contentLen = fs.Read(buff, 0, buffLength);
			while (contentLen != 0)
			{
				strm.Write(buff, 0, contentLen);
				contentLen = fs.Read(buff, 0, buffLength);
			}
			strm.Close();
			fs.Close();
		}
		catch (Exception ex)
		{
			Debug.LogError(ex.Message);
			throw;
		}
	}

	public static void CopyFile(string sourceFile, string destFile)
	{
		string szDestPath = Path.GetDirectoryName(destFile);

		if (!Directory.Exists(szDestPath))
		{
			Debug.Log("해당 폴더가 없어서 카피 도중 폴더를 만들었습니다 : " + szDestPath);
			Directory.CreateDirectory(szDestPath);
		}

		try
		{
			File.Copy(sourceFile, destFile, true);
		}
		catch (Exception e)
		{
			Debug.LogError("파일복사 도중 실패 : " + e);
			throw;
		}
	}

	public static void MoveFile(string sourceFile, string destFile)
	{
		string szDestPath = Path.GetDirectoryName(destFile);

		if (!Directory.Exists(szDestPath))
		{
			Directory.CreateDirectory(szDestPath);
		}

		try
		{
			File.Move(sourceFile, destFile);
		}
		catch (Exception e)
		{
			Debug.LogError("파일 이동중 실패 : " + e);
			throw;
		}
	}


	public static void FtpCreateDirectory(string parent, string path)
	{
		if (path == null || path.Length == 0)
			return;

		if (path.StartsWith("/"))
		{
			path = path.Remove(0, 1);
		}

		string apath;
		string remainpath;
		string makepath;

		if (path.IndexOf("/") != -1)
		{
			apath = path.Substring(0, path.IndexOf("/"));
			remainpath = path.Substring(path.IndexOf("/"));
		}
		else
		{
			apath = path;
			remainpath = "";
		}

		makepath = parent + "/" + apath;

		FtpWebRequest ftp;
		try
		{
			ftp = (FtpWebRequest)FtpWebRequest.Create(AssetBundleConfig.m_uploadRootUrl + makepath);
			ftp.Method = WebRequestMethods.Ftp.MakeDirectory;
			ftp.UseBinary = true;
			ftp.UsePassive = true;
			ftp.Credentials = new NetworkCredential(AssetBundleConfig.m_UploadID, AssetBundleConfig.m_UploadPW);
			FtpWebResponse response = (FtpWebResponse)ftp.GetResponse();
			Stream ftpStream = response.GetResponseStream();
			ftpStream.Close();
			response.Close();
		}
		catch (Exception/*-- ex --*/)
		{
			//Debug.Log(makepath + " - " + ex.Message);
		}

		FtpCreateDirectory(makepath, remainpath);
	}

	static void _RefreshEachBundlesVersionAndDate(List<AssetBundleInfoEx> rebuildedList)
	{
		foreach (var item in rebuildedList)
		{
			FileInfo fileInfo = new FileInfo(_GetBundleBuildOutputPath(item));

			if (fileInfo != null)
			{

#if !__UnitProject__
				long _dateUpdateValueMs = ClockManager.LocalDateTimeToUtcTick(fileInfo.LastWriteTime) / TimeSpan.TicksPerMillisecond;
#else
					long _dateUpdateValue = DateUtil.LocalDateTimeToTimestamp(fileInfo.LastWriteTime);
#endif
				item.m_size = (int)fileInfo.Length;

				using (FileStream stream = fileInfo.OpenRead())
				{
					using (CrcStream crcStream = new CrcStream(stream))
					{
						byte[] buffer = new byte[4096];
						while (crcStream.Read(buffer, 0, buffer.Length) > 0)
						{ }
						item.m_crc = (int)crcStream.ReadCrc;
					}
				}
				item.m_dateUpdate = _dateUpdateValueMs;
				item.m_nVersion = _bundleVersion;
			}
		}
	}


	static string _GetBundleBuildOutputPath(AssetBundleInfoEx bundleInfo, bool makeZip = false)
	{
		return bundleOutputPath + bundleInfo.FormatBundleName(_osType, makeZip).ToLower();
	}

	static void _ClearOutputFolder()
	{
		DirectoryInfo dir = new DirectoryInfo(AssetBundleBuilder.bundleOutputPath);
		if (!dir.Exists)
			return;
		foreach (FileInfo file in dir.GetFiles())
		{
			file.Delete();
		}
	}

	static AssetBundleResourceInfo _AddResource(string szResourceFullPath, int dependencyDepth, int nIndividual = 0)
	{
		if (File.Exists(szResourceFullPath) == false)
			return null;

		if (AssetBundleInfo.HasIgnoreExtension(szResourceFullPath) == true)
			return null;
		if (szResourceFullPath.Contains(".fbm/"))
			return null;
		string szlowerResourcePath = AssetBundleResourceInfo.GetRemoveExtPath(szResourceFullPath).ToLower();

		if (_resourceMap.ContainsKey(szlowerResourcePath) == true)
			return null;

		AssetBundleResourceInfo resource = new AssetBundleResourceInfo();
		resource.fullPath = szResourceFullPath;
		resource.m_szResourcePath = szResourceFullPath.Remove(szResourceFullPath.LastIndexOf(@"/"));
		resource.m_szResourceName = szResourceFullPath.Substring(szResourceFullPath.LastIndexOf(@"/"));

		// Atlas폴더는 prefab, material, image파일이름이 모두 같으므로 번들 룰에 위반된다. 이 중 prefab 에셋만 리소스로 등록하자.
		if (szlowerResourcePath.Contains("gui/atlas/"))
		{
			if (_GetPureAssetName(resource.m_szResourcePath) == _GetPureAssetName(resource.m_szResourceName))
				if (!szResourceFullPath.EndsWith(".prefab"))
					return null;
		}

		//if (!FrApplication.IsMobile)
		{
			FileInfo fileInfo = new FileInfo(szResourceFullPath);
			resource.m_dateResource = fileInfo.LastWriteTime;
			resource.m_lResourceSize = fileInfo.Length;

			FileInfo metaFileInfo = new FileInfo(szResourceFullPath + @".meta");
			resource.m_dateMetaResource = metaFileInfo.LastWriteTime;
			resource.m_lMetaResourceSize = metaFileInfo.Length;
		}


		string szAssetBundlePath = resource.m_szResourcePath.Remove(resource.m_szResourcePath.LastIndexOf(@"/"));
		string szAssetBundleName = resource.m_szResourcePath.Substring(resource.m_szResourcePath.LastIndexOf(@"/"));

		// 버그 수정 
		// 개별 빌드시에 오동작 체크 
		if (nIndividual == 1)
		{
			szAssetBundlePath = AssetBundleResourceInfo.GetRemoveExtPath(szResourceFullPath);
			szAssetBundleName = szAssetBundlePath.Substring(szAssetBundlePath.LastIndexOf(@"/"));
		}

		string szAssetBundleFullPath = szAssetBundlePath + szAssetBundleName;

		resource.m_AssetBundleKey = szAssetBundleFullPath;
		resource.m_nProperty = nIndividual;  // 특성을 저장

		AssetBundleInfoEx assetBundleInfo = null;

		if (_bundleMap.ContainsKey(szAssetBundleFullPath) == true)
		{
			assetBundleInfo = _bundleMap[szAssetBundleFullPath];
		}
		else
		{
			//// 번들정보 생성

			// 메타파일이 누락되었거나, 중복되었나 체크.
			string filePath = (nIndividual == 1 ? szResourceFullPath : szAssetBundleFullPath);
			if (!_IsSvnStatusNormal(filePath + ".meta"))
				throw new Exception("번들이름생성을 위한 meta파일의 로컬 변경이 감지되었습니다(커밋여부, GUID중복여부 체크바람): " + filePath + ".meta");

			assetBundleInfo = new AssetBundleInfoEx();

			assetBundleInfo.m_nVersion = @"0";

			assetBundleInfo.m_szAssetBundlePath = szAssetBundlePath;

			assetBundleInfo.m_szAssetRealBundleName = szAssetBundleName;

			assetBundleInfo.GenerateBundleName(szResourceFullPath, szAssetBundleFullPath, nIndividual);

			_bundleMap.Add(szAssetBundleFullPath, assetBundleInfo);

			if (dependencyDepth > 0)
				Debug.Log("<color=cyan>Create Bundle (종속" + dependencyDepth + "차 체크 리소스에 의해):" + szAssetBundleFullPath + "</color>");
		}

		assetBundleInfo.m_ResourceList.Add(szlowerResourcePath, resource);

		_resourceMap.Add(szlowerResourcePath, resource);

		FrDebug.Log("Add Resources - @" + szlowerResourcePath);


		return resource;
	}

	static string _GetPureAssetName(string path)
	{
		int lastSlash = path.LastIndexOf('/');
		string assetName = path.Substring(lastSlash == -1 ? 0 : lastSlash+1);
		int lastDot = assetName.LastIndexOf('.');
		if (lastDot != -1)
			assetName = assetName.Substring(0, lastDot);
		return assetName;
	}
	// SVN상태가 Normal인지 검사. 빌드시 유니티에 의해 메타파일이 변경되었거나 새로 생성되었다면 false를 리턴한다.
	static bool _IsSvnStatusNormal(string metaFilePath)
	{
		if (_osType == "ios")
			return true;

		// 결과텍스트는 'M            40912        3 user        Abc.meta' 형태이며,
		// 첫 문자가 상태를 뜻한다. ' '(변경없음), M(Modified), I(Ignored) 등등

		string result = BuildUtil.ExecuteCommand("svn status \"" + metaFilePath + "\" -v");

		//Debug.Log("SVN STATUS <color=orange>" + metaFilePath + "</color> " + result);

		if (string.IsNullOrEmpty(result) || result.Length < 1) // 실행에러
			throw new Exception("svn 명령어를 실행할 수 없습니다. 환경설정 Path등을 확인하세요.");
		
		return (result[0] == ' ');
	}

	static string _RemoveExt(string path)
	{
		string ext = Path.GetExtension(path);
		if (string.IsNullOrEmpty(ext))
			return path;

		return path.Remove(path.LastIndexOf(ext));
	}


	/// <summary>
	/// 번들 빌드 시작점
	/// </summary>
	public static void DevMode_Android_BundleBuild()
	{
		_BundleBuildCommon("android");
	}

	public static void DevMode_iOS_BundleBuild()
	{
		_BundleBuildCommon("ios");
	}

	static void _BundleBuildCommon(string osType)
	{
		// 번들버전 옵션
		string bundleVersion = BuildUtil.GetCmdArgAsString("-bundleVersion", AssetBundleConfig.INITIAL_BUNDLE_VERSION);

		// 서비스타입 옵션
		string serviceType = BuildUtil.GetCmdArgAsString("-serviceType", "Dev");

		bool forceRebuild = BuildUtil.GetCmdArgAsString("-forceRebuild", "false").ToLower() == "true";

		bool useLZMA = BuildUtil.GetCmdArgAsString("-LZMA", "false").ToLower() == "true";

		bool cleanBuild = BuildUtil.GetCmdArgAsString("-cleanBuild", "false").ToLower() == "true";

		bool isNewFolderStructure = BuildUtil.GetCmdArgAsString("-isNewFolderStructure", "false").ToLower() == "true";

		// Output경로
		_bundleOutputPathOverride = BuildUtil.GetCmdArgAsString("-bundleRepository");

		Debug.Log("bundleOutputPathOverride:" + _bundleOutputPathOverride);

		StartBuild(bundleVersion, serviceType, osType, forceRebuild, useLZMA, cleanBuild, isNewFolderStructure);
	}
}
