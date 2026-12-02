using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class FpsHudUi : UiCtrl
{
	public GameObject _fpsFrameGo;
	public UILabel _fpsLb;

	public GameObject _serverTimeFrameGo;
	public UILabel _serverTimeLb;

	public GameObject _resolutionFrameGo;
	public UILabel _resolutionLb;

	public float _updateInternal = 0.5F;
	public int _decimal = 1;

	float accum = 0f;
	int frames = 0;

	float _timeLeft;

	public static FpsHudUi Instance = null;

	public bool fpsEnabled
	{
		set
		{
			_fpsFrameGo.SetActive(value);
		}
		get
		{
			return _fpsFrameGo.activeInHierarchy;
		}
	}
	public bool serverTimeEnabled
	{
		set
		{
			_serverTimeFrameGo.SetActive(value);
		}
		get
		{
			return _serverTimeFrameGo.activeInHierarchy;
		}
	}
	public bool resolutionEnabled
	{
		set
		{
			_resolutionFrameGo.SetActive(value);
		}
		get
		{
			return _resolutionFrameGo.activeInHierarchy;
		}
	}

	protected override void OnInit()
	{
		Instance = this;
		_timeLeft = _updateInternal;

		_fpsFrameGo.SetActive(false);
		_serverTimeFrameGo.SetActive(false);

		//connectionTestResult = @"SM:" + SystemInfo.systemMemorySize + @" GM:" + SystemInfo.graphicsMemorySize;
		//StartCoroutine(TestConnection());
	}
	protected override void OnClose()
	{

	}


	protected override void OnUpdate()
	{
		if (fpsEnabled)
		{
			_timeLeft -= Time.deltaTime;
			accum += Time.timeScale / Time.deltaTime;
			++frames;

			if (_timeLeft <= 0.0)
			{
				// display two fractional digits (f2 format)
				float fps = accum / frames;
				_fpsLb.text = fps.ToString("0.0");// + " BundleCnt:" + AssetBundleLoadModule.m_LoadAssetBundle.Count + " (" + (0.2f * AssetBundleLoadModule.m_LoadAssetBundle.Count) + "M)";
				_timeLeft = _updateInternal;
				accum = 0.0F;
				frames = 0;
			}
		}

		if (serverTimeEnabled)
		{
			_serverTimeLb.text = DateUtil.FormatTime_HHMMSS(ServerClock.Time.Ticks);
		}

		UIRoot uiRoot = UIRoot.list.Count > 0 ? UIRoot.list[0] : null;

		if (resolutionEnabled && uiRoot != null)
		{

			_resolutionLb.text = string.Format("Real:{0}x{1}\nResMgr:{2}x{3}\n(prev:{4}x{5})\nNGUI:{6}x{7}",
				Screen.width, Screen.height,
				ResolutionManager.Instance._currScreenWidth, ResolutionManager.Instance._currScreenHeight,
				ResolutionManager.Instance._oldSW, ResolutionManager.Instance._oldSH,
				uiRoot.manualWidth, uiRoot.manualHeight
				);
		}
	}

	public void OnClickResolutionUpdate()
	{
		ResolutionManager.Instance.DoUpdate();
	}

	//string connectionTestResult = string.Empty;

	//IEnumerator TestConnection()
	//{
	//	// www.google.com로의 연결성 테스트

	//	float timeTaken = 0.0F;
	//	float maxTime = 2.0F;

	//	while (true)
	//	{
	//		Ping testPing = new Ping("216.58.221.4");

	//		timeTaken = 0.0F;

	//		while (!testPing.isDone)
	//		{

	//			timeTaken += Time.deltaTime;


	//			if (timeTaken > maxTime)
	//			{
	//				connectionTestResult = string.Empty;
	//				break;
	//			}

	//			yield return null;
	//		}
	//		if (timeTaken <= maxTime)
	//		{
	//			connectionTestResult = "(ping: " + timeTaken.ToString("f2") + ")";
	//			yield return new WaitForSeconds(1);
	//		}
	//		yield return null;
	//	}
	//}
}
