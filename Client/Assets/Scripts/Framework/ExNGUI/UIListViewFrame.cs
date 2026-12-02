using UnityEngine;
using System.Collections;

[RequireComponent(typeof(UIWidget))]
public class UIListViewFrame : MonoBehaviour
{
	public UIScrollView _scrollView;

	// inspector에 노출하지 않는다. _scrollView에 링크하는 걸로 통일.
	[HideInInspector] public UIListView _listView;

	// inspector에 노출하지 않는다. _scrollView에 링크하는 걸로 통일.
	[HideInInspector] public UIListViewOld _listViewOld;

	bool _initialized = false;
	void Start ()
	{
		if (_scrollView == null && _listView != null)
			_scrollView = _listView;
		if (_scrollView == null && _listViewOld != null)
			_scrollView = _listViewOld;

		Init();
	}

	public void Init()
	{
		if (_initialized)
			return;
		_FitListViewCenterAndClipHeight();
		_initialized = true;
	}

	private void Update()
	{
#if UNITY_EDITOR
		// 즉석 해상도 변경시 확인 용이하게.
		UIWidget w = GetComponent<UIWidget>();
		if (w == null || _scrollView == null)
			return;
		UIPanel panel = _scrollView.transform.GetComponent<UIPanel>();
		Vector4 c = panel.baseClipRegion;
		if (c.z != w.width || c.w != w.height)
		{
			c.z = w.width;
			c.w = w.height;
			panel.baseClipRegion = c;
			_scrollView.ResetPosition();
		}
#endif
	}

	void _FitListViewCenterAndClipHeight()
	{
		// 해상도에 의해 교정이 된 widget을 가지고 listView의 center 및 clip사이즈를 조정한다.
		//
		UIWidget w = GetComponent<UIWidget>();
		if (w == null)
			return;

		w.autoResizeBoxCollider = true;

		// Widget anchor는 Update시점 이후에나 동작하므로 Start시점에 동작시키기 위해 Widget을 직접 Update시켜준다.
		w.Update();

		if (_scrollView == null)
			return;

		// listView의 포지션을 widget의 센터로 교정한다.
		_scrollView.transform.position = w.worldCenter;

		// ListView의 panel clip영역의 height를 widget의 height로 교정한다.
		UIPanel panel = _scrollView.transform.GetComponent<UIPanel>();
		Vector4 c = panel.baseClipRegion;

		//bool isHorizontal = (_scrollView != null && _scrollView.canMoveHorizontally);
		//bool isVertical = (_scrollView != null && _scrollView.canMoveVertically);
		//if(isHorizontal)
			c.z = w.width;
		//if(isVertical)
			c.w = w.height;

		panel.baseClipRegion = c;
		panel.clipOffset = Vector2.zero;

		_scrollView.ResetPosition();
	}
}
