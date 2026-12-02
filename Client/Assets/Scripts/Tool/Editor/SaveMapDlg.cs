using UnityEngine;
using System.Collections;
using UnityEditor;

class SaveMapDlg : EditorWindow
{

	public string _name;
	bool _firstRender;
	CallbackType _cb;
	void OnEnable()
	{
		_firstRender = true;
	}

	void OnGUI()
	{
		GUI.SetNextControlName("Map Name");
		_name = EditorGUILayout.TextField("Map Name", _name);

		if (GUILayout.Button("test"))
			GUI.FocusControl("Map Name");

		if (GUILayout.Button("OK"))
		{
			OnClickOK();
			GUIUtility.ExitGUI();
		}

		if (_firstRender)
		{
			GUI.FocusControl("Map Name");
			_firstRender = false;
		}
	}

	void OnClickOK()
	{
		_name = _name.Trim();

		if (string.IsNullOrEmpty(_name))
		{
			EditorUtility.DisplayDialog("Error", "Wrong File name", "OK");
			return;
		}
		
		Close();

		if (_cb != null)
			_cb();
	}

	public void ShowDlg(CallbackType cb = null)
	{
		_cb = cb;
	}

}

