using UnityEngine;
using System.Collections;

[ExecuteInEditMode]
[AddComponentMenu("NGUI/Interaction/NGUI Slider Set Target Alpha")]
public class UISliderSetTargetAlpha : MonoBehaviour {

	public UISlider _slider;
	public Transform _target;

	void Awake()
	{
		if(_slider == null)
			_slider = GetComponent<UISlider>();
	}

	void Reset()
	{
		if(_slider == null)
			_slider = GetComponent<UISlider>();
	}

	void OnStart()
	{
		_AdjustAlpha();
	}

	public void OnChangeSlider()
	{
		if (_target == null)
			return;

		_AdjustAlpha();
	}

	void _AdjustAlpha()
	{
		UIPanel targetPanel = _target.GetComponent<UIPanel>();
		if (targetPanel != null)
			targetPanel.alpha = _slider.value;

		UIWidget widget = _target.GetComponent<UIWidget>();
		if (widget != null)
			widget.alpha = _slider.value;
	}
}
