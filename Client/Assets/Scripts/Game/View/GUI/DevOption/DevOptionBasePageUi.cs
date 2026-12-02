#define NO_CHECK_LOCALIZE // localize helper툴의 '로컬라이즈 안된 텍스트가 검색'에서 제외시킨다.
using UnityEngine;
using System.Collections;
using System;
using System.IO;
using System.Text;
using System.Net;
using System.Collections.Generic;
using Game.View.GUI.Util;

public class DevOptionBasePageUi : UiCtrlT<DevOptionPageParam> {

	public UIScrollView _leftScrollView;
	public UIScrollView _rightScrollView;

	public static bool _showFps = false;
	public static bool _showServerTime = false;
	public static bool _showResolution = false;

	List<DevOptionMenuEntryUi> _menuEntries = new List<DevOptionMenuEntryUi>();

	protected DevOptionMainUi mainUi
	{
		get { return _parentUiCtrl as DevOptionMainUi; }
	}

	Dictionary<UIScrollView, float> _scrollViewMenuYPos = new Dictionary<UIScrollView, float>();
	
	protected override void OnInit()
	{
		Refresh();
	}

	protected override void OnRefresh(int flags)
	{
		foreach (var entry in _menuEntries)
		{
			GameObject.Destroy(entry.gameObject);
		}
		_menuEntries.Clear();

		UiUtil.BeginScrollViewContent(_leftScrollView);
		UiUtil.BeginScrollViewContent(_rightScrollView);

		if (_scrollViewMenuYPos.ContainsKey(_leftScrollView))
			_scrollViewMenuYPos[_leftScrollView] = 0;
		if (_scrollViewMenuYPos.ContainsKey(_rightScrollView))
			_scrollViewMenuYPos[_rightScrollView] = 0;

		_InitScrollView(_leftScrollView, _rightScrollView);

		UiUtil.EndScrollViewContent(_leftScrollView);
		UiUtil.EndScrollViewContent(_rightScrollView);
	}

	protected virtual void _InitScrollView(UIScrollView lview, UIScrollView rview)
	{
	}

		////GetButton(@"ShowFPS").Select(_showFps);
		////GetButton(@"ShowServerTime").Select(_showServerTime);
		////GetButton(@"ShowResolution").Select(_showResolution);

		//GetButton(@"TurnOffDmgFont").Select(DevOption.turnOffBattleDmgFont);
		//GetButton(@"TurnOffDmgFontSfxPool").Select(DevOption.turnOffBattleDmgFontPool);
		//GetButton(@"TurnOffSfx").Select(DevOption.turnOffBattleSfx);
		//GetButton(@"TurnOffSound").Select(DevOption.turnOffBattleSound);
		//GetButton(@"StageForceUnlock").Select(DeveloperConfig.Instance.misc.stageForceUnlock);
		//GetButton(@"IgnoreLocker").Select(DeveloperConfig.Instance.misc.IgnoreLocker);
		//GetButton(@"ShowConsoleLog").Select(DeveloperConfig.showConsoleLog);
		//GetButton(@"EnableDevTitleUi").Select(DeveloperConfig.Instance.misc.showDevTitleUiBt);
		//GetButton(@"GwarDevMode").Select(DeveloperConfig.Instance.misc.gwarDevMode);
		//GetButton(@"MemoryProfile").Select(DeveloperConfig.checkmemoryProfile);

		//GetTab(@"ForceIntroCutSceneRadio").Setup(DeveloperConfig.Instance.misc.forceIntroCutScene, OnChangeRadioBt);
		//_timeScaleLb.text = TimeSystem.Instance._globalTimeScale.ToString();
		//_timeScalePopupList.value = TimeSystem.Instance._globalTimeScale.ToString();
	//}

	//public void OnClickButton()
	//{
	//	string btId = UISmartButton.current._btId;

	//	if (btId == @"ShowFPS")
	//	{
	//		_showFps = !_showFps;
	//		UISmartButton.current.Select(_showFps);

	//		if (FpsHudUiCtrl.Instance == null)
	//			GuiManager.Instance.LoadStaticUi(UiId.FpsHudUi);

	//		FpsHudUiCtrl.Instance.fpsEnabled = _showFps;
	//	}
	//	else if (btId == @"ShowServerTime")
	//	{
	//		_showServerTime = !_showServerTime;
	//		UISmartButton.current.Select(_showServerTime);

