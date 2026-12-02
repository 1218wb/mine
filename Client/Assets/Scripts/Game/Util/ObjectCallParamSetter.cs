using UnityEngine;
using System.Collections;

public class ObjectCallParamSetter : MonoBehaviour
{
	public UILabel _param1Src;
	public string _param0;
	public string _target;
	
	public void OnUpdate()
	{
		if (!string.IsNullOrEmpty(_target))
		{
			GameObject goTarget = GameObject.Find(_target);
			if (goTarget != null)
			{
				ObjectCall oc = goTarget.GetComponent<ObjectCall>();
				oc._params = oc._params.Resize(2);
				oc._params[0] = _param0;
				oc._params[1] = _param1Src == null ? null : _param1Src.text;
				oc.CallArg2();
			}
		}
	}
}
