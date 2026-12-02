using UnityEngine;
using System.Collections;

[ExecuteInEditMode]
public class SfxCameraController : MonoBehaviour
{
	public Vector3 _position;
	public Vector3 _rotation;
	public float _fov;

	CameraPose _oldCameraPose;
	bool _hasCameraPoseBackup = false;
	void Awake()
	{
		if (Application.isPlaying)
			_BackupCameraProperties();
	}
	// Use this for initialization
	void Start()
	{

	}
	void OnDestroy()
	{
		if (Application.isPlaying && _hasCameraPoseBackup)
			_RestoreCameraProperties();
	}

	void _BackupCameraProperties()
	{
		_oldCameraPose = CameraUtil.GetCameraPose(Camera.main);
		_hasCameraPoseBackup = true;
	}
	void _RestoreCameraProperties()
	{
		CameraUtil.SetCameraPose(Camera.main, _oldCameraPose);
		_hasCameraPoseBackup = false;
	}

	// Update is called once per frame
	void Update()
	{
		if (Application.isPlaying)
			_UpdateCamera();
	}

#if UNITY_EDITOR
	void OnStartAnimationMode()
	{
		_BackupCameraProperties();
	}
	void OnStopAnimationMode()
	{
		if(_hasCameraPoseBackup)
			_RestoreCameraProperties();
	}

	void UpdateInEditMode()
	{
		if(SfxManager._isAnimationMode)
			_UpdateCamera();

		
		
	}
#endif

	void _UpdateCamera()
	{
		Camera cam = Camera.main;
		Transform t = transform;

		cam.transform.position = t.position;
		cam.transform.rotation = t.rotation;

		
	}
}
