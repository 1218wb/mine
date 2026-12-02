using UnityEngine;
using System.Collections;
using UnityEditor;
using System.Collections.Generic;
using System.IO;
using System.Text;

/// <summary>
/// Editor코드 작성시 EditorPrefs.bool값을 필요시점에 로드하여 사용할 수 있도록 한 래핑 Bool Value클래스.
/// </summary>
public class EditorPrefBool
{
	int _value = -1;
	bool _defaultValue;
	string _prefKey;
	public EditorPrefBool(string prefKey, bool defaultVal = false) { _prefKey = prefKey; _defaultValue = defaultVal;  }
	public bool value
	{
		get { if (_value == -1)	_value = (EditorPrefs.GetBool(_prefKey, _defaultValue) ? 1 : 0); return _value == 1; }
		set { int newVal = (value ? 1 : 0); if (_value != newVal) { _value = newVal; EditorPrefs.SetBool(_prefKey, _value == 1); } }
	}
}
/// <summary>
/// Editor코드 작성시 EditorPrefs.int값을 필요시점에 로드하여 사용할 수 있도록 한 래핑 Int Value클래스.
/// </summary>
public class EditorPrefInt
{
	int _value = int.MinValue;
	int _defaultValue;
	string _prefKey;
	public EditorPrefInt(string prefKey, int defaultVal = 0) { _prefKey = prefKey; _defaultValue = defaultVal; }
	public int value
	{
		get { if (_value == int.MinValue)	_value = EditorPrefs.GetInt(_prefKey, _defaultValue); return _value; }
		set { if (_value != value) { _value = value; EditorPrefs.SetInt(_prefKey, _value); } }
	}
}

public class EditorPrefString
{
	string _value = string.Empty;
	string _defaultValue;
	string _prefKey;
	public EditorPrefString(string prefKey) { _prefKey = prefKey; _defaultValue = string.Empty; }
	public EditorPrefString(string prefKey, string defaultValue) { _prefKey = prefKey; _defaultValue = defaultValue; }
	public string value
	{
		get { if (_value == string.Empty)	_value = EditorPrefs.GetString(_prefKey, _defaultValue); return _value; }
		set { if (_value != value) { _value = value; EditorPrefs.SetString(_prefKey, _value); } }
	}
}
