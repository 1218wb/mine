using UnityEngine;
using System.Collections;

public class RendererMaterial : MonoBehaviour {

	public Texture _texture;
	public Shader _shader;
	public Renderer[] _renderers;

	Material _material;

	public Material material 
	{
		get { if(_material==null) Apply(); return _material; }
	}

	void Awake()
	{
		Apply();
	}

	public void Apply()
	{
		if (_shader == null || _texture == null)
			return;

		if(_material != null)
			NGUITools.Destroy(_material);

		_material = new Material(_shader);
		_material.mainTexture = _texture;

		if (_renderers != null)
		{
			for (int i = 0; i < _renderers.Length; i++)
				if(_renderers[i] != null)
					_renderers[i].material = _material;
		}
	}

	void OnDestroy()
	{
		if (_material != null)
			NGUITools.Destroy(_material);
	}
}
