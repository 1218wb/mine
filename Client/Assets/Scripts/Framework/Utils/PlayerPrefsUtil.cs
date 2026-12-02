using UnityEngine;
using System.Collections;

/// <summary>
/// 필요시점에 로드하는 PlayerPrefs bool값 래퍼
/// </summary>
public class BoolPref
{
	int _value = -1;
	string _prefKey;
	bool _defaultValue;
	public BoolPref(string prefKey, bool defaultVal = false) { _prefKey = prefKey; _defaultValue = defaultVal; }
	public bool Value
	{
		get { if (_value == -1)	_value = PlayerPrefs.GetInt(_prefKey, _defaultValue ? 1 : 0); return _value == 1; }
		set { int newVal = (value ? 1 : 0); if (_value != newVal) { _value = newVal; PlayerPrefs.SetInt(_prefKey, _value); } }
	}
}
/// <summary>
/// 필요시점에 로드하는 PlayerPrefs int값 래퍼
/// </summary>
public class IntPref
{
	int _value = int.MinValue;
	int _defaultValue;
	string _prefKey;
	public IntPref(string prefKey, int defaultVal = 0) { _prefKey = prefKey; _defaultValue = defaultVal; }
	public int Value
	{
		get { if (_value == int.MinValue)	_value = PlayerPrefs.GetInt(_prefKey, _defaultValue); return _value; }
		set { if (_value != value) { _value = value; PlayerPrefs.SetInt(_prefKey, _value); } }
	}
}