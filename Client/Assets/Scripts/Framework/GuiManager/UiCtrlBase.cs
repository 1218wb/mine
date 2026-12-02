using UnityEngine;
using System.Collections;
using System.Collections.Generic;
using System;

public abstract class UiCtrlBase : MonoBehaviour
{
	[NonSerialized] public UiCtrl _parentUiCtrl;

	protected UiId _uiId = UiId.Invalid;
	
	public UiId uiId { get { return _uiId; } set { _uiId = value; } }

	protected List<UiCtrlBase> _childUiCtrls;

	[System.NonSerialized]
	public bool _loadByQueue = false;

	[NonSerialized]
	//public UiCallbackType<ResultType> _resultCbD;
	public Delegate _resultCbD;

	public virtual void Close(UiResult result = null)
	{
	}
	public abstract void _Init();
	public abstract void _Deactivate();
	public abstract void _OnWillDestroy();

	public abstract bool HandleEscapeKey();

	public List<UiCtrlBase> GetChildUis()
	{
		return _childUiCtrls;
	}

	protected void _AddChild(UiCtrlBase uiCtrl)
	{
		if (_childUiCtrls == null)
			_childUiCtrls = new List<UiCtrlBase>();

		_childUiCtrls.Add(uiCtrl);
	}

	protected void _RemoveChild(UiCtrlBase uiCtrl)
	{
		int iChild = _FindChild(uiCtrl);
		if (iChild == -1)
		{
			FrDebug.Assert(false);
			return;
		}
		_childUiCtrls.RemoveAt(iChild);
	}

	protected int _FindChild(UiCtrlBase uiCtrl)
	{
		if (_childUiCtrls != null)
		{
			for (int i = 0; i < _childUiCtrls.Count; i++)
				if (_childUiCtrls[i] == uiCtrl)
					return i;
		}
		return -1;
	}

	public void _SetParent(UiCtrl parent)
	{
		_parentUiCtrl = parent;
		parent._AddChild(this);
	}

	protected void _ClearParent()
	{
		if (_parentUiCtrl != null)
		{
			_parentUiCtrl._RemoveChild(this);
			_parentUiCtrl = null;
		}
	}
	

	
	
}
