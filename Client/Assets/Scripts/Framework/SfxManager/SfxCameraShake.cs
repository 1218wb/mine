using UnityEngine;
using System.Collections;
using System.Collections.Generic;

public class SfxCameraShake : MonoBehaviour
{
	[Tooltip("카메라를 흔들것인가(카메라 로컬을 사용할 것인가)")]
	public bool _cameraLocal;
	public Vector3 _shakeSize;
	public float _shakeMass;
	public float _shakeDelayTime;

	void Awake()
	{
		if (Camera.main != null)
		{
			CameraController controller = MainFrame.Instance.GetWorldCameraController();
			if (controller != null)
			{
				controller.ClearShake();
				controller.StartShake(_cameraLocal, _shakeSize, _shakeMass, 0, _shakeDelayTime);
			}
		}
	}

	void OnDestroy()
	{

	}

	void Update()
	{

	}

}