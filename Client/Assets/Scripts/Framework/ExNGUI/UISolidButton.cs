using UnityEngine;
using System.Collections;
using System.Collections.Generic;

public class UISolidButton : MonoBehaviour
{
	public UISprite _overlaySp;
	public UILabel _captionLb;
	public Color _labelInactiveColor = Color.gray;

	int _state = 0; // 1: active, 0:inactive

	bool _isStarted = false;
	Color _labelActiveColor;

	static public UISolidButton current;

	public List<EventDelegate> onClick = new List<EventDelegate>();

	public int state
	{
		get { return _state; }

		set { _state = value; if (_isStarted) Refresh();  }
	}

	void Start ()
	{
		_isStarted = true;
		_labelActiveColor = _captionLb.color;

		Refresh();
	}
	
	void Update ()
	{
	
	}

	void OnClick()
	{
		// 토글 테스트
		if (onClick == null)
		{
			_state = _state == 0 ? 1 : 0;
			Refresh();
		}

		if (onClick != null)
		{
			current = this;
			EventDelegate.Execute(onClick);
			current = null;
		}
	}

	void Refresh()
	{
		bool isActive = (_state == 1);
		NGUITools.SetActive(_overlaySp.gameObject, isActive);

		// active시 label은 약간 위로 올린다.
		Vector3 labelPos = _captionLb.transform.localPosition;
		labelPos.y = isActive ? 5 : 0;
		_captionLb.transform.localPosition = labelPos;
		_captionLb.color = isActive ? _labelActiveColor : _labelInactiveColor;
	}


}
