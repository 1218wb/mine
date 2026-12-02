//#define DEBUG_LOG
using UnityEngine;
using System.Collections;
using System.Collections.Generic;
using System;

/// <summary>
/// Node 오브젝트들을 재사용하는 ScrollView 버전.
/// 참고: http://idmanner.blog.me/70176641036
/// </summary>
[ExecuteInEditMode]
[RequireComponent(typeof(UIPanel))]
[AddComponentMenu("NGUI/Interaction/ListViewOld")]
public class UIListViewOld : UIScrollView
{
	public class ListNode
	{
		public ListNode prev;
		public ListNode next;
		public int index; // 실데이터 목록상의 인덱스.
		public GameObject target;

		public ListNode()
		{
			prev = next = null;
			index = -1;
			target = null;
		}

		// 저장된 index가 바뀌면 true를 리턴한다.
		public bool SetIndex(int index)
		{
			if (this.index == index)
				return false;

			this.index = index;

			target.name = string.Format(@"item index:{0}", index);

			if (target != null)
			{
				UIListEntryOld scr = target.GetComponent<UIListEntryOld>();
				scr._listNode = this;
			}
			return true;
		}
	}

	public UIGrid grid;
	public GameObject templatePrefab;
	public float _templatePrefabScale = 1;

	// true로 지정시, Focus를 잃거나 얻는 Item에 대해서 OnUpdateListEntry콜백이 호출된다.
	// 이를 이용해 외부에서 Focus를 나타내는 UI요소를 갱신시킬 수 있다.
	public bool updateListEntryOnFocusChanged { get; set; }

	// 아이템 전체 수량
	private int _itemCount;
	
	// 스크롤의 변화량 측정용
	private Vector3 _startPos = Vector3.zero;
	private Vector3 _prevPos = Vector3.zero;
	public Bounds boundsForDebug;

	// 재사용되는 내부 ListNode목록. Clip영역에 나타내지는 아이템 수 + 1~2개가 생성된다.
	private List<ListNode> _nodeList = new List<ListNode>();

	// Clip영역에 보여질 아이템 개수
	private int _minShowCount;

	// ListEntry가 화면에서 갱신될 필요가 있는 경우 호출되는 콜백.
	// updateListEntryOnFocusChanged가 true인 경우엔, 포커스를 잃거나 얻을 때도 호출된다.
	private OnUpdateEntryUi onUpdateListEntry;

	// Focus 인덱스가 바뀌었을 때 호출된다.
	private OnUpdateEntryUi onChangeFocusListEntry;

	[NonSerialized] public OnClickEntryUi onClickListEntry;
	[NonSerialized] public OnClickEntryUi onLongTouchListEntry;

	// 내부 ListNode관리용.
	private ListNode _headNode { get { return _nodeList.Count <= 0 ? null : _nodeList[0]; } }
	private ListNode _tailNode { get { return _nodeList.Count <= 0 ? null : _nodeList[_nodeList.Count - 1]; } }

	private bool _needTriggerSpringPanel = false;
	private UICenterOnChild _centerOnChild = null;
	private bool _inited = false;
	private int _focusedIdx = -1;

	private float _GetLinesInClipRect()
	{
		if (grid.arrangement == UIGrid.Arrangement.Horizontal)
		{
			return Mathf.Max(0.001f, panel.finalClipRegion.z / grid.cellWidth);
		}
		else
		{
			return Mathf.Max(0.001f, panel.finalClipRegion.w / grid.cellHeight);
		}
	}

	private int _GetMaxLines()
	{
		if (grid.arrangement == UIGrid.Arrangement.Horizontal)
		{
			float fLines = panel.finalClipRegion.z / grid.cellWidth;
			int ceil = Mathf.CeilToInt(fLines);
			return (ceil == Mathf.FloorToInt(fLines)) ? ceil + 2 : ceil + 1;
		}
		else
		{
			float fLines = panel.finalClipRegion.w / grid.cellHeight;
			int ceil = Mathf.CeilToInt(fLines);
			return (ceil == Mathf.FloorToInt(fLines)) ? ceil + 2 : ceil + 1;
		}
	}

	private int _GetMaxCol()
	{
		if (grid.arrangement == UIGrid.Arrangement.Horizontal)
		{
			float fLines = panel.finalClipRegion.z / grid.cellWidth;
			int ceil = Mathf.CeilToInt(fLines);
			return (ceil == Mathf.FloorToInt(fLines)) ? ceil + 2 : ceil + 1;
		}
		else
			return grid.maxPerLine;
	}

	private int _GetMaxRow()
	{
		if (grid.arrangement == UIGrid.Arrangement.Horizontal)
			return grid.maxPerLine;
		else
		{
			float fLines = panel.finalClipRegion.w / grid.cellHeight;
			int ceil = Mathf.CeilToInt(fLines);
			return (ceil == Mathf.FloorToInt(fLines)) ? ceil + 2 : ceil + 1;
		}
	}

	public override Bounds bounds
	{
		get
		{
			if (!mCalculatedBounds)
			{
				mCalculatedBounds = true;
				//mBounds = CalculateRelativeWidgetBounds2(mTrans, _firstTemplate, _lastTemplate);
				mBounds = CalculateRelativeWidgetBounds3(mTrans);
				boundsForDebug = mBounds;
			}
			return mBounds;
		}
	}

	override protected void Awake()
	{
		base.Awake();

	}

	override protected void Start()
	{
		base.Start();
		//_initialPos = mTrans.localPosition;
		//_prevPos = mTrans.localPosition;
		_centerOnChild = grid.GetComponent<UICenterOnChild>();
		if (_centerOnChild != null)
			_centerOnChild.onCenter = OnCenterizingFinished;
	}

