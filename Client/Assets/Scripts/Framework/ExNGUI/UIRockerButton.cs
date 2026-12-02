using UnityEngine;
using System.Collections;
using System.Collections.Generic;

public class UIRockerButton : MonoBehaviour {

	public UISprite _upperSp;
	public UILabel _upperLb;

	public UISprite _lowerSp;
	public UILabel _lowerLb;

	[Range(0, 1)]
	public float _maxTilt = 0.80f;

	[Tooltip("토글 전환에 걸리는 시간")]
	public float _transitionTime = 0.1f;

	public Color _upperSpInactiveColor = Color.gray;
	public Color _upperLbInactiveColor = Color.gray;
	public Color _lowerSpInactiveColor = Color.gray;
	public Color _lowerLbInactiveColor = Color.gray;

	Color _upperSpActiveColor;
	Color _lowerSpActiveColor;
	Color _upperLbActiveColor;
	Color _lowerLbActiveColor;

	static public UIRockerButton current;

	[HideInInspector]
	public List<EventDelegate> onClick = new List<EventDelegate>();

	// 0이면 버튼 윗쪽이 액티브, 1이면 아랫쪽이 액티브
	int _state = 0;
	
	bool _started = false;
	float _height;
	float _lerpT = 0;

	/// <summary>
	/// 0이면 버튼 윗쪽이 액티브, 1이면 아랫쪽이 액티브
	/// </summary>
	public int state
	{
		get
		{
			return _state;
		}
		set
		{
			_state = value;
			if (_started)
			{
			}
		}
	}
	
	void Start ()
	{
		_height = Mathf.Max(1, _upperSp.height);
		_upperSpActiveColor = _upperSp.color;
		_upperLbActiveColor = _upperLb.color;
		_lowerSpActiveColor = _lowerSp.color;
		_lowerLbActiveColor = _lowerLb.color;

		_lerpT = (_state == 0) ? 0f : 1f;
		_UpdateElements();

		_started = true;
	}

	public void OnClick()
	{
		_state = (_state == 0) ? 1 : 0;

		current = this;
		EventDelegate.Execute(onClick);
		current = null;
	}

	void Update ()
	{
		// state = 0인 경우(윗쪽 면이 액티브) lerpT는 0이어야 하며 그렇지 않은 경우는 점차 줄인다
		// state = 1인 경우(아랫 면이 액티브) lerpT는 1이어야 하며 그렇지 않은 경우는 점차 늘인다
		if (_state == 0 && _lerpT > 0)
		{
			float deltaTime = Time.deltaTime / Mathf.Max(_transitionTime, 0.001f);
			_lerpT = Mathf.Max(0, _lerpT - deltaTime);
			_UpdateElements();
		}
		else if (_state == 1 && _lerpT < 1)
		{
			float deltaTime = Time.deltaTime / Mathf.Max(_transitionTime, 0.001f);
			_lerpT = Mathf.Min(1, _lerpT + deltaTime);
			_UpdateElements();
		}
	}

	void _UpdateElements()
	{
		float minTilt = 1f - _maxTilt;

		float currTilt = Mathf.Lerp(_maxTilt, minTilt, _lerpT);
		Vector3 upperScale = new Vector3(1, currTilt, 1);
		Vector3 upperOffset = new Vector3(0, _height * (1f-currTilt) * 0.5f, 0);
		Color upperSpColor = Color.Lerp(_upperSpActiveColor, _upperSpInactiveColor, _lerpT);
		Color upperLbColor = Color.Lerp(_upperLbActiveColor, _upperLbInactiveColor, _lerpT);

		Vector3 lowerScale = new Vector3(1, 1f-currTilt, 1);
		Vector3 lowerOffset = new Vector3(0, _height * (-currTilt) * 0.5f, 0);
		Color lowerSpColor = Color.Lerp(_lowerSpInactiveColor, _lowerSpActiveColor, _lerpT);
		Color lowerLbColor = Color.Lerp(_lowerLbInactiveColor, _lowerLbActiveColor, _lerpT);

		_upperSp.transform.localScale = upperScale;
		_upperSp.transform.localPosition = upperOffset;
		_upperSp.color = upperSpColor;
		_upperLb.transform.localScale = upperScale;
		_upperLb.transform.localPosition = upperOffset;
		_upperLb.color = upperLbColor;

		_lowerSp.transform.localScale = lowerScale;
		_lowerSp.transform.localPosition = lowerOffset;
		_lowerSp.color = lowerSpColor;
		_lowerLb.transform.localScale = lowerScale;
		_lowerLb.transform.localPosition = lowerOffset;
		_lowerLb.color = lowerLbColor;
	}


	
}
