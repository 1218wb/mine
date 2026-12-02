//#define __UnitProject__
//#define __BundleBuildTest__

using UnityEngine;
using System.Collections;
using System;
using System.Collections.Generic;
using System.Runtime.Serialization.Formatters.Binary;
using System.IO;
#if UNITY_EDITOR
using UnityEditor;
#endif

public static class AssetBundleConfig
{
    public static string m_LocalPath = Application.persistentDataPath + @"/"; //번들파일을 받을 파일으 패스

#if __BundleBuildTest__

	public static string m_uploadRootUrl = @"ftp://192.168.0.202:22100/Client/";
	public static string m_downloadRootUrl = @"http://192.168.0.202:8221/Client/";

#else

    // 플레이 어스 번들 다운로드 테스트 위치
    public static string m_uploadRootUrl;
    public static string m_downloadRootUrl;

#endif	

	public static string m_projectPath = Application.dataPath + @"/";


    public static string m_UploadID;
    public static string m_UploadPW;

	
	static AssetBundleMasterInfo _masterFileInfo = new AssetBundleMasterInfo();

    static AssetBundleConfig()
    {
#if UNITY_EDITOR
        m_UploadID = @"fr";
        m_UploadPW = @"play0502";

		m_uploadRootUrl = @"ftp://192.168.1.55/Bundle/";
		//m_uploadRootUrl = @"\\super-pc\Jenkins build\Bundle\";
        m_downloadRootUrl = @"http://playearth.iptime.org:81/image/";  
#endif
        //안드로이드 일떄 패스를 바꿔준다
        if(FrApplication.IsMobileAndroid)
        {
            AndroidJavaClass jc = new AndroidJavaClass("com.unity3d.player.UnityPlayer");
            AndroidJavaObject currentActivity = jc.GetStatic<AndroidJavaObject>("currentActivity");
			//CHECK AndroidJavaObject.Call
			AndroidJavaObject fileObject = currentActivity.Call<AndroidJavaObject, int>("getExternalFilesDir", null);
            m_LocalPath = fileObject.Call<string>("getPath") + @"/";
        }
        else if (FrApplication.IsMobileIPhone)
        {
            m_LocalPath = Application.temporaryCachePath + @"/"; //번들파일을 받을 파일으 패스
        }
    }

	public static void ResetContent()
	{
		_masterFileInfo = new AssetBundleMasterInfo();
	}

	public static AssetBundleMasterInfo GetMasterFileInfo()
	{
        if (_masterFileInfo.bundleEntries.Count == 0)
		{
            //마스터 파일에 관한 정보가 없으면 로컬에 있는 마스터 파일을 불러온다.
			_masterFileInfo.LoadFromFile(AssetBundleConfig.m_LocalPath + @"BundleMasterFileInfo.bundlelist");
		}

		return _masterFileInfo;
	}

	public static string BUNDLE_VERSION
	{
		get
		{
			return GetMasterFileInfo().bundleVersion;
		}
	}
	public const string INITIAL_BUNDLE_VERSION = @"1111";

	//public const int BundleFileHeaderSize = 4 + 8 + 4 + 4; // 20바이트. version + creation time + bundle crc + bundle size

	///// <summary>
	///// // 오리지널 번들파일에 헤더를 붙인 커스텀 번들파일들을 저장할 폴더. PathData폴더 하위에 생긴다.
	///// </summary>
	//public static string GetBundleBuildOutputPathRootForCustomBundles(string serviceType)
	//{
	//	return AssetBundleConfig.m_LocalPath + AssetBundleConfig.m_bundle_outputPath + @"/" + serviceType + @"/Custom";
	//}
	
}


[Serializable]
public class AssetBundleResourceInfo
{
	public string fullPath;
    public string m_szResourceName = @"";

	public string m_szResourcePath = @"";

	public long m_lResourceSize = 0;

	public DateTime m_dateResource;

	public long m_lMetaResourceSize = 0;