	void Update()
	{
		// 나중에 Start된 scrollbar에 의해 springPanel이 다시 disable되버리기 때문에, 필요한 경우 SpringPanel을 한번 enable시켜준다.
		if (_needTriggerSpringPanel)
		{
			_needTriggerSpringPanel = false;
			//SpringPanel sp = GetComponent<SpringPanel>();
			//sp.strength = 1000;
			//sp.enabled = true;
		}
	}

	void Destory()
	{
		RemoveAll();
	}

	/// <summary>
	/// ListView초기화. 재호출될 수 있다.
	/// </summary>
	/// <param name="itemCnt">총 아이템 개수</param>
	/// <param name="focusIdx">포커스 인덱스 지정. SetFocusIndex() 참고</param>
	/// <param name="onUpdateListEntry">아이템 갱신필요 또는 포커스가 갱신될 때 호출되는 콜백</param>
	/// <param name="onChangeFocusListEntry">포커스가 갱신될 때 호출되는 콜백</param>
	public void Init(int itemCnt, int focusIdx, UIListViewFrameOld.ScrollValue scrollValue, OnUpdateEntryUi onUpdateListEntry, OnUpdateEntryUi onChangeFocusListEntry, OnClickEntryUi onClickListEntry)
	{
		_inited = false;

		UIListViewFrame lvf = NGUITools.FindInParents<UIListViewFrame>(gameObject);
		if (lvf != null)
			lvf.Init();

		if (mPanel == null) mPanel = GetComponent<UIPanel>();
		mTrans = transform;

		if (itemCnt <= focusIdx)
			focusIdx = itemCnt - 1;
		_focusedIdx = focusIdx;

		_itemCount = itemCnt;
		this.onUpdateListEntry = onUpdateListEntry;
		this.onChangeFocusListEntry = onChangeFocusListEntry;
		this.onClickListEntry = onClickListEntry;

		SetTemplate(_itemCount);

		RemoveAll();
		_nodeList.Clear();

		mTrans.localPosition = Vector3.zero;
		mPanel.clipOffset = Vector3.zero;

		//화면에 보여질 개수
		_minShowCount = _GetMaxCol() * _GetMaxRow();

		GameObject obj = null;
		ListNode prevItem = null;
		int ceiledItemCnt = (_itemCount % grid.maxPerLine) == 0 ? _itemCount : (_itemCount - (_itemCount % grid.maxPerLine) + grid.maxPerLine);
		int makeCount = Mathf.Min(ceiledItemCnt, _minShowCount);

		for (int i = 0; i < makeCount; i++)
		{
			obj = FrUtil.AddChild(grid.gameObject, templatePrefab);
			if (_templatePrefabScale != 1)
			{
				Vector3 newScale = obj.transform.localScale;
				newScale.x *= _templatePrefabScale;
				newScale.y *= _templatePrefabScale;
				obj.transform.localScale = newScale;
			}

			if (obj.GetComponent<UIDragScrollView>() == null)
				obj.AddComponent<UIDragScrollView>().scrollView = this;

			ListNode item = new ListNode();
			item.target = obj;
			UIListEntryOld svi = obj.GetComponent<UIListEntryOld>();
			svi.ownerScrollView = this;

			//item.SetIndex(iDrawBegin + i);
			item.SetIndex(-1);
			_nodeList.Add(item);

			item.prev = prevItem;
			item.next = null;
			if (prevItem != null)
				prevItem.next = item;
			prevItem = item;
		}

		_startPos = CalculateStartPos(true);
		
		int iDrawBegin = 0;

		if (scrollValue == null || scrollValue.drawBegin == -1)
		{
			//if (focusIdx > 0)
				iDrawBegin = _ImmediateMovePosToIndexRoughly(focusIdx, true);
		}
		else
		{
			iDrawBegin = _ImmediateMovePosToScrollValue(scrollValue);
			
		}

		_RebuildItemNodes(iDrawBegin, focusIdx);

		if (_focusedIdx != -1 && onChangeFocusListEntry != null)
		{
			GameObject focusedItemGo = GetListViewItem(_focusedIdx);
			FrDebug.Assert(focusedItemGo != null);
			if(focusedItemGo != null)
				onChangeFocusListEntry(focusedItemGo, _focusedIdx);
		}
		_inited = true;
	}

	public void AddItem()
	{
	}

