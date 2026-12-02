using UnityEngine;
using System.Collections;

/// <summary>
/// UIListViewOld의 Item으로 사용될 GameObject는 UIListEntryOld 컴포넌트를 포함해야 한다. 
/// </summary>
public class UIListEntryOld : MonoBehaviour
{
	public UIListViewOld.ListNode _listNode;

	protected UIListViewOld _ownerScrollView;
	protected UIListView _ownerListView;

	public CallbackType onClick { get; set; }
	public CallbackType onLongTouch { get; set; }

	public UIListViewOld ownerScrollView
	{
		get {
			if (_ownerScrollView == null)
				_ownerScrollView = NGUITools.FindInParents<UIListViewOld>(gameObject);
			return _ownerScrollView; 
		}
		set { _ownerScrollView = value; }
	}

	public UIListView ownerListView
	{
		get
		{
			if (_ownerListView == null)
				_ownerListView = NGUITools.FindInParents<UIListView>(gameObject);
			return _ownerListView;
		}
		set { _ownerListView = value; }
	}

	public int itemIndex
	{
		get { return _listNode.index; }
	}

	public void OnClick()
	{
		// SmartButton 컴포넌트가 있는 경우엔 UICamera로부터의 OnClick신호는 건너뛴다.
		if (GetComponent<UISmartButton>() != null && UISmartButton.current == null)
			return;

		// SmartButton 컴포넌트가 없는 경우(UICamera로부터의 OnClick신호인 경우)
		if(UISmartButton.current == null)
			SoundManager.Instance.PlaySoundId(@"UI_Button");

		if (onClick != null)
			onClick();
		else if(ownerScrollView != null)
			ownerScrollView.OnClickListViewItem(this);
		else if (ownerListView != null)
			ownerListView.OnClickEntry(this);

	}

	// 이제 SmartButton의 핸들러로 OnClickBt()을 지정할 필요는 없다. OnClick()을 사용해도 됨.
	public void OnClickBt()
	{
		if (onClick != null)
			onClick();
		else if (ownerScrollView != null)
			ownerScrollView.OnClickListViewItem(this);
		else if (ownerListView != null)
			ownerListView.OnClickEntry(this);
	}
	public void OnLongTouch()
	{
		if (onLongTouch != null)
			onLongTouch();
		else if (ownerScrollView != null)
			ownerScrollView.OnLongTouchListViewItem(this);
		else if (ownerListView != null)
			ownerListView.OnLongTouchEntry(this);
	}
}