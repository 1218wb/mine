#define NO_CHECK_LOCALIZE // localize helper툴의 '로컬라이즈 안된 텍스트가 검색'에서 제외시킨다.
using UnityEngine;
using System.Collections;
using System;
using System.IO;
using System.Text;
using System.Net;
using System.Collections.Generic;
using System.Linq;

public class DevOptionCommonPageUi : DevOptionBasePageUi {

	string[] _timeScales = new string[] { "0.1", "0.2", "0.5", "1", "2", "5", "10", "20" };
	//string[] _serverRegions = new string[] { "강제안함", "SEA", "US", "EU", "CN", "KR" };
	//--DeveloperConfig _config;

	protected override void _InitScrollView(UIScrollView lview, UIScrollView rview)
	{
		//--_config = DeveloperConfig.Instance;

		if (_uiParam != null)
		{
			if (_uiParam.pageName == "Misc")
			{
				_InitMiscPage(lview, rview);
			}
			else if (_uiParam.pageName == "Panels")
			{
				_InitPanelsPage(lview, rview);
			}
			else if (_uiParam.pageName == "Bundles")
			{
				_InitBundlesPage(lview, rview);
			}
		}
		else
		{
			_InitMiscPage(lview, rview);
		}
	}

	public static PrefBool redmarkOff = new PrefBool("Redmark off");
	public static PrefBool diaOff = new PrefBool("Dia off");
	public static PrefBool etcOff = new PrefBool("Etc off");

	void _InitMiscPage(UIScrollView lview, UIScrollView rview)
	{
		_AddMenu_CheckBox(lview, "ShowFPS", true, _showFps, delegate(bool newValue)
		{
			_showFps = newValue;
			if (_showFps && FpsHudUi.Instance == null)
				GuiManager.Instance.LoadStaticUi(UiId.FpsHudUi);
			FpsHudUi.Instance.fpsEnabled = _showFps;
		});
		//_AddMenu_CheckBox(lview, "ShowServerTime", true, _showServerTime, delegate(bool newValue)
		//{
		//	_showServerTime = newValue;
		//	if (_showServerTime && FpsHudUi.Instance == null)
		//		GuiManager.Instance.LoadStaticUi(UiId.FpsHudUi);
		//	FpsHudUi.Instance.serverTimeEnabled = _showServerTime;
		//});
		_AddMenu_CheckBox(lview, "ShowResolution", true, _showResolution, delegate(bool newValue)
		{
			_showResolution = newValue;
			if (_showServerTime && FpsHudUi.Instance == null)
				GuiManager.Instance.LoadStaticUi(UiId.FpsHudUi);
			FpsHudUi.Instance.resolutionEnabled = _showResolution;
		});

		_AddMenu_CheckBox(lview, "컨텐츠 잠금 해제", true, DeveloperConfig.Instance.CotentUnlock, delegate(bool newValue)
		{
			if (DeveloperConfig.Instance.CotentUnlock != newValue)
			{
				DeveloperConfig.Instance.CotentUnlock = newValue;
				var mainUi = GuiManager.Instance?.GetCurrMainUi();
				if (mainUi)
				{
					mainUi.SetNeedRefresh();
					if (mainUi.enabled)
					{
						mainUi.enabled = false;
						mainUi.enabled = true;
					}
				}
			}
			DeveloperConfig.Save();
		});
		_AddMenu_DropList(lview, "Time Scale", true, _timeScales, TimeSystem.Instance._globalTimeScale.ToString(), delegate(string newValue)
		{
			TimeSystem.Instance._globalTimeScale = float.Parse(newValue);
		});
		_AddMenu_InputBox(lview, "강제 NetError 발생", true, DeveloperConfig.Instance.network.forceNetError.ToString(), delegate(string newValue)
		{
			if (int.TryParse(newValue, out DeveloperConfig.Instance.network.forceNetError))
				DeveloperConfig.Save();
		});
		_AddMenu_InputBox(lview, "NetError 조건 필터", true, DeveloperConfig.Instance.network.forceNetError.ToString(), delegate(string newValue)
		{
			DeveloperConfig.Instance.network.forceNetErrorFilterCmd = newValue;
			DeveloperConfig.Save();
		});
		
		_AddMenu_InputBox(lview, "네트웍 타임아웃 직접 지정", true, DeveloperConfig.Instance.network.overrideNetworkTimeout.ToString(), delegate(string newValue)
		{
			if (float.TryParse(newValue, out DeveloperConfig.Instance.network.overrideNetworkTimeout))
				DeveloperConfig.Save();
		});
		//}} 인벤토리 창 테스트

		/////////////////////////////////// 오른쪽-View ////////////////////////////////////////

		_AddMenu_OneButton(rview, "강제 크래쉬", true, delegate()
		{
			FrUtil.ForceCrash();
		});

		//_AddMenu_CheckBox(rview, "언어교체시 타이틀씬으로 이동안함", true, DeveloperConfig.Instance.misc.dontMoveTitleOnChangeLang, delegate (bool newValue)
		//{
		//	DeveloperConfig.Instance.misc.dontMoveTitleOnChangeLang = newValue;
		//	DeveloperConfig.Save();
		//});

		//_AddMenu_OneButton(rview, "LocalPush After 10 sec", true, delegate()
		//{
		//	LocalPushUtil.Register(LocalPushUtil.ID.Test, TimeSpan.FromSeconds(10));
		//});

		//_AddMenu_OneButton(rview, "LocalPush Cancel", true, delegate()
		//{
		//	LocalPushUtil.Cancel(LocalPushUtil.ID.Test);
		//});

		//_AddMenu_OneButton(rview, "Unload bundles", true, delegate()
		//{
		//	AssetBundleLoadModule.Instance.UnLoadAllBundles();
		//});

	}