	void _RebuildItemNodes(int iDrawBegin, int focusIdx)
	{
		focusIdx = (_itemCount == 0) ? -1 : Mathf.Clamp(focusIdx, 0, _itemCount - 1);

		if (_centerOnChild)
			_focusedIdx = focusIdx;

		int makeCount = Mathf.Min(_itemCount, _minShowCount);

		// focusIdx가 필요시에 draw를 시작하는 시작 노드 인덱스를 결정.
		//
		if (focusIdx > 0 && _centerOnChild != null)
		{
			int halfLineCnt = _GetMaxLines() / 2;
			iDrawBegin = Mathf.Max(0, focusIdx - (grid.maxPerLine * halfLineCnt));
			FrDebug.Assert(iDrawBegin >= 0);

			// iDrawBegin인덱스가 목록의 뒤쪽이라도 'makeCount'만큼은 보장해야 한다.
			iDrawBegin = Mathf.Min(iDrawBegin, Mathf.Max(0, _itemCount - makeCount));
			// multi컬럼일 시, 해당라인의 첫 인덱스임을 보장
			iDrawBegin -= iDrawBegin % grid.maxPerLine;
			//FrDebug.Log("iDrawBegin:" + iDrawBegin.ToString());
		}

		ListNode prevItem = null;
		for (int i = 0; i < makeCount; i++)
		{
			ListNode item = _nodeList[i];

			bool needUpdateItem = false;
			int itemIdx = iDrawBegin + i;
			if (item.index != itemIdx)
			{
				if (iDrawBegin + i < _itemCount)
					item.SetIndex(iDrawBegin + i);
				else
					item.SetIndex(-1);

				needUpdateItem = true;
			}

			item.prev = prevItem;
			item.next = null;
			if (prevItem != null)
				prevItem.next = item;
			prevItem = item;

			if (iDrawBegin + i < _itemCount)
			{
				FrUtil.SetActive(item.target, true);
				if (needUpdateItem)
					_OnUpdateListViewItem(item.target, iDrawBegin + i);
			}
			else
			{
				FrUtil.SetActive(item.target, false);
			}
		}

		UpdateNodesPosition();
		UpdateScrollbars(false);

		if (focusIdx >= 0 && _centerOnChild != null && _centerOnChild.enabled)
		{
			GameObject focusedObj = _nodeList[focusIdx - iDrawBegin].target;
			_centerOnChild.CenterOn(focusedObj.transform);

			_needTriggerSpringPanel = true;
		}

		//if(focusIdx >= 0 && (_centerOnChild==null || !_centerOnChild.enabled))
		//{
		//	_RoughMoveToIndex(focusIdx);
		//}

		// Init시 onChangeFocusListViewItem호출이 필요한 경우
		//ListNode head = _headNode;
		//if(head != null)
		//    onChangeFocusListViewItem(head.target, head.index);
	}

	public int GetItemCount()
	{
		return _itemCount;
	}

	/// <summary>
	/// 해당 idx의 아이템이 scrollView의 bound내에 위치하도록 scroll의 위치를 조정한다.
	/// </summary>
	//public void EnsureVisible(int idx)
	//{
	//	if (_centerOnChild != null && _centerOnChild.enabled)
	//		return;
	//	if (_itemCount <= 1)
	//		return;
	//
	//	_RoughMoveToIndex(idx);
	//}

	/// <summary>
	/// 해당 targetIdx의 아이템이 scrollView의 bound내에 되도록이면 가운데 위치하도록 scroll의 위치를 '즉시' 조정한다.
	/// 
	/// </summary>
	int _ImmediateMovePosToIndexRoughly(int targetIdx, bool isOnInit = false)
	{
		// spring이 동작중이라면 이 구현과 충돌하므로 끈다.
		SpringPanel sp = GetComponent<SpringPanel>();
		if (sp != null)
			sp.enabled = false;

		// 화면Rect에 채워질 line수를 얻는다.  주의: GetMaxLines()은 화면에 표시될 라인수 + 2개이기 때문에 사용하면 안된다. 
		float fRowsInRect = _GetLinesInClipRect();
		int rowsInRect = Mathf.FloorToInt(fRowsInRect);

		bool isHorz = (grid.arrangement == UIGrid.Arrangement.Horizontal);

		// softBorderPadding기능을 사용할 때는 scroll을 추가 조정해야 하므로 
		// softness 두께값을 얻어놓는다. (clip softness를 라인단위로 normalize한 값)
		float fSoftnessLineSize = 0;
		if (mPanel.softBorderPadding && mPanel.clipping == UIDrawCall.Clipping.SoftClip)
		{
			if (grid.arrangement == UIGrid.Arrangement.Horizontal)
				fSoftnessLineSize = grid.cellWidth == 0 ? 0 : mPanel.clipSoftness.x / grid.cellWidth;
			else
				fSoftnessLineSize = grid.cellHeight == 0 ? 0 : mPanel.clipSoftness.y / grid.cellHeight;
		}

		float scrollX = 0; // scroll Offset위치
		float scrollY = 0;
		int iDrawBegin = 0; // 실제 그리게 될 첫 아이템 인덱스
		float fTopRow = 0; // 실제 그리게 될 첫 라인의 위치

		// 'centerOnChild' 사용여부에 따라 transform을 이동할 offset이 다르다.
		if (_centerOnChild != null && _centerOnChild.enabled)
		{
			int row = (targetIdx==Invalid.idx?0:targetIdx) / grid.maxPerLine;
			
			float itemSize = isHorz ? grid.cellWidth : grid.cellHeight;
			float clipRectSize = isHorz ? panel.finalClipRegion.z : panel.finalClipRegion.w;
			float scrollOffset = (float)row * itemSize - clipRectSize * 0.5f + itemSize * 0.5f;
			if (isHorz)
				scrollX = -scrollOffset;
			else
				scrollY = scrollOffset;

			iDrawBegin = (targetIdx - rowsInRect / 2 - 1) * grid.maxPerLine;
		}
		else
		{
			int maxRowPos = (_itemCount - 1) / grid.maxPerLine;
			
			// fTopRow가 가질 수 있는 최대값을 정한다(스크롤이 최대일 경우).
			float fTopRowMax = (float)maxRowPos - (fRowsInRect - 1) + fSoftnessLineSize;
			if (fTopRowMax < 0)
				fTopRowMax = 0;

			// idx의 아이템을 가운데 위치시킬 수 있는 topRowPos (가시영역의 첫 pos)를 결정한다.
			int centerRow = (targetIdx == Invalid.idx ? 0 : targetIdx) / grid.maxPerLine;
			fTopRow = (float)centerRow - (fRowsInRect - 1) / 2; // 센터Idx에서 가시범위의 절반값(센터아이템을 하나뺀)을 빼서 Top위치를 구한다

			// topRow의 최소, 최대값 적용
			fTopRow = Mathf.Clamp(fTopRow, -fSoftnessLineSize, fTopRowMax);
			
			// topRow값에 의해 스크롤 양을 결정한다.
			if (isHorz)
				scrollX = -fTopRow * grid.cellWidth;
			else
				scrollY = fTopRow * grid.cellHeight;

			if(isOnInit)
				scrollY += panel.finalClipRegion.y;

			// 아이템을 생성하기 시작하는 인덱스
			iDrawBegin = (int)fTopRow * grid.maxPerLine;
		}

		//// iDrawBegin범위 재조정. 그려지는 아이템 수에 따라 iDrawBegin값 범위가 더 줄어들 수 있다.
		int makeCount = Mathf.Min(_itemCount, _minShowCount);
		// iDrawBegin인덱스가 목록의 뒤쪽이라도 'makeCount'만큼은 보장해야 한다.
		iDrawBegin = Mathf.Clamp(iDrawBegin, 0, _itemCount - makeCount);
		// multi컬럼일 시, 해당라인의 첫 인덱스임을 보장
		iDrawBegin -= iDrawBegin % grid.maxPerLine;

		//// topRowPos가 결정됐으므로 스크롤 량을 구해 즉시 transform을 이동시킨다.
		Vector3 offset = _startPos + new Vector3(scrollX, scrollY, 0);
		//offset = mTrans.TransformDirection(offset);
		mTrans.localPosition = offset;
		// panel자체가 이동하므로 clipOffset값은 반대로 이동시켜야 한다.
		mPanel.clipOffset = -offset;
	
		UpdateScrollbars(false);
		_UpdateCurrentPosition();

		return iDrawBegin;
	}

