using UnityEngine;
using System.Collections;

public class CustomServerAddressFrameUi : MonoBehaviour
{
	public UILabel _serverAliasName;
	public UIInput _serverAddressInput;
	public UIPopupList _serverPopupList;

	string _defaultAddress;
	bool _defaultAddressIsCustom;
	bool _serverPopupListFilled = false;

	/// <summary>
	/// 초기화. 
	/// formalAddress는 CheckVersion에 의해 받은 공식 주소. (DevTitleMainUI에서는 null이 입력된다)
	/// </summary>
	public void Setup(string defaultAddress, bool isCustomAddress = false)
	{
		//gameObject.SetActive(true);

		if(defaultAddress != null)
			_defaultAddress = defaultAddress;
		_defaultAddressIsCustom = isCustomAddress;

		_serverPopupListFilled = false;

		_InitialUpdateFrontInfo();

		_serverAddressInput.value = FrontInfo.gameServerAddress;
	}

	// 커스텀 주소로 Front정보를 재설정한다.
	void _InitialUpdateFrontInfo()
	{
		if (string.IsNullOrEmpty(FrontInfo.gameServerAddress))
		{
			FrontInfo.gameServerAddress = _defaultAddress;
		}

		// 에디터에서 DevTitle 씬부터 시작한 경우 추가처리
		if (_defaultAddress == null && FrontInfo.gameServerAddress == null)
		{
			var entry = ClientSettings.Instance._developerGameServerUrls[0];
			FrontInfo.gameServerAddress = entry.url;
		}
	}

	public void OnClickSelectServer()
	{
		_serverPopupList.items.Clear();

		string formalAddressItem = null;
		if (_defaultAddress != null)
		{
			//정식 주소가 맨 위
			formalAddressItem = string.Format(@"[{0}] {1}", _defaultAddressIsCustom ? @"커스텀주소" : @"기본주소", _defaultAddress);
			_serverPopupList.items.Add(formalAddressItem);
		}

		// 그 다음 ClientSetting에 있는 목록으로 채운다.
		foreach (var entry in ClientSettings.Instance._developerGameServerUrls)
			_serverPopupList.items.Add(string.Format(@"[{0}] {1}", entry.name.Trim(), entry.url));

		// 커스텀하게 입력한 주소가 맨 밑
		//string personalAddressItem = string.Format(@"[{0}] {1}", @"직접입력", PlayerPrefs.GetString(@"PersonalServerAdress", @"127.0.0.1"));
		//_serverPopupList.items.Add(personalAddressItem);

		//if(string.IsNullOrEmpty(FrontInfo.gameServerAliasName))
		//{
		//	_serverPopupList.value = formalAddressItem;
		//}
		//else if (FrontInfo.gameServerAliasName == @"직접입력")
		//{
		//	_serverPopupList.value = string.Empty;// personalAddressItem;
		//}
		//else
		//{
		//	int foundIdx = ClientSettings.Instance._serverEntries.FindIndex(entry => entry.name == FrontInfo.gameServerAliasName);
		//	if (foundIdx != -1)
		//	{
		//		var entry = ClientSettings.Instance._serverEntries[foundIdx];
		//		_serverPopupList.value = string.Format(@"[{0}] {1}", entry.name, entry.address);
		//	}
		//}

		_serverPopupListFilled = true;

		_serverPopupList.Show();
	}

	public void OnSelectServerPopupList()
	{
		if (!_serverPopupListFilled)
			return;
		string val = _serverPopupList.value;
		int token = val.IndexOf(@"]");
		string alias = val.Substring(1, token - 1);
		string addr = val.Substring(token + 1);
		_serverAliasName.text = @"[" + alias + @"]";
		_serverAddressInput.value = addr;

		//FrontInfo.gameServerAliasName = alias;
		FrontInfo.gameServerAddress = _serverAddressInput.value.Trim();

		// 커스텀 주소를 지정했으니 다음 기동시를 위해 Prefs에 저장해 둔다.
		_SavePrefs();
	}

	public void OnSummitServerAddress()
	{
		// 프론트정보 재지정
		//FrontInfo.gameServerAliasName = @"직접입력";
		FrontInfo.gameServerAddress = _serverAddressInput.value.Trim();

		_serverAliasName.text = @"[" + _DetermineAliasName(FrontInfo.gameServerAddress) + @"]";

		
		// 커스텀 주소를 지정했으니 다음 기동시를 위해 Prefs에 저장해 둔다.
		_SavePrefs();
	}

	void _SavePrefs()
	{
		//PlayerPrefs.SetString(@"customServerAliasName", FrontInfo.gameServerAliasName);
		//if (FrontInfo.gameServerAliasName == @"직접입력")
		//	PlayerPrefs.SetString(@"PersonalServerAdress", FrontInfo.gameServerAddress);
	}

	string _DetermineAliasName(string addr)
	{
		int foundIdx = ClientSettings.Instance._developerGameServerUrls.FindIndex(entry => entry.url.Trim() == addr);
		if (foundIdx != -1)
			return ClientSettings.Instance._developerGameServerUrls[foundIdx].name;

		if (addr == _defaultAddress && !_defaultAddressIsCustom)
			return @"기본주소";

		return @"커스텀주소";
	}
}
