using UnityEngine;
using System.Collections;

public class CameraShakerTest : MonoBehaviour {

	public Vector3 _size;
	public float _mass;
	public float _duration;
	public bool _localSpace;

	public bool _trigger;
	// Use this for initialization
	void Start () {
	
	}
	
	// Update is called once per frame
	void Update () {

		if (_trigger)
		{
			_trigger = false;

			CameraController controller = GetComponent<CameraController>();
			controller.StartShake(_localSpace, _size, _mass, _duration, 0);
		}
	}
}