	int _ImmediateMovePosToScrollValue(UIListViewFrameOld.ScrollValue scrollValue)
	{
		int makeCount = Mathf.Min(_itemCount, _minShowCount);

		int tailSludge = _itemCount % grid.maxPerLine;

		// 마지막라인을 꽉 채우는 경우의 아이템 수량. ceil() 동작과 유사.
		int ceiledItemCnt = (tailSludge == 0) ? _itemCount : (_itemCount - tailSludge + grid.maxPerLine);

		// iDrawBegin인덱스가 목록의 뒤쪽이라도 'makeCount'만큼은 보장해야 한다.
		int iDrawBegin = Mathf.Clamp(scrollValue.drawBegin, 0, Mathf.Max(0, ceiledItemCnt - makeCount));
		//int iDrawBegin = Mathf.Clamp(scrollValue.drawBegin, 0, Mathf.Max(0, _itemCount - makeCount));

		// multi컬럼일 시, 해당라인의 첫 인덱스임을 보장
		iDrawBegin -= iDrawBegin % grid.maxPerLine;

		Vector3 offset = new Vector3(scrollValue.scrollPos.x, scrollValue.scrollPos.y, 0);
		offset = mTrans.TransformDirection(offset);
		mTrans.localPosition = offset;
		mPanel.clipOffset = -offset;
		// soft clipping 보정
		Bounds b = bounds;
		Vector3 constraint = mPanel.CalculateConstrainOffset(b.min, b.max);
		offset += constraint;
		mTrans.localPosition = offset;
		mPanel.clipOffset = -offset;
		UpdateScrollbars(false);
		//_UpdateCurrentPosition();
		return iDrawBegin;
	}
	/// <summary>
	/// 임의의 인덱스로 포커스를 '즉시' 이동한다.
	/// centerOnChild모드인 경우, 해당 index는 정확히 중앙 위치로 이동하며 centerOnChild모드가 아닌 경우엔,
	/// 가능한 범위내에서 중앙 근처 위치로 포커스가 이동한다.
	/// 
	/// 포커스 이동후 OnChangeFocusListEntry과 OnUpdateListEntry콜백(updateListEntryOnFocusChanged이 true인 경우)이 호출된다.
	/// </summary>
	public void SetFocusIndex(int focusIdx)
	{
		if (focusIdx != -1 && focusIdx >= _itemCount)
		{
			FrDebug.Assert(false, "the 'focusIdx' must be '-1' or less than the 'itemCount'.");
			focusIdx = _itemCount - 1;
		}
		if (_inited == false)
		{
			FrDebug.Assert(false, "Not initialized yet.");
			return;
		}

		/*int iDrawBegin = */_ImmediateMovePosToIndexRoughly(focusIdx);
		
		//if (_centerOnChild == null || !_centerOnChild.enabled)
		//{
		//	//EnsureVisible(focusIdx);
		//	return;
		//}

		int oldFocusIdx = _focusedIdx;
		_focusedIdx = focusIdx;

		// 만약 이전 포커스 인덱스가 view영역에 있다면 OnUpdateListViewItem 콜백 호출 (unfocus에 대한 UI갱신용)
		if (updateListEntryOnFocusChanged && onUpdateListEntry != null && oldFocusIdx != -1)
		{
			GameObject prevFocusObj = GetListViewItem(oldFocusIdx);
			if (prevFocusObj != null)
			{
				UIListEntryOld prevItem = prevFocusObj.GetComponent<UIListEntryOld>();
				_OnUpdateListViewItem(prevItem._listNode.target, prevItem._listNode.index);
			}
		}

		// 필요없음.
		//_RebuildItemNodes(iDrawBegin, focusIdx);

		if (_focusedIdx != -1)
		{
			for (int i = 0; i < _nodeList.Count; i++)
			{
				if (_nodeList[i].index == _focusedIdx)
				{
					if (updateListEntryOnFocusChanged && onUpdateListEntry != null)
						_OnUpdateListViewItem(_nodeList[i].target, _nodeList[i].index);

					if(onChangeFocusListEntry != null)
						onChangeFocusListEntry(_nodeList[i].target, _nodeList[i].index);
					break;
				}
			}
		}
	}

