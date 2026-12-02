using UnityEngine;
using System;
using System.IO;
using System.Collections;
using System.Collections.Generic;
using System.Text;

public class NativePlugin : MonoBehaviour
{
	static NativePlugin _instance;

	public static NativePlugin Instance
	{
		get
		{
			if (_instance == null)
			{
				GameObject go = GameObject.Find("NativePlugin");
				if (go == null)
				{
					go = new GameObject(@"NativePlugin");
					_instance = go.AddComponent<NativePlugin>();
				}
			}
			return _instance;
		}
	}

	//--public string _code;

	static AndroidJavaObject _androidPlugin;

	void Awake()
	{
		_instance = this;

		if (FrApplication.IsMobileAndroid)
		{
			AndroidJavaClass androidJavaClass = new AndroidJavaClass(@"com.unity3d.player.UnityPlayer");
			if (androidJavaClass != null)
			{
				_androidPlugin = androidJavaClass.GetStatic<AndroidJavaObject>(@"currentActivity");
				androidJavaClass.Dispose();
			}
		}

		if(Application.isPlaying && transform.parent == null)
			DontDestroyOnLoad(gameObject);

		if (FrApplication.IsMobileAndroid)
		{
//			//유니티가 초기화 될때 리스너를 등록해줍니다.
//#if USE_APPGUARD
//			FrAndroidPlugin.Instance.SetUnityListener(gameObject.name, true);
//#else
//			FrAndroidPlugin.Instance.SetUnityListener(gameObject.name, false);
//#endif
		}

	}

	//앱 상태 체크
	void OnApplicationPause(bool pauseStatus)
	{
	}

	void Destroy()
	{
		if (_androidPlugin != null)
			_androidPlugin.Dispose();
		
		_instance = null;
	}

	public void SetUnityListener(string listener, bool s)
	{
		if (_androidPlugin != null)
		{
			int langType = (int)DeviceConfig.Instance.Lang;
			//Debug.Log("FrAndroidPlugin - SetUnityListener");
			_androidPlugin.Call(@"setUnityListener", listener, langType, s);
		}
	}

	public string GetCountryCode()
	{
		if (Application.isEditor)
			return "KR";

		if (_androidPlugin != null)
		{
			//return "KR";
			string countryCode = _androidPlugin.Call<string>("GetCountry");
			FrDebug.Log("CountryCode=" + countryCode);
			return countryCode;
		}
		else
		{
			return "";
		}
	}
	
	public void QuitApplication()
    {
        if (_androidPlugin != null)
        {
            _androidPlugin.Call(@"quitApplication");
        }
    }

}
