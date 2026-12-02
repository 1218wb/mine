using UnityEngine;
using System.Collections;

public static class FrApplication
{
	public static AppType AppType { get; set; } = AppType.Client;

	public static BuildMode BuildMode { get; private set; }

	public static bool IsLiveMode { get { return BuildMode == BuildMode.Live; } }
	public static bool IsQAMode { get { return BuildMode == BuildMode.QA; } }
	public static bool IsDevMode { get { return BuildMode == BuildMode.Dev; } }

	public static bool UseMsgpack { get; private set; }
	/// <summary>
	/// 주의. BuildTarget이 Android인가(모바일 환경임을 뜻하는 것이 아님). 주의: 에디터에서도 이값은 true일 수 있음.
	/// </summary>
	public static bool IsAndroid { get; private set; }
    public static bool IsIPhone { get; private set; }

	public static bool IsMobileAndroid { get; private set; }

	public static bool IsMobileIPhone { get; private set; }

	public static bool IsMobile { get; private set; }
	
	public static bool UseTranslatedMaker { get; set; }

	public static int GetOsType()
	{
		if (Application.platform == RuntimePlatform.Android || IsAndroid) 
		{
#if UNITY_EDITOR
			PrefBool testIosBundle = new PrefBool("Editor.TestIosbundleDownload", false);
			if (testIosBundle.value)
				return OsType.Ios;
#endif

			return (int)OsType.Android;

		} 
		else if (Application.platform == RuntimePlatform.IPhonePlayer || IsIPhone) 
		{
			return (int)OsType.Ios;
		} 

		return (int)OsType.Pc;
	}

	public static string GetDeviceId()
	{
#if UNITY_EDITOR
		if (!string.IsNullOrEmpty(DeveloperConfig.Instance.deviceIdOverride))
			return DeveloperConfig.Instance.deviceIdOverride;
#endif
		return SystemInfo.deviceUniqueIdentifier;
	}

    public static int GetOsVersion()
    {
        string osVersion = SystemInfo.operatingSystem;
		FrDebug.Log("SystemInfo.operatingSystem:" + osVersion);
		
		if (FrApplication.IsMobileIPhone == true) 
        {
            int index = osVersion.LastIndexOf(" ");
            osVersion = osVersion.Remove(0, index + 1);

            int version = -1;

            if (!int.TryParse(osVersion.Substring(0, osVersion.IndexOf(".")), out version))
            {
                FrDebug.Log("int.TryParse = false");
            }

            return version;
        } 

        return 0;
    }

    public static bool IsIPhoneOS9()
    {
        if (FrApplication.GetOsVersion() >= 9 && FrApplication.IsMobileIPhone)
        {
            return true;
        }

        return false;
    }

	public static bool IsForceLogging
	{
		get
		{
#if FORCE_LOGGING
			return true;
#else
			return false;
#endif
		}
	}

	public static bool IsDebugKeystoreMode
	{
		get
		{
#if USE_DEBUG_KEYSTORE
			return true;
#else
			return false;
#endif
		}
	}


	public static MarketType marketType
	{
		get
		{
#if ONE_STORE
			return MarketType.OneStore;
#else
			switch (GetOsType())
			{
				case OsType.Ios:
					return MarketType.AppStore;
				case OsType.Android:
					return MarketType.GooglePlay;
			}
				return MarketType.GooglePlay;
#endif
		}
	}

	public static string safeDataPath
	{
		get
		{
			if (FrApplication.IsMobileIPhone)
				return Application.temporaryCachePath;
			else
				return Application.persistentDataPath;
		}
	}
	///////////////////////////////////////////////////////////////////////////////////////////////
	// Static 초기화

	static FrApplication()
	{

#if FR_LIVE_MODE
		BuildMode = BuildMode.Live;
#elif (FR_QA_MODE)
		BuildMode = BuildMode.QA;
#else
		BuildMode = BuildMode.Dev;
#endif

#if UNITY_ANDROID
		IsAndroid = true;
#else
		IsAndroid = false;
#endif

#if UNITY_IPHONE
		IsIPhone = true;
#else
        IsIPhone = false;
#endif

#if UNITY_ANDROID && !UNITY_EDITOR
		IsMobileAndroid = true;
#else
		IsMobileAndroid = false;
#endif

#if UNITY_IPHONE && !UNITY_EDITOR
		IsMobileIPhone = true;
#else
		IsMobileIPhone = false;
#endif

#if (UNITY_ANDROID || UNITY_IPHONE) && !UNITY_EDITOR
        IsMobile = true;
#else
		IsMobile = false;
#endif

UseTranslatedMaker = (BuildMode == BuildMode.Dev);

#if MSGPACK
		UseMsgpack = true;
#endif

    }
}