	/// <summary>
	/// 현재 포커스된 인덱스를 얻는다. (포커스 기능 사용시 유효)
	/// </summary>
	public int GetFocusIndex()
	{
		if (!_centerOnChild || !_centerOnChild.enabled)
			return _focusedIdx;

		GameObject centeredObj = _centerOnChild.centeredObject;

		for (int i = 0; i < _nodeList.Count; i++)
		{
			if (_nodeList[i].target == centeredObj)
				return _nodeList[i].index;
		}
		return -1;
	}

	// 유저의 드래그 이후 'centerizing'동작 로직이 끝난 시점에 호출된다.
	void OnCenterizingFinished(GameObject centeredObject)
	{
		GameObject obj = _centerOnChild.centeredObject;
		UIListEntryOld item = obj.GetComponent<UIListEntryOld>();
		if (_focusedIdx != item._listNode.index)
		{
			// 만약 이전 포커스 인덱스가 view영역에 있다면 OnUpdateListViewItem 콜백 호출 (unfocus에 대한 UI갱신용)
			if (updateListEntryOnFocusChanged && onUpdateListEntry != null && _focusedIdx != -1)
			{
				GameObject prevFocusObj = GetListViewItem(_focusedIdx);
				if (prevFocusObj != null)
				{
					UIListEntryOld prevItem = prevFocusObj.GetComponent<UIListEntryOld>();
					_OnUpdateListViewItem(prevItem._listNode.target, prevItem._listNode.index);
				}
			}
			_focusedIdx = item._listNode.index;
			
			// 새 포커스 인덱스에 대한 콜백 호출
			if (updateListEntryOnFocusChanged && onUpdateListEntry != null)
				_OnUpdateListViewItem(item._listNode.target, item._listNode.index);
			if(onChangeFocusListEntry != null)
				onChangeFocusListEntry(item._listNode.target, item._listNode.index);
		}
		//FrDebug.Log("OnCenterizingFinished:" + item._listNode.index);
	}

	public int GetTopItemIndex()
	{
		ListNode head = _headNode;
		return (head == null) ? -1 : head.index;
	}

	/// <summary>
	/// 해당 인덱스의 GameObject를 리턴한다.
	/// 만약 관리되고 있는 인덱스 범위(화면 범위)가 아닌 경우 null을 리턴한다.
	/// </summary>
	public GameObject GetListViewItem(int idx)
	{
		if (idx < 0 || idx >= _itemCount)
			return null;
		
		int listIdx = idx - _headNode.index;
		
		if (listIdx < 0 || listIdx >= _nodeList.Count)
			return null;

		ListNode node = _nodeList[listIdx];
		return (node != null) ? node.target : null;
	}

	/// <summary>
	/// 재정의. Restrict the panel's contents to be within the panel's bounds.
	/// </summary>
	override public bool RestrictWithinBounds(bool instant)
	{
		Vector3 constraint = panel.CalculateConstrainOffset(bounds.min, bounds.max);

		if (constraint.magnitude > 0.001f)
		{
			if (!instant && dragEffect == DragEffect.MomentumAndSpring)
			{
				// Spring back into place
				SpringPanel.Begin(panel.gameObject, mTrans.localPosition + constraint, 13f).onUpdateCurrentPosition = _UpdateCurrentPosition;
			}
			else
			{
				// Jump back into place
				MoveRelative(constraint);
				mMomentum = Vector3.zero;
				mScroll = 0f;
			}
			return true;
		}
		return false;
	}

	/// <summary>
	/// Changes the drag amount of the panel to the specified 0-1 range values.
	/// (0, 0) is the top-left corner, (1, 1) is the bottom-right.
	/// </summary>
	public override void SetDragAmount(float x, float y, bool updateScrollbars)
	{
		base.SetDragAmount(x, y, updateScrollbars);

		_UpdateCurrentPosition();
	}

	/// <summary>
	/// Move the panel by the specified amount.
	/// </summary>
	public override void MoveRelative(Vector3 relative)
	{
		base.MoveRelative(relative);
		_UpdateCurrentPosition();
	}

	public void TailToHead(int loop = 1)
	{
		for(int iLoop=0; iLoop < loop; iLoop++)
		{
			int multiColumns = grid.maxPerLine;
			for (int i = 0; i < multiColumns; i++)
			{
				ListNode item = _tailNode;

				if (item == null)
					return;

				if (item == _headNode)
					return;

				if (item.prev != null)
					item.prev.next = null;

				item.next = _headNode;
				item.prev = null;

				_headNode.prev = item;

				_nodeList.RemoveAt(_nodeList.Count - 1);
				_nodeList.Insert(0, item);
			}
		}
	}

	public void HeadToTail(int loop = 1)
	{
		for(int iLoop=0; iLoop < loop; iLoop++)
		{
			int multiColumns = grid.maxPerLine;
			for (int i = 0; i < multiColumns; i++)
			{
				ListNode item = _headNode;

				if (item == null)
					return;

				if (item == _tailNode)
					return;

				item.next.prev = null;
				item.next = null;
				item.prev = _tailNode;

				_tailNode.next = item;

				_nodeList.RemoveAt(0);
				_nodeList.Insert(_nodeList.Count, item);
			}
		}
	}

