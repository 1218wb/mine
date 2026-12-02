using UnityEngine;
using System.Collections;
using System.Collections.Generic;


public class SfxCameraNode : MonoBehaviour
{
	static List<Camera> _cameraStack = new List<Camera>();
	bool _cameraEnabled = false;
	Camera _camera;
    static Camera _orgCamera;

	void Awake()
	{
		_camera = GetComponent<Camera>();
		//if (DeviceConfig.instance.useBloomEffect)
		//{
		//	BloomOptimized bloom = _camera.GetComponent<BloomOptimized>();
		//	if (bloom)
		//		bloom.enabled = true;
		//}
	}

	void OnDestroy()
	{
		if (_cameraEnabled)
		{
			_cameraEnabled = false;
			_RemoveFromStack();
		}
	}
	
	void Update()
	{
		if (!_cameraEnabled)
		{
			if (_camera.enabled)
			{
                _OnCameraEnabled();
            }
		}
		if (_cameraEnabled)
		{
			if (!_camera.enabled)
			{
                _OnCameraDisabled();
			}
		}
	}

    void OnEnable()
    {
        if (!_cameraEnabled)
            _OnCameraEnabled();
    }

    void OnDisable()
    {
        if (_cameraEnabled)
            _OnCameraDisabled();
    }

    void _OnCameraEnabled()
    {
        _cameraEnabled = true;
		
		if (ResolutionManager.Instance != null)
			_camera.rect = ResolutionManager.Instance._modCamRect;

        _AddToStack();
    }

    void _OnCameraDisabled()
    {
        _cameraEnabled = false;
        _RemoveFromStack();
    }

	void _AddToStack()
	{
		FrDebug.Assert(_cameraStack.IndexOf(_camera) == -1);
		
		if (_cameraStack.Count==0)
		{
			Camera currCamera = Camera.main;
			if (currCamera == null && MainFrame.Instance != null)
				currCamera = MainFrame.Instance.GetWorldCamera();

			if (currCamera != null && currCamera != _camera)
			{
				_orgCamera = currCamera;
				currCamera.enabled = false;
			}
        }
		_cameraStack.Add(_camera);
		_camera.gameObject.tag = @"MainCamera";
	}
	void _RemoveFromStack()
	{
		FrDebug.Assert(_cameraStack.IndexOf(_camera) != -1);
		if (_cameraStack[_cameraStack.Count - 1] == _camera)
			_camera.gameObject.tag = @"Untagged";
		_cameraStack.Remove(_camera);

		if(_cameraStack.Count == 0)
		{
			// Find original main cam
			if (_orgCamera != null)
				_orgCamera.enabled = true;
		}
		else
			_cameraStack[_cameraStack.Count - 1].enabled = true;
	}

}
