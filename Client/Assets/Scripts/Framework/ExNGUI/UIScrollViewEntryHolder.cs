using UnityEngine;
using System.Collections;

/// <summary>
/// UI로딩속도 향상을 위한 장치. UIScrollView의 엔트리 목록을 모두 로드하는 대신 'UIScrollViewEntryHolder'이용하여 부분적으로 로드하여 부모UI의 로딩속도를 개선한다.
/// 사용방법
///		1. 이 컴포넌트로, 원래의 EntryUi로 사용될 Prefab과 동일한 사이즈의 Prefab을 구성한다.
///		2. UI에서는 EntryUi를 로딩하는 대신 이 홀더를 해당 포지션에 로딩한다.
///		3. holder에서 onEntryVisible()이 호출되면 원본 EntryUi를 로딩한다.
/// </summary>
[ExecuteInEditMode]
[RequireComponent(typeof(UIWidget))]
public class UIScrollViewEntryHolder : MonoBehaviour
{
	public UIWidget _widget;
	public string groupName { get; set; }
	public int index { get; set; }

	public string charNameKey { get; set; }

	public GameObject attachedEntryUi { get; set; }

	public delegate void OnEntryVisible(UIScrollViewEntryHolder holder, string groupName, int index);
	public OnEntryVisible onEntryVisible;

	bool _widgetIsVisible = false;

	public void ClearRefs()
	{
		attachedEntryUi = null;
		onEntryVisible = null;
	}
	void Awake()
	{
		if (!Application.isPlaying)
			return;

		// 위젯이 Clipping패널로부터 visible판단을 받을 때, owner로 그 값을 전달한다.
		_widget.onVisibilityTest = (visible) =>
		{
			_widgetIsVisible = visible;
			if (visible)
			{
				if(onEntryVisible != null)
					onEntryVisible(this, groupName, index);
			}
		};
	}
	
#if UNITY_EDITOR
	void Update ()
	{
		if (_widget == null)
			_widget = GetComponent<UIWidget>();
	}
#endif

	public void TryAttachEntryUi()
	{
		if(_widgetIsVisible && onEntryVisible != null)
			onEntryVisible(this, groupName, index);
	}
}
