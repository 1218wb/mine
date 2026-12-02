using UnityEngine;
using System.Collections;
using System.ComponentModel;
using System;
using System.Collections.Generic;
using System.Net;

public class ClientSettings : MonoBehaviour
{
	static ClientSettings _Instance;
	public static ClientSettings Instance
	{
		get
		{
			if (_Instance == null)
			{
				_Instance = FrUtil.LoadSettingsByName<ClientSettings>(@"ClientSettings");
				KochavaConfiguration c = _Instance.GetComponent<KochavaConfiguration>();
				_Instance.Init();
			}
			return _Instance;
		}
	}

	//////////////////////////////////////////
	// Inspector

	[HideInInspector]
	public string _devFrontServerUrl;
	[HideInInspector]
	public string _qaFrontServerUrl;
	[HideInInspector]
	public string _liveFrontServerUrl;

	[HideInInspector]
	public ServerUrlEntry[] _developerGameServerUrls;

	//[System.Serializable]
	//public struct FrontServerEntry
	//{
	//	public BuildMode type;
	//	public string name;
	//	public string address;
	//}

	// End of Inspector
	//////////////////////////////////////////


	void Init()
	{
	}

	public string GetFrontServerUrl(BuildMode mode)
	{
		if (mode == BuildMode.Dev)
			return /*DeveloperConfig.Instance.misc.alwaysLiveFront ? _liveFrontServerUrl : */_devFrontServerUrl;
		else if (mode == BuildMode.QA)
			return _qaFrontServerUrl;
		else
			return _liveFrontServerUrl;
	}

	public string GetDevTitleSceneDefaultGameServerUrl()
	{
		if (_developerGameServerUrls.IsNullOrEmpty())
			return @"n/a";

		int idx = _developerGameServerUrls.FindIndex(entry => entry.type == FrApplication.BuildMode);

		if (idx == -1)
			return @"n/a";
		else
			return _developerGameServerUrls[idx].url;
	}

	/// <summary>
	/// FrontServer붙일 때까지 임시기능. 
	/// ClientSettings의 개발자용 게임서버 목록에서 'Live'타입을 찾아 리턴한다.
	/// </summary>
	public string GetBestLiveGameServerUrl()
	{
		var found = _developerGameServerUrls.Find(entry => entry.type == BuildMode.Live);
		return found == null ? "N/A" : found.url;
	}

	/// <summary>
	/// Dev환경 게임서버 주소를 얻는다. 
	/// 최근에 접속했던 주소가 ClientSetting에 등록된 목록이 아니면 isCustomAddress를 true로 리턴한다.
	/// </summary>
	public string GetBestDevGameServerUrl(out bool isCustomAddress)
	{
		isCustomAddress = false;

		if (Application.isEditor)
		{
			string recentUrl = ClientSettings.RecentDevGameServerUrl;
			if (_IsValidAddressForm(recentUrl))
			{
				if (_developerGameServerUrls.Find(entry => entry.url == recentUrl) == null)
					isCustomAddress = true;
				return recentUrl;
			}
			else
				return GetDevTitleSceneDefaultGameServerUrl();
		}
		return GetDevTitleSceneDefaultGameServerUrl();
	}

	bool _IsValidAddressForm(string addressAndPort)
	{
		try
		{
			string[] ipAndPort = addressAndPort.Split(new char[] { ':' });
			Dns.GetHostAddresses(ipAndPort[0]);
			int.Parse(ipAndPort[1]);
			return true;
		}
		catch (Exception)
		{
			return false;
		}
	}

	public static string RecentDevGameServerUrl
	{
		get { return PlayerPrefs.GetString("RecentDevGameServerUrl", string.Empty); }
		set { PlayerPrefs.SetString("RecentDevGameServerUrl", value); }
	}
}
