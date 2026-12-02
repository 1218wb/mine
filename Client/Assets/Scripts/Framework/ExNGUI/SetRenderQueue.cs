using UnityEngine;
using System;
using System.Collections.Generic;

[AddComponentMenu("FR NGUI/SetRenderQueue(ParticleSystem)")]
public class SetRenderQueue : MonoBehaviour
{
	[SerializeField]
	int _renderQueue = 3000;

	Material _mtrl;
	bool _started;

	public int renderQueue
	{
		get { return _renderQueue; }
		set
		{
			_renderQueue = value;
			if (_started)
				UpdateRenderQueue();
		}
	}
	
	void Start()
	{
		_started = true;
		UpdateRenderQueue();
	}

	[ContextMenu("UpdateRenderQueue")]
	void UpdateRenderQueue()
	{
		Renderer ren = GetComponent<Renderer>();

		if (_mtrl != null)
		{
			_mtrl.renderQueue = renderQueue;
			if (ren.material != _mtrl)
				ren.material = _mtrl;
			return;
		}

		if (ren == null)
		{
			ParticleSystem sys = GetComponent<ParticleSystem>();
			if (sys != null) ren = sys.GetComponent<Renderer>();
			if (ren == null)
				ren = GetComponent<Renderer>();
		}
		
		if (ren != null && ren.sharedMaterial != null)
		{
			_mtrl = new Material(ren.sharedMaterial);
			_mtrl.renderQueue = renderQueue;
			ren.material = _mtrl;
		}
	}
	void OnDestroy() { if (_mtrl != null) Destroy(_mtrl); }
}