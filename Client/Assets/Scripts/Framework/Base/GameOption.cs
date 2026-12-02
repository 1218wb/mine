using UnityEngine;
using System.Collections;
using System.Collections.Generic;
using System;

public class GameOptionBase<T> : GameOption where T : GameOption
{
	static T _instance;
	public static T Instance
	{
		get
		{
			if (_instance == null)
			{
				if (string.IsNullOrEmpty(FrontInfo.AccountName))
					return DefaultValue;

				_instance = GameOption.Load<T>();

				GameOption._optionList.Add(_instance);
			}
			return _instance;
		}
	}

	static T _defaultValue;
	public static T DefaultValue
	{
		get
		{
			if (_defaultValue == null)
			{
				Debug.LogWarning("The default value of " + typeof(T).ToString() + "  has created.");
				_defaultValue = System.Activator.CreateInstance(typeof(T)) as T;
			}
			return _defaultValue;
		}
	}

	protected override void Invalidate()
	{
		if (_instance != null)
			_instance = null;
	}
}

public class GameOption
{
	public const int CURRENT_VERSION = 1;
	public int version;
	public string accountHash; // 계정 무결성을 위해 존재. 예로 들어 로그인 전에 로드한 GameOption를 로그인 후에 사용 또는 저장하려고 하면 안되기 때문에.

	public static List<GameOption> _optionList = new List<GameOption>();

	public virtual bool UseCrypt() { return false; }

	/// <summary>
	/// 게임 종료시 호출되므로 특별히 플레이중엔 호출할 필요는 없지만 
	/// 크래시 발생이 염려되므로 전투시작전 등 중요시점에 한번씩 호출하는 정도로 하자.
	/// </summary>
	public static void SaveAll()
	{
		foreach (GameOption opt in _optionList)
			if (opt != null)
				opt.Save();
	}

	public static void InvalidateAll()
	{
		Debug.LogFormat("<color=red> GameOption::InvalidateAll </color>");

		List<GameOption>.Enumerator optEnumerator = _optionList.GetEnumerator();

		while(optEnumerator.MoveNext())
		{
			GameOption opt = optEnumerator.Current;

			if (opt != null)
				opt.Invalidate();
			
		}

		_optionList.Clear();
	}

	public bool Save()
	{
		if (string.IsNullOrEmpty(FrontInfo.AccountName))
			return false;

		GameOption data = new GameOption();
		data.version = GameOption.CURRENT_VERSION;

		string json = FrUtil.ObjToJson(this);
		try
		{
			//--bool isOffline = FrontInfo._offlineTest;
			PlayerFileManager.SaveText(this.GetType().ToString(), json, UseCrypt() ? FrontInfo.playerFileEncKey : null);
		}
		catch (Exception e)
		{
			FrDebug.Error(@"Couldn't save the game option:\n\n" + e.Message);
		}
		return true;
	}
	public static T Load<T>() where T : GameOption
	{
		Debug.LogFormat("<color=yellow> Load GameOption: {0} </color>", typeof(T).Name);
		string accountName = FrontInfo.AccountName;

		if (string.IsNullOrEmpty(accountName))
		{
			return System.Activator.CreateInstance(typeof(T)) as T;
		}

		bool useCrypt = (System.Activator.CreateInstance(typeof(T)) as T).UseCrypt();

		//string json = PlayerPrefs.GetString("GameOption");
		string json = PlayerFileManager.LoadText(typeof(T).Name, useCrypt ? FrontInfo.playerFileEncKey : null);

		T data = null;
		try
		{
			if (json != null)
				data = FrUtil.JsonToObj<T>(json);

			// 이전 데이터파일이 없어서 새로 생성
			if (data == null || data.accountHash != FrontInfo.accountHash)
			{
				data = System.Activator.CreateInstance(typeof(T)) as T;
				data.accountHash = FrontInfo.accountHash;
				data.version = CURRENT_VERSION;
			}
		}
		catch (Exception e)
		{
			FrDebug.Error(e.Message);
		}

		// 이전버전 데이터면 업데이트 시도
		if (data.version != CURRENT_VERSION)
		{
			data.OnUpdateVersion();
			data.version = CURRENT_VERSION;
		}
		return data;
	}

	/// <summary>
	/// GameOption클래스가 VersionUp이 되는 경우 패치 함수
	/// </summary>
	protected virtual void OnUpdateVersion()
	{
	}

	protected virtual void Invalidate()
	{
	}
}
