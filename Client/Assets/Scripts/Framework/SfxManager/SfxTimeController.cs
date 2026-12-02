using UnityEngine;
using System.Collections;

public class SfxTimeController : MonoBehaviour {

	public float _timeRate = 1;
	// Use this for initialization
	void Start () {
	
	}
	
	// Update is called once per frame
	void Update () {

		if (TimeSystem.Instance != null)
			TimeSystem.Instance._instantTimeScale = _timeRate;
	}
}