	//		if (FpsHudUiCtrl.Instance == null)
	//			GuiManager.Instance.LoadStaticUi(UiId.FpsHudUi);

	//		FpsHudUiCtrl.Instance.serverTimeEnabled = _showServerTime;
	//	}
	//	else if (btId == @"ShowResolution")
	//	{
	//		_showResolution = !_showResolution;
	//		UISmartButton.current.Select(_showResolution);

	//		if (FpsHudUiCtrl.Instance == null)
	//			GuiManager.Instance.LoadStaticUi(UiId.FpsHudUi);

	//		FpsHudUiCtrl.Instance.resolutionEnabled = _showResolution;
	//	}

	//	else if (btId == @"TurnOffDmgFont")
	//	{
	//		DevOption.turnOffBattleDmgFont = !DevOption.turnOffBattleDmgFont;
	//		UISmartButton.current.Select(DevOption.turnOffBattleDmgFont);
	//	}
	//	else if (btId == @"TurnOffDmgFontSfxPool")
	//	{
	//		DevOption.turnOffBattleDmgFontPool = !DevOption.turnOffBattleDmgFontPool;
	//		UISmartButton.current.Select(DevOption.turnOffBattleDmgFontPool);
	//	}
	//	else if (btId == @"TurnOffSfx")
	//	{
	//		DevOption.turnOffBattleSfx = !DevOption.turnOffBattleSfx;
	//		UISmartButton.current.Select(DevOption.turnOffBattleSfx);
	//	}
	//	else if (btId == @"TurnOffSound")
	//	{
	//		DevOption.turnOffBattleSound = !DevOption.turnOffBattleSound;
	//		UISmartButton.current.Select(DevOption.turnOffBattleSound);
	//	}
	//	else if (btId == @"TestButton")
	//	{
	//		ExceptionUtil.Throw(@"intentional exception");
	//	}
	//	else if (btId == @"ConnectionTest")
	//	{
	//		_DoConnectivityTest();
	//	}
	//	else if (btId == @"ConnectionTest2")
	//	{
	//		_DoConnectivityTest2();
	//	}
	//	else if (btId == @"ConnectionTest3")
	//	{
	//		StartCoroutine(_DoConnectivityTest3());
	//	}
	//	else if (btId == @"GwarDevMode")
	//	{
	//		DeveloperConfig.Instance.misc.gwarDevMode = !DeveloperConfig.Instance.misc.gwarDevMode;
	//		UISmartButton.current.Select(DeveloperConfig.Instance.misc.gwarDevMode);
	//		_developerConfigModified = true;
	//	}

	//	else if (btId == @"TimeScaleSelect")
	//	{
	//		_timeScalePopupList.Show();
	//	}
	//	else if (btId == @"IgnoreMaxChargeCount")
	//	{
	//		DeveloperConfig.Instance.misc.IgnoreMaxChargeCount = !DeveloperConfig.Instance.misc.IgnoreMaxChargeCount;
	//		UISmartButton.current.Select(DeveloperConfig.Instance.misc.IgnoreMaxChargeCount);
	//		_developerConfigModified = true;
	//	}
	//	else if (btId == @"StageForceUnlock")
	//	{
	//		DeveloperConfig.Instance.misc.stageForceUnlock = !DeveloperConfig.Instance.misc.stageForceUnlock;
	//		UISmartButton.current.Select(DeveloperConfig.Instance.misc.stageForceUnlock);
	//		_developerConfigModified = true;
	//	}
	//	else if (btId == @"IgnoreLocker")
	//	{
	//		DeveloperConfig.Instance.misc.IgnoreLocker = !DeveloperConfig.Instance.misc.IgnoreLocker;
	//		UISmartButton.current.Select(DeveloperConfig.Instance.misc.IgnoreLocker);
	//		_developerConfigModified = true;
	//	}
	//	else if (btId == @"ShowConsoleLog")
	//	{
	//		DeveloperConfig.showConsoleLog = !DeveloperConfig.showConsoleLog;
	//		UISmartButton.current.Select(DeveloperConfig.showConsoleLog);
	//		if (DeveloperConfig.showConsoleLog)
	//		{
	//			ScreenLogger sl = LogSettings.Instance.GetComponent<ScreenLogger>();
	//			if (sl != null)
	//				sl.SetEnable(!sl.enabled);
	//		}
	//	}
	//	else if (btId == @"MemoryProfile")
	//	{
	//		DeveloperConfig.checkmemoryProfile = !DeveloperConfig.checkmemoryProfile;
	//		UISmartButton.current.Select(DeveloperConfig.checkmemoryProfile);
	//	}
	//	else if (btId == @"EnableDevTitleUi")
	//	{
	//		DeveloperConfig.Instance.misc.showDevTitleUiBt = !DeveloperConfig.Instance.misc.showDevTitleUiBt;
	//		UISmartButton.current.Select(DeveloperConfig.Instance.misc.showDevTitleUiBt);
	//		UiCtrl ui = GuiManager.Instance.FindUi(UiId.LiveTitleSceneMainUi);
	//		if (ui != null)
	//			ui.SetNeedRefresh();
	//		_developerConfigModified = true;
	//	}