	protected override void OnLazyUpdate(LazyUpdateType lazyType)
	{
 		if(lazyType == LazyUpdateType.Every100ms)
		{
			for (int i = 0; i < _menuLabels.Count; i++)
			{
				var lb = _menuLabels[i];
				if (lb == null || _allPanels[i]==null)
					continue;
				string s = "(" + i + ") " + _allPanels[i].name + " dc:" + _allPanels[i].drawCalls.Count + "\n";
				for (int j = 0; j < _allPanels[i].drawCalls.Count; j++)
				{
					var dc = _allPanels[i].drawCalls[j];
					s += string.Format("({0},{1}) ", dc.widgetCount, dc.triangles);
					// 테스트
					//s += string.Format("({0},{1},{2}) ", dc.widgetCount, dc.triangles, dc.updateCntForDebug);
				}
				lb.text = s;
			}
		}

		//if (lazyType == LazyUpdateType.Every1s && mainUi.GetTabName() == "Bundles")
		//{
		//	List<string> newBundleList = new List<string>();
		//	foreach (var entry in AssetBundleLoadModule.m_LoadAssetBundle)
		//	{
		//		string s = AssetBundleLoadModule.Instance.ConvertBundleKeyToPathName(entry.Key);
		//		if (entry.Value.parentBundleKey != null)
		//			s += " [ffffff]" + AssetBundleLoadModule.Instance.ConvertBundleKeyToPathName(entry.Value.parentBundleKey);

		//		newBundleList.Add(s);
		//	}
		//	bool isEqual = true;
		//	if (_prevBundleList.Count != newBundleList.Count)
		//		isEqual = false;
		//	if (isEqual)
		//		for (int i = 0; i < _prevBundleList.Count; i++)
		//			if (_prevBundleList[i] != newBundleList[i])
		//				isEqual = false;

		//	if (!isEqual)
		//	{
		//		_prevBundleList = newBundleList;
		//		SetNeedRefresh();
		//	}
		//}
	}

	List<string> _prevBundleList = new List<string>();

	UIPanel[] _allPanels = null;
	List<UILabel> _menuLabels = new List<UILabel>();
	
	void _InitPanelsPage(UIScrollView lview, UIScrollView rview)
	{
		UIPanel uiPanel =lview.GetComponent<UIPanel>();
		uiPanel.clipping = UIDrawCall.Clipping.None;

		_AddMenu_OneButton(lview, "Refresh Panels", true, delegate()
		{
			_allPanels = Resources.FindObjectsOfTypeAll<UIPanel>();
			_menuLabels.Resize(_allPanels.Length);
			
			//.Cast<UIPanel>()
			//.Where(comp => comp.gameObject.scene == UnityEngine.SceneManagement.SceneManager.GetActiveScene()).ToArray();

			UiCtrl rootUi = GuiManager.Instance.FindUi(UiId.DevOptionMainUi);
			for (int i = 0; i < _allPanels.Length; i++)
			{
				_menuLabels[i] = null;
				UIPanel panel = _allPanels[i];
				if (panel == null)
					continue;
				if (panel.name == "UI Root")
					continue;
				if (FrUtil.IsAncestor(panel.gameObject, rootUi.gameObject))
					continue;
				
				var entry = _AddMenu_CheckBox(lview, string.Empty, true, panel.gameObject.activeInHierarchy, delegate(bool newValue)
				{
					if(panel != null)
						panel.gameObject.SetActive(newValue);
				});
				_menuLabels[i] = entry._caption;
				entry._caption.overflowMethod = UILabel.Overflow.ResizeFreely;
				entry._caption.fontSize = 20;
			}
		});
		
	}
	
	void _InitBundlesPage(UIScrollView lview, UIScrollView rview)
	{
		UIPanel uiPanel = lview.GetComponent<UIPanel>();
		uiPanel.clipping = UIDrawCall.Clipping.None;

		foreach (string name in _prevBundleList)
		{
			UILabel lb = _AddMenu_Label(lview, name, 25);
			lb.overflowMethod = UILabel.Overflow.ResizeFreely;
		}
	}

}

