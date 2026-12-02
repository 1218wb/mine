using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class ChangeToCenterPivot : MonoBehaviour {
	public enum ExecuteType
	{
		None,
		OnStart,
		OnFirstUpdate,
	}
	public ExecuteType _executeType = ExecuteType.OnFirstUpdate;

	public List<UIWidget> _targetWidgets = new List<UIWidget>();
	bool _isFirstUpdate = true;

	void Start ()
	{
		if (_targetWidgets.IsNullOrEmpty())
			_targetWidgets.Add(GetComponent<UIWidget>());

		if (_executeType == ExecuteType.OnStart)
			Execute();
	}
	
	void Update ()
	{
		if (_isFirstUpdate && _executeType == ExecuteType.OnFirstUpdate)
			Execute();
		_isFirstUpdate = false;
	}

	public void Execute()
	{
		foreach(UIWidget w in _targetWidgets)
			if(w) w.pivot = UIWidget.Pivot.Center;
	}
}