	//}
	//void OnChangeRadioBt()
	//{
	//	if (UISmartTab.current.name == @"ForceIntroCutSceneRadio")
	//	{
	//		DeveloperConfig.Instance.misc.forceIntroCutScene = UISmartTab.current.tabIdx;
	//		_developerConfigModified = true;
	//	}
	//}

	//public void OnSelectTimeScalePopupList()
	//{
	//	if (!_timeScalePopupList)
	//		return;
	//	string val = _timeScalePopupList.value;
	//	float speed = float.Parse(val);
	//	TimeSystem.Instance._globalTimeScale = speed;

	//	_timeScaleLb.text = TimeSystem.Instance._globalTimeScale.ToString();
	//}

	//public void OnClickGoTitleSceneBt()
	//{
	//	GuiManager.Instance.ShowSystemMsgBox(null, @"Goto TitleScene", MsgBoxType.YesNo).SetResultCb(delegate(UiResult uiResult)
	//	{
	//		if (uiResult.btId == ButtonId.Ok)
	//		{
	//			string titleSceneName = FrontInfo._offlineTest ? SceneNames.DevTitle : SceneNames.LiveTitle;
	//			MainFrame.Instance.MoveToTitleScene(titleSceneName);
	//		}
	//	});
	//}

	//void _DoConnectivityTest()
	//{
	//	HTTPRequest http = new HTTPRequest(new Uri("http://www.google.com"), false, true, (req, resp) =>
	//	{
	//		if (resp == null)
	//		{
	//			GuiManager.Instance.ShowSystemMsgBox(@"unreachable");
	//			return;
	//		}
	//		else if (200 != resp.StatusCode)
	//		{
	//			GuiManager.Instance.ShowSystemMsgBox(@"StatusCode:" + resp.StatusCode);
	//			return;
	//		}

	//		string text = Encoding.UTF8.GetString(resp.Data);
	//		GuiManager.Instance.ShowSystemMsgBox(@"Response:" + text.Substring(0, Mathf.Min(100, text.Length)));
	//		resp.Dispose();
	//	});
	//	http.Send();
	//}

	
	//void _DoConnectivityTest2()
	//{
	//	HttpWebRequest wReq;
	//	HttpWebResponse wRes;
	//	try
	//	{
	//		wReq = (HttpWebRequest)WebRequest.Create(new Uri("http://www.google.com"));
	//		wReq.Method = "GET";
			
	//		using (wRes = (HttpWebResponse)wReq.GetResponse())
	//		{
	//			Stream respPostStream = wRes.GetResponseStream();
	//			StreamReader readerPost = new StreamReader(respPostStream, Encoding.GetEncoding("EUC-KR"), true);

	//			string text = readerPost.ReadToEnd();
	//			GuiManager.Instance.ShowSystemMsgBox(@"Response:" + text.Substring(0, Mathf.Min(100, text.Length)));
	//		}
	//	}
	//	catch (WebException ex)
	//	{
	//		GuiManager.Instance.ShowSystemMsgBox(@"Exception:" + ex.ToString());
	//	}


	//}

	//IEnumerator _DoConnectivityTest3()
	//{
	//	WWW www = new WWW ("http://www.google.com");
 
	//	// wait for request to complete
	//	yield return www;
 
	//	// and check for errors
	//	if (www.error == null)
	//	{
	//		GuiManager.Instance.ShowSystemMsgBox(@"Response:" + www.text.Substring(0, Mathf.Min(100, www.text.Length)));
	//	} else {
	//		GuiManager.Instance.ShowSystemMsgBox("WWW Error: " + www.error);
	//	}
	//}