	public DateTime m_dateMetaResource;

	public string m_AssetBundleKey = @"";

	public int m_nProperty = 0;

    [NonSerialized]
	public UnityEngine.Object assetObj = null;

    public void Clear()
    {
    
    }

	public void UnLoad()
	{
	
	}

	public int GetProperty()
	{
		return m_nProperty;
	}

    public static bool IsEqual(AssetBundleResourceInfo resourceInfo)
    {
		string szResource = resourceInfo.GetResourceFullPath();

        if (File.Exists(szResource) == false)
            return false;

        FileInfo fileInfo = new FileInfo(szResource);

        if (resourceInfo.m_lResourceSize != fileInfo.Length)
            return false;

        if (resourceInfo.m_dateResource != fileInfo.LastWriteTime)
            return false;

        if (File.Exists(szResource + @".meta") == true)
        {
            FileInfo metaFileInfo = new FileInfo(szResource + @".meta");

            if (resourceInfo.m_lMetaResourceSize != metaFileInfo.Length)
                return false;

            if (resourceInfo.m_dateMetaResource != metaFileInfo.LastWriteTime)
                return false;
        }

        return true;
    }

    public static string GetRemoveExtPath(string szResourceFullPath)
    {
        string ext = Path.GetExtension(szResourceFullPath);
        if (ext == null || ext.Length < 1)
            return szResourceFullPath;

        return szResourceFullPath.Remove(szResourceFullPath.LastIndexOf(ext));
    }

	public string GetResourceFullPath()
	{
		return m_szResourcePath + m_szResourceName;
	}
}

public class AssetBundleInfo
{
	public int m_nPriority = 0;

	public string m_nVersion = @"0";

	public string m_szAssetBundleName = @"";

	public string m_szAssetBundlePath = @"";

	public string m_szAssetRealBundleName = @"";

	public long m_dateUpdate;

	public int m_size;

	public int m_crc;

	public static string[] m_IgnoreExtension = { @".dll", @".zip" , @".ds_store"};
    [NonSerialized]    
    public AssetBundle m_AssetBundle = null;

	public bool m_bPreLoad = false; // 미리 로딩하는 경우는 번들을 반환하지 않는다.

	public bool m_downloadCompleted = false;

	public string FormatBundleName(bool bCompressed = false)
	{
		//--System.DateTime _DateUpdate = ClockManager.TimestampToLocalDateTime(m_dateUpdate);
		return FormatBundleName(FrUtil.GetPlatformName(), bCompressed);
	}
	public string FormatBundleName(string szPlatformName, bool bCompressed = false)
	{
		if (bCompressed == false)
			return m_szAssetBundleName + @"_" + szPlatformName + @".frab";
		else
			return m_szAssetBundleName + @"_" + szPlatformName + @".frzp";
	}

	//public string GetBundleDownloadUrl()
	//{
	//	return GetBundleDownloadUrl(FrUtil.GetPlatformName(), true);
	//}

	public string GetBundleMidPath(bool bVersionAdd = false, bool isNewFolderStructure = false)
	{
		if (bVersionAdd == true)
			//return @"[" + Convert.ToString(m_nVersion) + @"_" + FrUtil.GetPlatformName() + @"]"; /*+ m_szAssetBundlePath;*/
			return AssetBundlePathUtil.GetBundleMidPath(m_nVersion, isNewFolderStructure);
		else
			return m_szAssetBundlePath;
	}

    public static bool HasIgnoreExtension(string path)
    {
        string ext = Path.GetExtension(path);
        foreach (var item in m_IgnoreExtension)
        {
            if (item == ext)
                return true;
        }
        return false;
    }
}

// 번들 빌드용
public class AssetBundleInfoEx : AssetBundleInfo
{
	public int m_compressedSize; // 압축후 크기
	public Dictionary<string, AssetBundleResourceInfo> m_ResourceList = new Dictionary<string, AssetBundleResourceInfo>();

