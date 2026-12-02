using UnityEngine;
using System.Collections;

[RequireComponent(typeof(Renderer))]
public class SoftClipping : MonoBehaviour
{

	public Material _targetMaterial;

	public Vector4 _clipRange = new Vector4(0f, 0f, 300f, 200f);
	public Vector2 _clipSoft = new Vector2(4f, 4f);

	void OnWillRenderObject()
	{
		if (_targetMaterial != null)
		{
			_targetMaterial.mainTextureOffset = new Vector2(-_clipRange.x / _clipRange.z, -_clipRange.y / _clipRange.w);
			_targetMaterial.mainTextureScale = new Vector2(1f / _clipRange.z, 1f / _clipRange.w);

			Vector2 sharpness = new Vector2(1000.0f, 1000.0f);
			if (_clipSoft.x > 0f) sharpness.x = _clipRange.z / _clipSoft.x;
			if (_clipSoft.y > 0f) sharpness.y = _clipRange.w / _clipSoft.y;
			_targetMaterial.SetVector(@"_ClipSharpness", sharpness);
		}
	}
}
