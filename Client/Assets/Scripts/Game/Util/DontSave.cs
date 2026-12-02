using UnityEngine;
using System.Collections;

[ExecuteInEditMode]
public class DontSave : MonoBehaviour {

	void Start()
	{
		FrDebug.Log("Start - " + gameObject.name);
	}

	void Awake()
	{
		FrDebug.Log("Awake - " + gameObject.name);

		gameObject.hideFlags = HideFlags.DontSave;
	}

	void Reset()
	{
		FrDebug.Log("Reset - " + gameObject.name);
		gameObject.hideFlags = HideFlags.DontSave;
	}

	void OnDisable()
	{
		FrDebug.Log("OnDisable - " + gameObject.name);
	}

}
