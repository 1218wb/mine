using UnityEngine;
using System.Collections;

public class SfxAnimEvent : MonoBehaviour
{

	// Use this for initialization
	void Start()
	{
		FrDebug.Log("SfxAnimEvent - Start");
		OnStart();
	}

	// Update is called once per frame
	void Update()
	{
		
	}
	void OnDestroy()
	{
		FrDebug.Log("SfxAnimEvent gameObject has destroyed");
	}
	virtual protected void OnStart() { }
}

