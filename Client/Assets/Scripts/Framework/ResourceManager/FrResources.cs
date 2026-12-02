#if UNITY_EDITOR
using UnityEditor;
#endif
using UnityEngine;
using System;
using System.IO;

public class FrResources
{
    //-Dictionary<string, UIFont> _fontList;
    //-Dictionary<string, Shader> _shaderList;
	private static FrResources instance;

    public static FrResources Instance
    {
        get
        {
            if (instance == null)
            {
                instance = new FrResources();
            }

            return instance;
        }
    }

	bool bSimulatedOn
	{
		get
		{
			return !(DeveloperConfig.Instance.enableBundleDownload && Application.isPlaying);
		}
	}

    public void PostInit()
    {
	}

	/// <summary>
	/// 주어진 경로에 해당하는 에셋을 로드한다.
	/// </summary>
	/// <param name="tryVarResSuffix">variation로딩시도를 위한 리소스접미사. 문자열을 지정할 경우, 접미사를 붙인 경로를 우선적으로 시도한다.</param>
	public UnityEngine.Object Load(string path, string tryVarResSuffix = null)
	{
		return Load(path, typeof(UnityEngine.Object), tryVarResSuffix);
	}

	/// <summary>
	/// 주어진 경로에 해당하는 에셋을 로드한다.
	/// </summary>
	/// <param name="tryVarResSuffix">variation로딩시도를 위한 리소스접미사. 문자열을 지정할 경우, 접미사를 붙인 경로를 우선적으로 시도한다.</param>
	public UnityEngine.Object Load(string path, Type type, string tryVarResSuffix = null)
	{
		Debug.Log("FrResources.Load: " + path + " , " + type);
		FrDebug.Assert(type != null);

		UnityEngine.Object returnObj = null;

		if (Application.isPlaying 
			&& AssetBundleLoadModule.Instance != null &&
			AssetBundleLoadModule.Instance.GetUseBundle() == true)
		{
			returnObj = AssetBundleLoadModule.Instance.Load(path, type, tryVarResSuffix);
			//FrDebug.Log("bundle loading time : " + t.GetElapsedTime() + " path :" + path);
            
            if (returnObj != null)
				return returnObj;

			// 빠져 있는 경로를 찾기 위함
			FrDebug.Assert(returnObj == null, path);
		}
		else if (bSimulatedOn == true)
		{
			if (tryVarResSuffix != null)
				returnObj = FrResources._LoadLocal(path + tryVarResSuffix, type);

			if(returnObj == null)
				returnObj = FrResources._LoadLocal(path, type);

			if (returnObj != null)
				return returnObj;
		}

		if (tryVarResSuffix != null)
		{
			if (type == null)
				returnObj = Resources.Load(path + tryVarResSuffix);
			else
				returnObj = Resources.Load(path + tryVarResSuffix, type);
		}

		if (returnObj == null)
		{
			if (type == null)
				returnObj = Resources.Load(path);
			else
				returnObj = Resources.Load(path, type);
		}

#if UNITY_EDITOR
		// 대소문자가 일치하지 않으면 예외를 발생시킨다.
		if (returnObj != null)
		{
			string assetPath = AssetDatabase.GetAssetPath(returnObj.GetInstanceID());
			if (!assetPath.Contains(path))
				FrDebug.Error("Case sensitive File Name Error.\n\nWantName: " + Path.GetFileName(path) + "\nAssetName: " + Path.GetFileNameWithoutExtension(assetPath));
		}
#endif
		
		return returnObj;
	}

	public AsyncOperation LoadSceneAsync(string name)
	{
		AsyncOperation _async = null;

		if (AssetBundleLoadModule.Instance != null && AssetBundleLoadModule.Instance.GetUseBundle() == true)
		{
			_async = AssetBundleLoadModule.Instance.LoadScene(name);
		}
		else if (bSimulatedOn == true)
		{
			_async = AssetBundleLoadModule.LoadLevelLocal(name);
		}

		return _async;
	}

