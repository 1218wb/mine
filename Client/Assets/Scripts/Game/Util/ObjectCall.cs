using UnityEngine;
using System.Collections;

public class ObjectCall : MonoBehaviour {

	public EventDelegate _delegate;
	public object[] _params;

	public void CallArg0()
	{
		if (_delegate != null)
			_delegate.Execute();
	}
	
	public void CallArg1()
	{
		if (_delegate != null && _params != null && _params.Length >= 1)
		{
			_delegate.parameters[0].value = _params[0];
			_delegate.Execute();
		}
	}

	public void CallArg2()
	{
		if (_delegate != null && _params != null && _params.Length >= 2)
		{
			_delegate.parameters[0].value = _params[0];
			_delegate.parameters[1].value = _params[1];
			try
			{
				_delegate.Execute();
			}
			catch (System.Exception)
			{
			}
		}
	}

	public void CallArg3()
	{
		if (_delegate != null && _params != null && _params.Length >= 3)
		{
			_delegate.parameters[0].value = _params[0];
			_delegate.parameters[1].value = _params[1];
			_delegate.parameters[2].value = _params[2];
			try
			{
				_delegate.Execute();
			}
			catch (System.Exception)
			{
			}
		}
	}
}
