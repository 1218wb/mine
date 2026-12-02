using UnityEngine;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Text;
using System;

/// <summary>
/// bool값을 필요시점에 자동으로 PlayerPrefs 저장 또는 로드.
/// </summary>
public class PrefBool
{
	int _value = -1;
	int _defaultValue;
	string _prefKey;
	public PrefBool(string prefKey, bool defaultVal = false) { _prefKey = prefKey; _defaultValue = defaultVal?1:0;  }
	public bool value
	{
		get {
			if (_value == -1)
				_value = PlayerPrefs.GetInt(_prefKey, _defaultValue);
			return _value == 1;
		}
		set { int newVal = (value ? 1 : 0); 
			if (_value != newVal)
			{
				_value = newVal;
				PlayerPrefs.SetInt(_prefKey, _value); 
			}
		}
	}
}

/// <summary>
/// int값을 필요시점에 자동으로 PlayerPrefs 저장 또는 로드.
/// </summary>
public class PrefInt
{
	int _value = int.MinValue;
	int _defaultValue;
	string _prefKey;
	public PrefInt(string prefKey, int defaultVal = 0) { _prefKey = prefKey; _defaultValue = defaultVal; }
	public int value
	{
		get { if (_value == int.MinValue)	_value = PlayerPrefs.GetInt(_prefKey, _defaultValue); return _value; }
		set { if (_value != value) { _value = value; PlayerPrefs.SetInt(_prefKey, _value); } }
	}

}


public class PrefString
{
	string _value = string.Empty;
	string _defaultValue;
	string _prefKey;
	public PrefString(string prefKey) { _prefKey = prefKey; _defaultValue = string.Empty; }
	public PrefString(string prefKey, string defaultValue) { _prefKey = prefKey; _defaultValue = defaultValue; }
	public string value
	{
		get { if (_value == string.Empty)	_value = PlayerPrefs.GetString(_prefKey, _defaultValue); return _value; }
		set { if (_value != value) { _value = value; PlayerPrefs.SetString(_prefKey, _value); } }
	}
}
