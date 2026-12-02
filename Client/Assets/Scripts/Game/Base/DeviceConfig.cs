using System;

/// <summary>
/// GameOption과 다르게 Application시작시 로드되는 설정. 계정과 상관없이 공유되는 설정이다.
/// </summary>
public class DeviceConfig
{
	public const int CURRENT_VERSION = 100;

	public int version;
	// 
	/// <summary>
	/// v100: 0=LowRate(20),1=MideumRate(40),2=HighRate(60)
	/// v101: 0=20FPS, 1=30FPS, 2=40FPS, 3=60FPS
	/// </summary>
	public int FrameRateType; 
	public float BgmVolume;
	public float FxVolume;
	public bool BgmSoundOff;
	public bool FxSoundOff;

	public bool KeepScreenOn;
	public bool Vibration;
	public bool AutoTopOff;
	public bool AutoReBuy;
	public bool BonusPush;
	public bool MessagePush;

	public int langIdx;
	public int AccountType;
	public string DevAccountId;
	/// <summary>
	/// DevOption열기동작(대각선 드래깅)에 의해 켜진다. 일단 한번 켜지면 재설치전엔 영구히 true값을 유지하고
	/// 그 이후로는 앱기동 후 CheckVersion전에 문제가 발생했을 때 로그 출력 및 확인이 가능해진다.
	/// </summary>
	public bool FrontLog;

	public DeviceConfig()
	{
		version = CURRENT_VERSION;
		FrameRateType = 3; // 60 FPS
		BgmVolume = 1;
		FxVolume = 1;
		KeepScreenOn = false;
		Vibration = true;

		langIdx = -1;
	}

	public bool useServerPush
	{
		get
		{
			//if(FrApplication.IsMobileAndroid)
			//{
			//	return FrAndroidPlugin.Instance.GetDefaultPushStatus();
			//}
			//else if (FrApplication.IsMobileIPhone)
			//{
			//	return FrIOSPlugin.Instance.GetDefaultPushState();
			//}

			return false;
		}
	}

    public bool useNightPush
    {
        get
        {
			//if (FrApplication.IsMobileAndroid)
			//{
			//	return FrAndroidPlugin.Instance.GetDefaultPushStatus() == true && FrAndroidPlugin.Instance.GetNightPushStatus() == true;
			//}
			//else if (FrApplication.IsMobileIPhone)
			//{
			//	return FrIOSPlugin.Instance.GetDefaultPushState() == true && FrIOSPlugin.Instance.GetNightPushState() == true;
			//}

			return false;
        }
    }


	public LangType Lang
	{
		get
		{
			if (langIdx == -1)
				langIdx = (int)FrUtil.GetDeviceLanguage();
			return (LangType)langIdx;
		}
		set
		{
			langIdx = (int)value;

			if (!I18N.CanLocalizable((LangType)langIdx))
				langIdx = (int)LangType.ENG;
		}
	}

	static DeviceConfig _instance = null;

	public static DeviceConfig Instance
	{
		get {
			if (_instance == null)
			{
				_instance = _Load();
			}
			return _instance;
		}
	}

	static DeviceConfig _Load()
	{
		string json = FileManager.LoadText(FrApplication.safeDataPath + @"/DeviceConfig.dat");
		if (string.IsNullOrEmpty(json))
		{
			return new DeviceConfig();
		}
		try
		{
			DeviceConfig config = FrUtil.JsonToObj<DeviceConfig>(json);
			if (config == null)
				return new DeviceConfig();
		
			if (config.version < CURRENT_VERSION)
				_Upgrade(config);

			return config;
		}
		catch (Exception e)
		{
			FrDebug.Log(e.Message);
			return new DeviceConfig();
		}
	}

	static void _Upgrade(DeviceConfig option)
	{
		//버전교체에 따른 작업
		if (option.version < CURRENT_VERSION)
		{
		}
		option.version = CURRENT_VERSION;
	}

	public static void Save()
	{
		string json = FrUtil.ObjToJson(_instance);
		try
		{
			FileManager.SaveText(FrApplication.safeDataPath + @"/DeviceConfig.dat", json);
		}
		catch (Exception e)
		{
			GuiManager.Instance.ShowMsgBox(null, @"Couldn't save the device config:\n\n" + e.Message);
		}
	}

	public static void Reset()
	{
		_instance = new DeviceConfig();

		Save();
	}

}