	public void GenerateBundleName(string szResourceFullPath, string szAssetBundlePath, int nIndividual)
	{

#if UNITY_EDITOR

		string sGUID = AssetDatabase.AssetPathToGUID(szAssetBundlePath);

		if (nIndividual == 1)
		{
			sGUID = AssetDatabase.AssetPathToGUID(szResourceFullPath);
		}

		m_szAssetBundleName = m_szAssetRealBundleName + @"_" + sGUID;

#endif
	}

	public string GetBundleUploadUrl(string szPlatformName, bool bCompressed = false, bool isNewFolderStructure = false)
	{
		return AssetBundlePathUtil.GetAssetBundleUploadPath(this, szPlatformName, bCompressed, isNewFolderStructure);
	}
}

public static class AssetBundlePathUtil
{
	// 마스터 파일 이름 생성
	public static string FormatMasterFileName(string nVersion, string szDescName, string osType, bool isNewFolderStructure = false)
	{
		if (isNewFolderStructure)
			return @"masterfile.txt";
		else
			return @"frablist_" + szDescName + @"_" + nVersion + @"_" + osType + @".bundlelist";
	}

	// 마스터 파일을 저장하는 경로
	public static string GetMasterFileSavePath(string buildOutputDir, string bundleVersion, string szDescName, string osType, bool isNewFolderStructure = false)
	{
		return buildOutputDir + "/" + AssetBundlePathUtil.FormatMasterFileName(bundleVersion, szDescName, osType, isNewFolderStructure);
	}

	// 메니페스트 파일 업로드 경로
	public static string GetAssetBundleManifestUploadPath(string nVersion, string osType, bool isNewFolderStructure = false)
	{
		if (isNewFolderStructure)
			return AssetBundleConfig.m_uploadRootUrl + AssetBundlePathUtil.GetBundleMidPath(nVersion, isNewFolderStructure) + "/" + "AssetbundleManifest.frzp";
		else
			return AssetBundleConfig.m_uploadRootUrl + "[" + Convert.ToString(nVersion) + "_" + osType + @"]" + "/" + "AssetbundleManifest.frzp";
	}

	// 마스터 파일 업로드 경로
	public static string GetAssetBundleListRemoteUploadPath(string nVersion, string szDescName, string osType, bool isNewFolderStructure = false)
	{
		if (isNewFolderStructure)
			return AssetBundleConfig.m_uploadRootUrl + AssetBundlePathUtil.GetBundleMidPath(nVersion, isNewFolderStructure) + "/" + FormatMasterFileName(nVersion, szDescName, osType, isNewFolderStructure);
		else
			return AssetBundleConfig.m_uploadRootUrl + FormatMasterFileName(nVersion, szDescName, osType, isNewFolderStructure);
	}

	// 번들 파일 업로드 경로
	public static string GetAssetBundleUploadPath(AssetBundleInfo info, string szPlatformName, bool bCompressed = false, bool isNewFolderStructure = false)
	{
		return AssetBundleConfig.m_uploadRootUrl + info.GetBundleMidPath(true, isNewFolderStructure) + info.FormatBundleName(szPlatformName, bCompressed).ToLower();
	}

	// 마스터 파일 다운로드 경로
	public static string GetMasterFileRemoteURL(string nVersion, string szDescName, string osType)
	{
		return AssetBundleConfig.m_downloadRootUrl + AssetBundlePathUtil.GetBundleMidPath(nVersion, true) + "/" + FormatMasterFileName(nVersion, szDescName, osType, true);
	}

	// 번들 중간 경로 
	public static string GetBundleMidPath(string nVersion, bool isNewFolderStructure = false)
	{
		if (isNewFolderStructure)
			return Convert.ToString(nVersion) + "/" + FrUtil.GetPlatformName();
		else
			return @"[" + Convert.ToString(nVersion) + @"_" + FrUtil.GetPlatformName() + @"]";
	}
}
