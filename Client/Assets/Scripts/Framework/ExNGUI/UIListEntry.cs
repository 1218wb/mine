using UnityEngine;
using System.Collections;

/// <summary>
/// </summary>
public class UIListEntry : MonoBehaviour
{
	[HideInInspector] public UIScrollView scrollView;
	[HideInInspector]	public int index;

	// ScrollViewEx에서 사용됨
	UIWidget _baseWidget = null;
	public UIWidget BaseWidget
	{
		get
		{
			if (_baseWidget == null)
				_baseWidget = GetComponent<UIWidget>();
			return _baseWidget;
		}
	}

	// ScrollViewEx에서 사용됨
	public bool VisibilityState { get; set; }

	void OnClick()
	{
		// Collider 터치시 UICamera에 의해 기본 호출되는 함수. UISmartButton이 있는 경우는 진행되지 않게 한다.
		//if (GetComponent<UISmartButton>() != null)
		//	return;

		//if (scrollView != null)
		//	scrollView.OnClickEntry(this);
	}
	public void OnClickBt()
	{
		if (scrollView is UIListView)
			((UIListView)scrollView).OnClickEntry(this);
		else if(scrollView is UIScrollViewEx)
			((UIScrollViewEx)scrollView).HandleClickEntryUi(this);
	}
	public void OnLongTouch()
	{
		if (scrollView is UIListView)
			((UIListView)scrollView).OnLongTouchEntry(this);
		else if (scrollView is UIScrollViewEx)
		{ }
	}

	void Update()
	{
		OnUpdate();
	}

	protected virtual void OnUpdate()
	{
	}

	
}