	private void SetTemplate(int count)
	{
		mCalculatedBounds = true;
		mBounds = CalculateRelativeWidgetBounds3(mTrans);
		boundsForDebug = mBounds;
	}

	public void _UpdateCurrentPosition()
	{
		Vector3 currentPos = mTrans.localPosition - _startPos;

		if (grid.arrangement == UIGrid.Arrangement.Horizontal)
		{
			if (currentPos.x != _prevPos.x && _headNode != null)
			{
				float fHeadIndex = -currentPos.x / grid.cellWidth;
				_UpdateCurrentPositionInternal(fHeadIndex);
			}
		}
		else if (grid.arrangement == UIGrid.Arrangement.Vertical)
		{
			if(currentPos.y != _prevPos.y && _headNode != null)
			{
				float fHeadIndex = currentPos.y / grid.cellHeight;
				_UpdateCurrentPositionInternal(fHeadIndex);
			}
		}
		_prevPos = currentPos;
	}

	void _UpdateCurrentPositionInternal(float fHeadIndex)
	{
		int itemsPerLine = grid.maxPerLine;

		int headIndex = (int)(Mathf.FloorToInt(fHeadIndex) * itemsPerLine);
		headIndex = Mathf.Clamp(headIndex, 0, _itemCount - 1);
		headIndex = headIndex / itemsPerLine * itemsPerLine;

		int deltaLine = (headIndex - _headNode.index) / itemsPerLine;
#if DEBUG_LOG
				if (deltaLine != 0)
					Debug.Log("deltaLine: " + deltaLine);
#endif
		if (deltaLine > 0)
			HeadToTail(deltaLine);
		else if (deltaLine < 0)
			TailToHead(-deltaLine);

		if (deltaLine != 0)
		{
			SetIndexHeadtoTail(headIndex);
			int posUpdateCnt = Mathf.Abs(deltaLine) * itemsPerLine;
			if (posUpdateCnt > _nodeList.Count)
				posUpdateCnt = _nodeList.Count;
			if (deltaLine > 0)
			{
				int activatedNodes = Mathf.Min(_itemCount - headIndex, _nodeList.Count); // 현재 사용중인 (node.index != 1) 노드 수
				if (posUpdateCnt > activatedNodes)
					posUpdateCnt = activatedNodes;
				UpdateNodesPosition(activatedNodes - posUpdateCnt, posUpdateCnt);
			}
			else
				UpdateNodesPosition(0, posUpdateCnt);
		}
	}

	public void SetIndexHeadtoTail(int headIndex)
	{
		ListNode item = null;
		int index = -1;
		for (int i = 0; i < _nodeList.Count; i++)
		{
			index = i + headIndex;
			item = _nodeList[i];
			if (index >= _itemCount)
				index = -1;

			if (item.SetIndex(index))
			{
				if (index != -1)
				{
					FrUtil.SetActive(item.target, true);
					_OnUpdateListViewItem(item.target, index);
				}
				else
				{
					FrUtil.SetActive(item.target, false);
				}
			}
			else
			{
				FrUtil.SetActive(item.target, index != -1 && index < _itemCount);
			}
		}
	}

	public void SetIndexTailtoHead(int tailIndex)
	{
		ListNode item = null;
		int index = -1;
		int cnt = _nodeList.Count;
		for (int i = 0; i < cnt; i++)
		{
			index = tailIndex - i;
			if (index >= _itemCount)
				index = -1;

			item = _nodeList[cnt - i - 1];

			if (item.SetIndex(index))
			{
				if (0 <= index && index < _itemCount)
				{
					FrUtil.SetActive(item.target, true);
					_OnUpdateListViewItem(item.target, index);
				}
				else
				{
					FrUtil.SetActive(item.target, false);
				}
			}
		}
	}

	private void UpdateNodesPosition(int startPos=0, int updateCnt=0)
	{
		int multiColumns = grid.maxPerLine;

		int iEnd = (updateCnt == 0) ? _nodeList.Count : startPos + updateCnt;
		for (int i = startPos; i < iEnd; i++)
		{
			Transform t = _nodeList[i].target.transform;

			Vector3 position = Vector3.zero;
			if (grid.arrangement == UIGrid.Arrangement.Vertical)
			{
				position.x += (_nodeList[i].index % multiColumns) * grid.cellWidth;
				position.y -= (_nodeList[i].index / multiColumns) * grid.cellHeight;
			}
			else if (grid.arrangement == UIGrid.Arrangement.Horizontal)
			{
				position.x += (_nodeList[i].index / multiColumns) * grid.cellWidth;
				position.y -= (_nodeList[i].index % multiColumns) * grid.cellHeight;
			}
			t.localPosition = position;

			t.name = string.Format(@"item index:{0}", _nodeList[i].index);

		}
	}

	//public void RemoveItem(ListNode item)
	//{
	//	if (item.prev != null)
	//	{
	//		item.prev.next = item.next;
	//	}

	//	if (item.next != null)
	//	{
	//		item.next.prev = item.prev;
	//	}

	//	ListNode tmp = item.next as ListNode;
	//	int idx = item.index;
	//	int tempIdx;
	//	while (tmp != null)
	//	{
	//		tempIdx = tmp.index;
	//		tmp.index = idx;
	//		if (tmp.index < _itemCount)
	//		_OnUpdateListViewItem(tmp.target, tmp.index);

	//		idx = tempIdx;
	//		tmp = tmp.next as ListNode;

	//	}

	//	ListNode tail = _tailNode;
	//	_list.Remove(item);

