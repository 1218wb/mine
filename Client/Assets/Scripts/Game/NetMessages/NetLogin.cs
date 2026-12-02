using UnityEngine;
using System.Collections;
using System.Collections.Generic;
using System;
using Basis.CDB;

public class NetLogin : NetMessage<Protocol.Actions.Login>
{
	public NetLogin(AccountTypes type, string id, string socialUserName, string accessToken)
	{
		// 내 폰 샘플 데이터
		//{ "ClientVer":8,"ProtoVer":19013002,"Type":4,"Id":"g12665927489314972254","AccessToken":"",
		//"DeviceId":"77df384cadc635a6706637c3926ac9c7","CreateAccountOp":0,"OsType":0,"MarketType":1,
		//"Nickname":"hellotora","IsFromTitle":false,"Country":410,"Lang":1,"ErrorCode":0,"ErrorDesc":"",

		_msg.ClientVer = FrVersion.Current;
		_msg.ProtoVer = Protocol.Api.ProtocolVersion;
		_msg.MarketType = (int)FrApplication.marketType;
		_msg.Type = (int)type;
		_msg.Id = id;
		_msg.DeviceId = FrApplication.GetDeviceId();

		//_msg.Country = 410;
		string countryCode = NativePlugin.Instance.GetCountryCode();
		var ccDef = CountryCodeCDB.Instance.GetAllDefs().Find(def => def.Code == countryCode);
		_msg.Country = (ccDef == null) ? 0 : ccDef.Id;
		_msg.Lang = (int)DeviceConfig.Instance.Lang;

		_msg.Nickname = socialUserName ?? string.Empty;

		if (type == AccountTypes.Facebook)
		{
			_msg.AccessToken = accessToken;
		}

		if (Application.isEditor)
			_msg.DebugClient = true;

		//_msg.Nickname = "test";
		//_msg.MarketType = (int)MarketType.GooglePlay;
		//_msg.Type = (int)AccountTypes.Google;
		//_msg.Id = "g04742971615016330336";
		//_msg.DeviceId = "93e9188547d1d89a6b69127ab1277614";
	}

	// [Login특수] Login은 표준 NetworkManager.Send대신 setAuth를 사용한다.
	public override void Send(CallbackType callback, NetErrorCallback errorCallback = null, bool waitingCursor = true)
	{
		NetUtil.ShowConnectingUI(true);

		NetworkManager.Instance.SetAuth(_msg, (response) =>
		{
			NetUtil.ShowConnectingUI(false);

			_msg = response;
			//if (response.ErrorCode != Protocol.ErrorCode.None)
			//{
			//	NetworkManager.ShowErrorMsgBox(response.ErrorCode);
			//	return;
			//}
			
			callback();
		});
	}

	protected override bool OnResp()
	{
		// NetLogin은 NetMessage의 표준 Flow를 따르지 않으며, 이 지점도 호출되지 않는다.
		// 대신, NetworkManager.OnMessage(notifier, Login msg)에서 처리한다.
		return true;
	}
}