	protected DevOptionMenuEntryUi_CheckBox _AddMenu_CheckBox(UIScrollView scrollView, string caption, bool enabled, bool value, System.Action<bool> onValueChange)
	{
		DevOptionMenuEntryUi_CheckBox entryUi = FrUtil.AddChild(scrollView.gameObject, mainUi._checkBoxTempl.gameObject).GetComponent<DevOptionMenuEntryUi_CheckBox>();
		entryUi.Setup(caption, enabled, value, onValueChange);
		
		_IncMenuEntryYPos(scrollView, entryUi);		
		return entryUi;
	}

	protected void _AddMenu_DropList(UIScrollView scrollView, string caption, bool enabled, string[] items, string selected, System.Action<string> onChange)
	{
		DevOptionMenuEntryUi_DropList entryUi = FrUtil.AddChild(scrollView.gameObject, mainUi._dropListTempl.gameObject).GetComponent<DevOptionMenuEntryUi_DropList>();
		entryUi.Setup(caption, enabled, items, selected, onChange);
		
		_IncMenuEntryYPos(scrollView, entryUi);		
	}

	protected void _AddMenu_Radio(UIScrollView scrollView, string[] captions, bool enabled, int selected, System.Action<int> onTabChange)
	{
		DevOptionMenuEntryUi_Radio entryUi = FrUtil.AddChild(scrollView.gameObject, mainUi._radioTempl.gameObject).GetComponent<DevOptionMenuEntryUi_Radio>();
		entryUi.Setup(captions, enabled, selected, onTabChange);

		_IncMenuEntryYPos(scrollView, entryUi);		
	}

	protected void _AddMenu_OneButton(UIScrollView scrollView, string caption, bool enabled, CallbackType onClick)
	{
		DevOptionMenuEntryUi_OneButton entryUi = FrUtil.AddChild(scrollView.gameObject, mainUi._oneButtonTempl.gameObject).GetComponent<DevOptionMenuEntryUi_OneButton>();
		entryUi.Setup(caption, enabled, onClick);
		
		_IncMenuEntryYPos(scrollView, entryUi);		
	}

	protected void _AddMenu_InputBox(UIScrollView scrollView, string caption, bool enabled, string value, System.Action<string> onChange)
	{
		DevOptionMenuEntryUi_InputBox entryUi = FrUtil.AddChild(scrollView.gameObject, mainUi._inputBoxTempl.gameObject).GetComponent<DevOptionMenuEntryUi_InputBox>();
		entryUi.Setup(caption, enabled, value, onChange);
		
		_IncMenuEntryYPos(scrollView, entryUi);
	}

	protected UILabel _AddMenu_Label(UIScrollView scrollView, string caption, float forceHeight=0)
	{
		DevOptionMenuEntryUi_Label entryUi = FrUtil.AddChild(scrollView.gameObject, mainUi._labelTempl.gameObject).GetComponent<DevOptionMenuEntryUi_Label>();
		UILabel lb = entryUi.Setup(caption);

		_IncMenuEntryYPos(scrollView, entryUi, forceHeight);
		return lb;
	}


	protected void _AddMenu_Space(UIScrollView scrollView, float space)
	{
		float yPos = 0;
		_scrollViewMenuYPos.TryGetValue(scrollView, out yPos);
		yPos -= space;
		_scrollViewMenuYPos[scrollView] = yPos;
	}

	void _IncMenuEntryYPos(UIScrollView scrollView, DevOptionMenuEntryUi entryUi, float forceEntryHeightAdd=0)
	{
		float yPos = 0;
		_scrollViewMenuYPos.TryGetValue(scrollView, out yPos);
		entryUi.transform.localPosition = new Vector3(-scrollView.panel.baseClipRegion.z * 0.5f, yPos, 0);
		_menuEntries.Add(entryUi);

		if (forceEntryHeightAdd > 0)
			yPos -= forceEntryHeightAdd;
		else
			yPos -= entryUi.height + 5;
		_scrollViewMenuYPos[scrollView] = yPos;
	}
}

public class DevOptionPageParam : UiParam
{
	public string pageName;
	public DevOptionPageParam(string pageName)
	{
		this.pageName = pageName;
	}
}