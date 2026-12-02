using Facebook.Unity;
using Game.Entity;
using Game.Util;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class SettingsPopupUi : UiCtrl
{
	public UILabel _nickname;
	public UILabel _csCode;
	public UILabel _langName;

	UISmartButton[] _buttons;

	LangType[] _langTypes = new LangType[] { LangType.ENG, LangType.KOR, LangType.ARA };

	protected override void OnInit()
	{
		var ps = PlayerManager.Instance.PlayerStatus;

		_nickname.text = ps.Nickname;
		_csCode.text = PlayerUtil.IdToCode(ps.Uid);

		_buttons = GetComponentsInChildren<UISmartButton>(true);

		foreach (var bt in _buttons)
			if(bt.onClick.IsNullOrEmpty())
				bt.SetClickHandler(OnClickButton);

		LangType curLang = DeviceConfig.Instance.Lang;
		if (!_langTypes.Contains(curLang))
			curLang = LangType.ENG;
		
		_langName.text = LangTypeS.values[(int)curLang];

		SetNeedRefresh();

	}

	protected override void OnClose()
	{
	}

	protected override void OnRefresh(int flags)
	{
		foreach (var bt in _buttons)
			refreshBt(bt);
	}

	void refreshBt(UISmartButton bt)
	{
		switch (bt._btId)
		{
			case "Language":
				bt._label.text = LangTypeS.values[(int)DeviceConfig.Instance.Lang];
				break;

			case "BGM":
				bt.Select(!DeviceConfig.Instance.BgmSoundOff);
				break;

			case "Sounds":
				bt.Select(!DeviceConfig.Instance.FxSoundOff);
				break;

			case "Vibrate":
				bt.Select(DeviceConfig.Instance.Vibration);
				break;

			case "AutoTopOff":
				bt.Select(DeviceConfig.Instance.AutoTopOff);
				break;
			case "AutoReBuy":
				bt.Select(DeviceConfig.Instance.AutoReBuy);
				break;
			case "BonusPush":
				bt.Select(DeviceConfig.Instance.BonusPush);
				break;
			case "MessagePush":
				bt.Select(DeviceConfig.Instance.MessagePush);
				break;
		}
	}

	void OnClickButton()
	{
		var bt = UISmartButton.current;
		switch (bt._btId)
		{
			case "Close":
				Close();
				break;

			case "Logout":
				FB.LogOut();
#if UNITY_ANDROID
				if (GooglePlayGames.PlayGamesPlatform.Instance != null)
					GooglePlayGames.PlayGamesPlatform.Instance.SignOut();
#endif
				DeviceConfig.Instance.AccountType = (int)AccountTypes.Default;
				DeviceConfig.Save();
				MainFrame.Instance.MoveToTitleScene();
				break;

			case "CsCodeCopy":
				string csCode = PlayerUtil.IdToCode(PlayerManager.Instance.PlayerStatus.Uid);
				GUIUtility.systemCopyBuffer = csCode;
				InstantMsgUi.Show(I18N.Translate(LC.COPYED_TO_CLIPBOARD));
				break;
			case "BGM":
				ToggleBool(ref DeviceConfig.Instance.BgmSoundOff);
				SoundManager.Instance.bgmEnabled = !DeviceConfig.Instance.BgmSoundOff;
				refreshBt(bt);
				break;
			case "Sounds":
				ToggleBool(ref DeviceConfig.Instance.FxSoundOff);
				SoundManager.Instance.sfxEnabled = !DeviceConfig.Instance.FxSoundOff;
				refreshBt(bt);
				break;
			case "Vibrate":
				ToggleBool(ref DeviceConfig.Instance.Vibration);
				refreshBt(bt);
				break;

			case "AutoTopOff":
				ToggleBool(ref DeviceConfig.Instance.AutoTopOff);
				refreshBt(bt);
				break;
			case "AutoReBuy":
				ToggleBool(ref DeviceConfig.Instance.AutoReBuy);
				refreshBt(bt);
				break;
			case "BonusPush":
				ToggleBool(ref DeviceConfig.Instance.BonusPush);
				PlayerManager.Instance.UpdateLocalPush();
				refreshBt(bt);
				break;
			case "MessagePush":
				ToggleBool(ref DeviceConfig.Instance.MessagePush);
				refreshBt(bt);
				break;
			case "ChangeLanguage":
				Close();
				GuiManager.Instance.ShowPopup(UiId.LanguageSelectionPopupUi, null);
				break;
		}
		DeviceConfig.Save();
	}

	void ToggleBool(ref bool val)
	{
		val = !val;
	}


}