	//	if (_itemCount < _minShowCount)
	//	{
	//		GameObject.DestroyImmediate(item.target);
	//	}
	//	else
	//	{
	//		if (item == tail || _tailNode.index >= _itemCount - 1)
	//		{
	//			// add head
	//			_headNode.prev = item;
	//			item.next = _headNode;
	//			item.prev = null;
	//			item.index = _headNode.index - 1;
	//			_list.Insert(0, item);
	//			_OnUpdateListViewItem(item.target, item.index);

	//			Vector3 constraint = panel.CalculateConstrainOffset(bounds.min, bounds.max);
	//			SpringPanel.Begin(panel.gameObject, mTrans.localPosition + constraint, 13f).onUpdateCurrentPosition = _UpdateCurrentPosition;
	//		}
	//		else
	//		{
	//			// add tail
	//			_tailNode.next = item;
	//			item.prev = _tailNode;
	//			item.next = null;
	//			item.index = _tailNode.index + 1;
	//			_list.Add(item);

	//			_OnUpdateListViewItem(item.target, item.index);
	//		}
	//	}

	//	_UpdatePosition();
	//}

	public void RemoveAll()
	{
		ListNode item = null;
		for (int i = 0; i < _nodeList.Count; i++)
		{
			item = _nodeList[i];
			GameObject.DestroyImmediate(item.target);
		}

		_nodeList.Clear();
	}

	public Bounds CalculateRelativeWidgetBounds3(Transform root)
	{
		if (_itemCount == 0 || grid.maxPerLine == 0)
			return new Bounds(Vector3.zero, Vector3.zero);

		Vector3 vMin = Vector3.zero;
		Vector3 vMax = Vector3.zero;

		int itemLines = _itemCount / grid.maxPerLine;
		if (_itemCount % grid.maxPerLine != 0)
			itemLines += 1;

		float length = 0;

		if (grid.arrangement == UIGrid.Arrangement.Horizontal)
		{
			length = grid.cellWidth * itemLines;
			float minLength = panel.finalClipRegion.z;
			if (mPanel.clipping == UIDrawCall.Clipping.SoftClip)
				minLength -= mPanel.clipSoftness.x * 2;
			length = Mathf.Max(length, minLength);
		}
		else
		{
			length = grid.cellHeight * itemLines;
			float minLength = panel.finalClipRegion.w;
			if (mPanel.clipping == UIDrawCall.Clipping.SoftClip)
				minLength -= mPanel.clipSoftness.y * 2;
			length = Mathf.Max(length, minLength);
		}

		if (grid.arrangement == UIGrid.Arrangement.Horizontal)
			vMax = new Vector3(length, -grid.cellHeight * grid.maxPerLine, 0);
		else
			vMax = new Vector3(grid.cellWidth * grid.maxPerLine, -length, 0);

		Vector3 gridOffset = new Vector3(-grid.cellWidth * 0.5f, +grid.cellHeight * 0.5f, 0);
		vMin += gridOffset;
		vMax += gridOffset;

		//FrDebug.Log("itemLInes:" + vMax.ToString());
		vMin = grid.transform.localToWorldMatrix.MultiplyPoint3x4(vMin);
		vMax = grid.transform.localToWorldMatrix.MultiplyPoint3x4(vMax);

		Matrix4x4 toLocal = root.worldToLocalMatrix;
		vMin = toLocal.MultiplyPoint3x4(vMin);//firstTemplate.position + new Vector3(-grid.cellWidth * 0.5f, +grid.cellHeight * 0.5f, 0));
		vMax = toLocal.MultiplyPoint3x4(vMax);

		Bounds bounds = new Bounds(vMin, Vector3.zero);
		bounds.Encapsulate(vMax);

		return bounds;
	}

	/// <summary>
	/// go의 이전 노드의 gameObject를 리턴한다.
	/// </summary>
	public GameObject GetPrevNodeObj(GameObject go)
	{
		GameObject prevNode = null;
		for (int i = 0; i < _nodeList.Count; i++)
		{
			if (_nodeList[i].target == go)
			{
				prevNode = (i == 0) ? null : _nodeList[i - 1].target;
			}
		}
		return prevNode.activeInHierarchy ? prevNode : null;
	}

	/// <summary>
	/// go의 다음 노드의 gameObject를 리턴한다.
	/// </summary>
	public GameObject GetNextNodeObj(GameObject go)
	{
		GameObject nextNode = null;
		for (int i = 0; i < _nodeList.Count; i++)
		{
			if (_nodeList[i].target == go)
			{
				nextNode = (i == _nodeList.Count - 1) ? null : _nodeList[i + 1].target;
			}
		}
		return nextNode.activeInHierarchy ? nextNode : null;
	}

	void _OnUpdateListViewItem(GameObject target, int index)
	{
#if DEBUG_LOG
		FrDebug.Log(target.name + " _OnUpdateListViewItem:" + index);
#endif
		onUpdateListEntry(target, index);
	}

	public List<ListNode> GetListNodes()
	{
		return _nodeList;
	}

	public UIListViewFrameOld.ScrollValue GetScrollValue()
	{
		UIListViewFrameOld.ScrollValue ret = new UIListViewFrameOld.ScrollValue();
		if (_headNode != null)
		{
			ret.drawBegin = _headNode.index;
			ret.scrollPos = mTrans.localPosition;
		}
		return ret;
	}

	public void OnClickListViewItem(UIListEntryOld item)
	{
		if(onClickListEntry != null)
			onClickListEntry(item.gameObject, item.itemIndex);
	}
	public void OnLongTouchListViewItem(UIListEntryOld item)
	{
		if (onLongTouchListEntry != null)
			onLongTouchListEntry(item.gameObject, item.itemIndex);
	}

