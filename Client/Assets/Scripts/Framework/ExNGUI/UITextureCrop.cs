using UnityEngine;
using System.Collections;

[ExecuteInEditMode]
public class UITextureCrop : MonoBehaviour {

	public float _height = 1;
	public float _width = 1;
	UITexture _tex;
	void Start () {
		if (_tex == null)
			_tex = GetComponent<UITexture>();
	}
	
	void Update () {

		if (_tex == null)
			return;

		transform.localScale = new Vector3(_width, _height, 1);
		Rect rc = _tex.uvRect;
		rc.x = (1f - _width) * 0.5f;
		rc.y = (1f -_height) * 0.5f;
		rc.width = _width;
		rc.height = _height;
		_tex.uvRect = rc;
	}
}