	//public void UnLoadLevelAsync(string name)
	//{
	//	if (AssetBundleLoadModule.Instance != null && AssetBundleLoadModule.Instance.GetUseBundle() == true)
	//	{
	//		AssetBundleLoadModule.Instance.UnLoadLevel(name);
	//	}
			
	//}

    public UnityEngine.Object LoadFromNonBundle(string path, Type type = null)
    {
           path = @"NonBundle/" + path;

            if (type == null)
                return Resources.Load(path);
            else
                return Resources.Load(path, type);
    }

	public void UnloadUnusedAssets()
	{
		FrDebug.Log(LogTags.AssetBundleTest, "UnloadUnusedAssets");
        Resources.UnloadUnusedAssets();
		System.GC.Collect();
	}

	// 에디터에서 에셋번들 모드가 아닐 시의 에셋 로더. 에셋번들 모드시 사용되는 'AssetBundleLoadModule.Load()'에 대응된다.
	public static UnityEngine.Object _LoadLocal(string name, System.Type type)
	{

		string fullName = FrameworkConst.RESOURCE_ROOT_DIR + name;
		UnityEngine.Object findObject = null;

		DirectoryInfo path = new DirectoryInfo(Path.GetDirectoryName(fullName));

		if (Directory.Exists(path.FullName) == false)
			return findObject;

#if UNITY_EDITOR

		// simulate 확인
		//findObject = SimulateLoad(fullName , type );

		//if (findObject != null)
		//	return findObject;

		string[] strFiles = FrResources._GetFindFileWildCard(fullName);

		string strTextExt = Path.GetExtension(fullName);

		string strFilePath = strFiles.Find(s =>
		{
			string sExt = Path.GetExtension(s);

			bool bForceExclude = (sExt.ToLower() == @".meta") || (sExt.ToLower() == @".anim");

			if (bForceExclude == true)
				return false;

			if (type == typeof(TextAsset))
			{
				if (strTextExt.ToLower() == @".bin" && sExt.ToLower() == @".bytes")  //.bin.bytes
					return true;
				else if (strTextExt.ToLower() == @"" && sExt.ToLower() == @".txt")   //.txt
					return true;
				else if (strTextExt.ToLower() == @"" && sExt.ToLower() == @".bytes" && s.Contains(@".bin") == false) //.bytes
					return true;
				else if (strTextExt.ToLower() == @"" && sExt.ToLower() == @".csv") //.csv
					return true;
				else
					return false;
			}

			return true;

		});

		if (string.IsNullOrEmpty(strFilePath) == true)
		{
			strFilePath = fullName;
		}

		string strResourceName = Path.GetDirectoryName(fullName) + @"/" + Path.GetFileName(strFilePath);

		findObject = AssetDatabase.LoadMainAssetAtPath(strResourceName);

#endif

		return findObject;

	}

	static string[] _GetFindFileWildCard(string szPath)
	{
		string[] files;

		DirectoryInfo path = new DirectoryInfo(Path.GetDirectoryName(szPath));

		string fileName = Path.GetFileName(szPath);


		// 확장자가 없다면 와일드카드를 붙여준다.
		string szExt = Path.GetExtension(fileName);

		string fileNameFilter = fileName;
		if (szExt == null || szExt == @"" || szExt == @".bin")
		{
			fileNameFilter += @".*";
		}

		if (Directory.Exists(path.FullName))
		{
			files = Directory.GetFiles(path.FullName, fileNameFilter, SearchOption.TopDirectoryOnly);

			// 대소문자가 일치하지 않으면 예외를 발생시킨다.
			for (int i = 0; i < files.Length; i++)
			{
				if (!files[i].Contains(fileName))
				{
					FrDebug.Error("Case sensitive File Name Error.\n\nWantName: " + fileName + "\nAssetName: " + Path.GetFileName(files[i]));
				}
			}
			return files;
		}
		else
		{
			return null;
		}
	}
}

