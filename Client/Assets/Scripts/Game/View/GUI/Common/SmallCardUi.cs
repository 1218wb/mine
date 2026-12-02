using HoldemLogic;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class SmallCardUi : MonoBehaviour
{
	float _alpha = 1;

	public float Alpha
	{
		get { return _alpha; }
		set { _alpha = value; GetComponent<UIWidget>().alpha = _alpha; }
	}

	float _heading = float.MinValue;
	public float Heading
	{
		get { if (_heading == float.MinValue) _heading = transform.rotation.eulerAngles.z; return _heading; }
		set { _heading = value; transform.rotation = Quaternion.Euler(new Vector3(0, 0, _heading)); }
	}

}