	Vector3 CalculateStartPos(bool removeGridOffset)
	{
		// 초기 Offset값을 구한다. (센터정렬을 가정)
		Vector3 pos = Vector3.zero;

		if (grid.arrangement == UIGrid.Arrangement.Horizontal)
		{
			pos.x = -Mathf.CeilToInt(panel.finalClipRegion.z / 2 - grid.cellWidth / 2);
			pos.y = Mathf.CeilToInt(grid.cellHeight * (grid.maxPerLine - 1) / 2);
		}
		else
		{
			pos.x = -Mathf.CeilToInt(grid.cellWidth * (grid.maxPerLine - 1) / 2);
			pos.y = Mathf.CeilToInt(panel.finalClipRegion.w / 2 - grid.cellHeight / 2);
		}
		if (removeGridOffset)
			pos -= grid.transform.localPosition;
		return pos;
	}

	public void Refresh()
	{
		for (int i = 0; i < _nodeList.Count; i++)
		{
			ListNode item = _nodeList[i];
			if (item.index == -1)
				continue;
			_OnUpdateListViewItem(item.target, item.index);
		}
	}

	
	//public Bounds CalculateRelativeWidgetBounds2(Transform root, Transform firstTemplate, Transform lastTemplate)
	//{
	//    if (firstTemplate == null || lastTemplate == null)
	//        return new Bounds(Vector3.zero, Vector3.zero);

	//    UIWidget[] widgets1 = firstTemplate.GetComponentsInChildren<UIWidget>(true) as UIWidget[];
	//    UIWidget[] widgets2 = lastTemplate.GetComponentsInChildren<UIWidget>(true) as UIWidget[];
	//    if (widgets1.Length == 0 || widgets2.Length == 0)
	//        return new Bounds(Vector3.zero, Vector3.zero);

	//    Vector3 vMin = new Vector3(float.MaxValue, float.MaxValue, float.MaxValue);
	//    Vector3 vMax = new Vector3(float.MinValue, float.MinValue, float.MinValue);

	//    Matrix4x4 toLocal = root.worldToLocalMatrix;
	//    bool isSet = false;
	//    Vector3 v;

	//    int nMax1 = widgets1.Length;
	//    for (int i = 0; i < nMax1; ++i)
	//    {
	//        UIWidget w = widgets1[i];

	//        Vector3[] corners = w.worldCorners;

	//        for (int j = 0; j < 4; ++j)
	//        {
	//            v = toLocal.MultiplyPoint3x4(corners[j]);
	//            vMax = Vector3.Max(v, vMax);
	//            vMin = Vector3.Min(v, vMin);
	//        }
	//        isSet = true;
	//    }

	//    int nMax2 = widgets2.Length;
	//    for (int i = 0; i < nMax2; ++i)
	//    {
	//        UIWidget w = widgets2[i];

	//        Vector3[] corners = w.worldCorners;

	//        for (int j = 0; j < 4; ++j)
	//        {
	//            v = toLocal.MultiplyPoint3x4(corners[j]);
	//            vMax = Vector3.Max(v, vMax);
	//            vMin = Vector3.Min(v, vMin);
	//        }
	//        isSet = true;
	//    }

	//    if (isSet)
	//    {
	//        Bounds b = new Bounds(vMin, Vector3.zero);
	//        b.Encapsulate(vMax);
	//        return b;
	//    }

	//    return new Bounds(Vector3.zero, Vector3.zero);
	//}
#if UNITY_EDITOR

	void OnDrawGizmos()
	{
		if (NGUITools.GetActive(this) && grid != null)
		{
			Gizmos.matrix = grid.transform.localToWorldMatrix;
			Gizmos.color = new Color(0f, 1f, 1f, 0.2f);
			Vector3 size = new Vector3(grid.cellWidth, grid.cellHeight, 0.001f);
			Vector3 halfW = new Vector3(grid.cellWidth * 0.5f, 0, 0);
			Vector3 halfH = new Vector3(0, grid.cellHeight * 0.5f, 0);

			if (Application.isPlaying)
			{
				for (int i = 0; i < _nodeList.Count; i++)
				{
					Vector3 center = _nodeList[i].target.transform.localPosition;
					Gizmos.DrawWireCube(center, size);
					Gizmos.DrawLine(center - halfW - halfH, center + halfW + halfH);
					Gizmos.DrawLine(center - halfW + halfH, center + halfW - halfH);
				}
			}
			else
			{
				// 편집모드에서는 위치를 시뮬레이션 한다.

				int tooMany = 1000;
				int maxCol = _GetMaxCol();
				int maxRow = _GetMaxRow();
				bool isVertical = (grid.arrangement == UIGrid.Arrangement.Vertical);
				int linesStart = (Application.isPlaying && _headNode != null) ? (_headNode.index / grid.maxPerLine) : 0;

				int cBegin = isVertical ? 0 : linesStart;
				int rBegin = isVertical ? linesStart : 0;

				Vector3 startPos = CalculateStartPos(true);

				for (int c = cBegin; c < maxCol + cBegin; c++)
				{
					for (int r = rBegin; r < maxRow + rBegin; r++)
					{
						if (--tooMany == 0)
							return;
						Vector3 center = startPos + new Vector3(size.x * c, -size.y * r, 0);
						Gizmos.DrawWireCube(center, size);
						Gizmos.DrawLine(center - halfW - halfH, center + halfW + halfH);
						Gizmos.DrawLine(center - halfW + halfH, center + halfW - halfH);
					}
				}
			}
		}
	}
#endif
}