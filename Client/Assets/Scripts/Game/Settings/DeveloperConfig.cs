using CodeStage.AntiCheat.ObscuredTypes;


public class DeveloperConfig
{
	public static DeveloperConfig _devInstance;
	public static DeveloperConfig _liveInstance = new DeveloperConfig(); // for live 환경
	public static DeveloperConfig Instance
	{
		get
		{
#if !UNITY_EDITOR
			if (FrApplication.IsLiveMode)
			{
				return _liveInstance;
			}
			else
#endif
			{
				if (_devInstance == null)
				{
					_Load();
				}
				return _devInstance;
			}
		}
	}

	static void _Load()
	{
		string json = ObscuredPrefs.GetString(@"DeveloperConfig");
		if(string.IsNullOrEmpty(json))
		{
			_devInstance = new DeveloperConfig();
			return;
		}

		try
		{
			_devInstance = FrUtil.JsonToObj<DeveloperConfig>(json);
		}
		catch (System.Exception e)
		{
			FrDebug.Warning(e.Message + "\n" + e.StackTrace);
		}
		if (_devInstance == null)
			_devInstance = new DeveloperConfig();

		//ExceptionUtil.Throw(_instance != null, @"Cannot deserialize Developer Config.");
	}

	public static void Save()
	{
		if (_devInstance != null)
		{
			string json = FrUtil.ObjToJson(_devInstance);
			ObscuredPrefs.SetString(@"DeveloperConfig", json);
		}
	}

	public int versionOverride = 0;
	public string deviceIdOverride;

	public bool skipFrontServer;

    // 스크립트에 자신만의 코드를 심어서 테스트 하는 경우, 안전을 위해 조건문으로 활용한다.
	// 예) if(DeveloperConfig.Instance.codeTest == "uk_test") { ... }
	public string codeTest;

	public class AITest
	{
		public int randomSeed;
	}
	public AITest aiTest = new AITest();

	public class Network
	{
		public bool bluntMode; // 서버디버깅용. (Timeout처리 없음, Ping보내지 않음, 등등)
		public float overrideNetworkTimeout;
		public int forceNetError;
		public string forceNetErrorFilterCmd;
		public bool ignoreFirstResp; // 재시도 테스트용. true인 경우 1차 응답을 항상 버린다(무시한다)
	}
	public Network network = new Network();

	public class TestCfg
	{
		public bool NoAutoHandCommit;
	}

	public TestCfg Test = new TestCfg();

	//public string loginId;
	public int forceRegion;
	public bool enableBundleDownload;
	public bool dontUseSceneAsyncLoad;
	public bool CotentUnlock;
}
