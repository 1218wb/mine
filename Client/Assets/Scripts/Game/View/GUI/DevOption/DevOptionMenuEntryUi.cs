using UnityEngine;
using System.Collections;

[ExecuteInEditMode]
[RequireComponent(typeof(UIWidget))]
public class DevOptionMenuEntryUi : MonoBehaviour
{
	public UIWidget _widget;
	void Awake()
	{
		if (_widget == null)
			_widget = GetComponent<UIWidget>();
	}

	public float width
	{
		get { return _widget.width; }
	}

	public float height
	{
		get { return _widget.height; }
	}

	void Update()
	{
		if (_widget == null)
			_widget = GetComponent<UIWidget>();
	}
}
