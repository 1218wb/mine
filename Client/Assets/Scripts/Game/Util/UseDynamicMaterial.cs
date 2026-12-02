using UnityEngine;
using System.Collections;

[ExecuteInEditMode]
public class UseDynamicMaterial : MonoBehaviour {

	
	public DynamicMaterial _dynMtrl;

	Renderer _renderer;


	void Awake()
	{
		_renderer = GetComponent<Renderer>();
	}

	void Start ()
	{
		if (_renderer != null && _dynMtrl != null)
			_renderer.material = _dynMtrl.materialInstance;
	}
	
	// Update is called once per frame
	void Update ()
	{
	}

	public void Reset()
	{
		if (_renderer != null && _dynMtrl != null)
			_renderer.material = _dynMtrl.materialInstance;
		FrDebug.Log("UseDynamicMaterial.Reset()");
	}
}
