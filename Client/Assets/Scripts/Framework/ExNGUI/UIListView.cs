//#define DEBUG_LOG
using UnityEngine;
using System.Collections;
using System.Collections.Generic;
using System;

public delegate void OnUpdateEntryUi(GameObject target, int index);
public delegate void OnChangeFocusListEntry(GameObject target, int index, bool isFocused);
public delegate void OnClickEntryUi(GameObject target, int index);


/// <summary>
/// Node 오브젝트들을 재사용하는 ScrollView 버전.
/// 참고: http://idmanner.blog.me/70176641036
/// </summary>
[ExecuteInEditMode]
[RequireComponent(typeof(UIPanel))]
[AddComponentMenu("NGUI/Interaction/ListView")]
public class UIListView : UIScrollView
{
	public GameObject templatePrefab;
	public float _templatePrefabScale = 1;
	public bool _reuseEntryUi = false;

	// 아이템 전체 수량
	private int _itemCount;

	// Clip영역에 보여질 아이템 개수
	int _maxShowableItemCnt;

	// 'restrictWithinPanel'와 같이 bounds에 의한 제한을 사용하는 경우, 원래의 bounds영역(아이템 엔트리들에 의한 영역)에 추가값을 줘서 사이즈를 확장하고자 할때 
	public float _extraBoundsLower;
	public float _extraBoundsUpper;

	// centerOnChild기능 등에 의해 Recenter관련 코드에서 momentum에 의한 Picking지점 예측에 쓰이는 상수 팩터를 변수로 생성
	public float _recenterPickingLength = 0.01f;

	// 스크롤의 변화량 측정용
	private Vector3 _startPos = Vector3.zero;
	private Vector3 _prevPos = Vector3.zero;

	// 재사용되는 내부 ListNode목록. Clip영역에 나타내지는 아이템 수 + 1~2개가 생성된다.
	private List<UIListEntry> _nodeList = new List<UIListEntry>();

	// ListEntry가 화면에서 갱신될 필요가 있는 경우 호출되는 콜백.
	private OnUpdateEntryUi _onUpdateListEntry;

	// Focus 인덱스가 바뀌었을 때 호출된다.
	private OnChangeFocusListEntry _onChangeFocusListEntry;

	[NonSerialized]
	public OnClickEntryUi onClickListEntry;

	[NonSerialized]
	public OnClickEntryUi onLongTouchListEntry;

	// 내부 ListNode관리용.
	private UIListEntry _headNode { get { return _nodeList.Count <= 0 ? null : _nodeList[0]; } }
	private UIListEntry _tailNode { get { return _nodeList.Count <= 0 ? null : _nodeList[_nodeList.Count - 1]; } }

	private bool _needTriggerSpringPanel = false;
	private int _focusedIdx = -1;

	GameObject entryUiTempl;

	/// <summary>
	/// Maximum children per line.
	/// If the arrangement is horizontal, this denotes the number of columns.
	/// If the arrangement is vertical, this stands for the number of rows.
	/// </summary>

	public int maxPerLine = 1;

	/// <summary>
	/// The width of each of the cells.
	/// </summary>

	public float cellWidth = 200f;

	/// <summary>
	/// The height of each of the cells.
	/// </summary>

	public float cellHeight = 200f;


	public delegate void OnCenterCallback(int itemIndex);

	/// <summary>
	/// The strength of the spring.
	/// </summary>

	public float springStrength = 8f;

	/// <summary>
	/// If set to something above zero, it will be possible to move to the next page after dragging past the specified threshold.
	/// </summary>

	public float nextPageThreshold = 30f;

	/// <summary>
	/// Callback to be triggered when the centering operation completes.
	/// </summary>

	public SpringPanel.OnFinished onFinished;

	/// <summary>
	/// Callback triggered whenever the script begins centering on a new child object.
	/// </summary>

	public OnCenterCallback onCenter;

	//GameObject mCenteredObject;
	int _centeredLine = -1;

	/// <summary>
	/// Game object that the draggable panel is currently centered on.
	/// </summary>

	//public GameObject centeredObject { get { return mCenteredObject; } }

	/// <summary>
	/// Ensure that the threshold is always positive.
	/// </summary>

	void OnValidate() { nextPageThreshold = Mathf.Abs(nextPageThreshold); }

	/// <summary>
	/// Recenter the draggable list on the center-most child.
	/// </summary>

	[ContextMenu("Execute")]
	public void Recenter()
	{
		//Transform trans = transform;
		//if (trans.childCount == 0) return;
		if(_itemCount == 0)
			return;

		// Calculate the panel's center in world coordinates
		Vector3[] corners = panel.worldCorners;
		Vector3 panelCenter = (corners[2] + corners[0]) * 0.5f;

		panelCenter = CaculatePivot(panelCenter, panel.width, panel.height );
		
		// Offset this value by the momentum
		Vector3 momentum = currentMomentum * momentumAmount;
		Vector3 moveDelta = NGUIMath.SpringDampen(ref momentum, 9f, 2f);

		// momentum에 의한 pinkingPoint 예측
		Vector3 pickingPoint = panelCenter - moveDelta * _recenterPickingLength; // Magic number based on what "feels right"

		// 예측된 pickingPoint와 가장 가까운 Line번호 선택
		Vector3 localPickingPoint = panel.cachedTransform.InverseTransformPoint(pickingPoint);

		int closestLine = -1;
		
		if (movement == UIScrollView.Movement.Horizontal)
			closestLine = (int)((localPickingPoint.x / cellWidth) + 0.5f);
		else
			closestLine = (int)((-localPickingPoint.y / cellHeight) + 0.5f);

		closestLine = Mathf.Clamp(closestLine, 0, _itemCount-1);

		int newCenteredLine = closestLine;

		// If we have a touch in progress and the next page threshold set
		if (nextPageThreshold > 0f && UICamera.currentTouch != null)
		{
			// If we're still on the same object
			//if (mCenteredObject != null && mCenteredObject.transform == trans.GetChild(index))
			if (_centeredLine != -1 && closestLine == _centeredLine)
			{
				Vector3 totalDelta = UICamera.currentTouch.totalDelta;
				totalDelta = transform.rotation * totalDelta;

				float delta = 0f;

				switch (movement)
				{
					case UIScrollView.Movement.Horizontal:
						{
							delta = -totalDelta.x;
							break;
						}
					case UIScrollView.Movement.Vertical:
						{
							delta = totalDelta.y;
							break;
						}
					default:
						{
							delta = totalDelta.magnitude;
							break;
						}
				}

				if (Mathf.Abs(delta) > nextPageThreshold)
				{
					if (delta > nextPageThreshold)
					{
						// Next page
						//GameObject closestGo = GetNextNodeObj(mCenteredObject);
						//if (closestGo != null)
						//	closest = closestGo.transform;
						newCenteredLine = Mathf.Clamp(closestLine + 1, 0, _itemCount - 1);
					}
					else if (delta < -nextPageThreshold)
					{
						// Previous page
						//GameObject closestGo = GetPrevNodeObj(mCenteredObject);
						//if (closestGo != null)
						//	closest = closestGo.transform;
						newCenteredLine = Mathf.Clamp(closestLine - 1, 0, _itemCount - 1);
					}
				}

			}
		}
		CenterOn2(newCenteredLine, panelCenter);
	}

	// centeron에서 사용할 특정 pivot 설정
	private Vector3 CaculatePivot(Vector3 panelCenter, float fW , float fH)
	{
			
		if (useCenterOnChild == true)
		{
			if (movement == UIScrollView.Movement.Horizontal && 
			   ((__AlignOnChild == AlignOnChild.AlignLeft) || (__AlignOnChild == AlignOnChild.AlignRight)) )
			{
				if(__AlignOnChild == AlignOnChild.AlignLeft)
				{
					panelCenter.x = panelCenter.x + (fW - cellWidth) * 0.5f * transform.lossyScale.x;
				}

				if (__AlignOnChild == AlignOnChild.AlignRight )
				{
					panelCenter.x = panelCenter.x + (cellWidth - fW) * 0.5f * transform.lossyScale.x;
				}
			}

			if (movement == UIScrollView.Movement.Vertical &&
				((__AlignOnChild == AlignOnChild.AlignTop) || (__AlignOnChild == AlignOnChild.AlignBottom)) )
			{

				if (__AlignOnChild == AlignOnChild.AlignTop)
				{
					panelCenter.y = panelCenter.y + (cellHeight - fH) * 0.5f * transform.localScale.y;
				}

				if (__AlignOnChild == AlignOnChild.AlignBottom)
				{
				}
			}
		}
		return panelCenter;
	}

	/// <summary>
	/// Center the panel on the specified target.
	/// </summary>

//	void CenterOn(Transform target, Vector3 panelCenter)
//	{
//		if (target != null && panel != null)
//		{
//			Transform panelTrans = panel.cachedTransform;
//			mCenteredObject = target.gameObject;

//			// Figure out the difference between the chosen child and the panel's center in local coordinates
//			Vector3 cp = panelTrans.InverseTransformPoint(target.position);
//			Vector3 cc = panelTrans.InverseTransformPoint(panelCenter);
//			Vector3 localOffset = cp - cc;

//			// Offset shouldn't occur if blocked
//			if (!canMoveHorizontally) localOffset.x = 0f;
//			if (!canMoveVertically) localOffset.y = 0f;
//			localOffset.z = 0f;

//			// Spring the panel to this calculated position
//#if UNITY_EDITOR
//			if (!Application.isPlaying)
//			{
//				panelTrans.localPosition = panelTrans.localPosition - localOffset;

//				Vector4 co = panel.clipOffset;
//				co.x += localOffset.x;
//				co.y += localOffset.y;
//				panel.clipOffset = co;
//			}
//			else
//#endif
//			{
//				SpringPanel.Begin(panel.cachedGameObject,
//					panelTrans.localPosition - localOffset, springStrength).onFinished = onFinished;
//			}
//		}
//		else mCenteredObject = null;

//		// Notify the listener
//		if (onCenter != null) onCenter(mCenteredObject);
//	}

//	/// <summary>
//	/// Center the panel on the specified target.
//	/// </summary>

//	public void CenterOn(Transform target)
//	{
//		if (panel != null)
//		{
//			Vector3[] corners = panel.worldCorners;
//			Vector3 panelCenter = (corners[2] + corners[0]) * 0.5f;

//			panelCenter = CaculatePivot(panelCenter , panel.width , panel.height); 
//			CenterOn(target, panelCenter);
//		}
//	}

	public void CenterOn2(int centeredLine)
	{
		if (panel != null)
		{
			Vector3[] corners = panel.worldCorners;
			Vector3 panelCenter = (corners[2] + corners[0]) * 0.5f;

			panelCenter = CaculatePivot(panelCenter, panel.width, panel.height);
			CenterOn2(centeredLine, panelCenter);
		}
	}
	void CenterOn2(int centeredRow, Vector3 panelCenter)
	{
		if (panel != null)
		{
			Transform panelTrans = panel.cachedTransform;
			_centeredLine = centeredRow;

			// Figure out the difference between the chosen child and the panel's center in local coordinates
			Vector3 cp = Vector3.zero;
			if (movement == UIScrollView.Movement.Horizontal)
				cp.x = cellHeight * _centeredLine;
			else
				cp.y = -cellHeight * _centeredLine;
			
			Vector3 cc = panelTrans.InverseTransformPoint(panelCenter);
			Vector3 localOffset = cp - cc;

			// Offset shouldn't occur if blocked
			if (!canMoveHorizontally) localOffset.x = 0f;
			if (!canMoveVertically) localOffset.y = 0f;
			localOffset.z = 0f;

			// Spring the panel to this calculated position
#if UNITY_EDITOR
			if (!Application.isPlaying)
			{
				panelTrans.localPosition = panelTrans.localPosition - localOffset;

				Vector4 co = panel.clipOffset;
				co.x += localOffset.x;
				co.y += localOffset.y;
				panel.clipOffset = co;
			}
			else
#endif
			{
				SpringPanel.Begin(panel.cachedGameObject,
					panelTrans.localPosition - localOffset, springStrength).onFinished = onFinished;
			}
		}
		else _centeredLine = -1;

		// Notify the listener
		if (onCenter != null) onCenter(_centeredLine);
	}


	/// <summary>
	/// </summary>
	public int GetItemCount()
	{
		return _itemCount;
	}

	/// <summary>
	/// 현재 포커스된 인덱스를 얻는다. (포커스 기능 사용시 유효)
	/// </summary>
	public int GetFocusIndex()
	{
		if (!useCenterOnChild || !enabled)
			return _focusedIdx;

		return _centeredLine;
		//for (int i = 0; i < nodeList.Count; i++)
		//{
		//	if (nodeList[i].gameObject == centeredObject)
		//		return nodeList[i].index;
		//}
		//return -1;
	}

	/// <summary>
	/// </summary>
	private float GetLinesInClipRect()
	{
		switch (movement)
		{
			case UIScrollView.Movement.Horizontal:
				{
					return Mathf.Max(0.001f, panel.finalClipRegion.z / cellWidth);
				}
			case UIScrollView.Movement.Vertical:
				{
					return Mathf.Max(0.001f, panel.finalClipRegion.w / cellHeight);
				}
		}
        ExceptionUtil.Throw("Invalid call.");
        return 0;
	}

	/// <summary>
	/// </summary>
	private int GetMaxLines()
	{
		switch (movement)
		{
			case UIScrollView.Movement.Horizontal:
				{
					float fLines = panel.finalClipRegion.z / cellWidth;
					int ceil = Mathf.CeilToInt(fLines);
					return (ceil == Mathf.FloorToInt(fLines)) ? ceil + 2 : ceil + 1;
				}
			case UIScrollView.Movement.Vertical:
				{
					float fLines = panel.finalClipRegion.w / cellHeight;
					int ceil = Mathf.CeilToInt(fLines);
					return (ceil == Mathf.FloorToInt(fLines)) ? ceil + 2 : ceil + 1;
				}
		}

        ExceptionUtil.Throw("Invalid call.");
        return 0;
	}

	/// <summary>
	/// </summary>
	private int GetMaxCol()
	{
		switch (movement)
		{
			case UIScrollView.Movement.Horizontal:
				{
					float fLines = panel.finalClipRegion.z / cellWidth;
					int ceil = Mathf.CeilToInt(fLines);
					return (ceil == Mathf.FloorToInt(fLines)) ? ceil + 2 : ceil + 1;
				}
			case UIScrollView.Movement.Vertical:
				return maxPerLine;
		}

        ExceptionUtil.Throw("Invalid call.");
        return 0;
	}

	/// <summary>
	/// </summary>
	private int GetMaxRow()
	{
		switch (movement)
		{
			case UIScrollView.Movement.Horizontal:
				return maxPerLine;
			case UIScrollView.Movement.Vertical:
				{
					float fLines = panel.finalClipRegion.w / cellHeight;
					int ceil = Mathf.CeilToInt(fLines);
					return (ceil == Mathf.FloorToInt(fLines)) ? ceil + 2 : ceil + 1;
				}
		}

        ExceptionUtil.Throw("Invalid call.");
        return 0;
	}

	/// <summary>
	/// </summary>
	public override Bounds bounds
	{
		get
		{
			if (!mCalculatedBounds)
			{
				mCalculatedBounds = true;
				//mBounds = CalculateRelativeWidgetBounds2(mTrans, _firstTemplate, _lastTemplate);
				mBounds = CalculateRelativeWidgetBounds3(mTrans);
			}
			return mBounds;
		}
	}

	bool isInitAfterStart = false;

	public bool useCenterOnChild = false;

	public enum AlignOnChild
	{
		AlignLeft,
		AlignRight,
		AlignCenter,
		AlignTop,
		AlignBottom,
	}

	public AlignOnChild __AlignOnChild = AlignOnChild.AlignCenter;

	void OnDragFinished() { if (enabled) Recenter(); }

	public void OnClick()
	{
		FrDebug.Warning("OnClick scrollview");
	}

	/// <summary>
	/// </summary>
	void Update()
	{
		if (isInitAfterStart == false)
		{
			isInitAfterStart = true;
			if (useCenterOnChild)
			{
				onDragFinished += OnDragFinished;

				if (horizontalScrollBar != null)
					horizontalScrollBar.onDragFinished += OnDragFinished;

				if (verticalScrollBar != null)
					verticalScrollBar.onDragFinished += OnDragFinished;

				onCenter = OnCenterizingFinished;
				Recenter();
			}
		}

		// 나중에 Start된 scrollbar에 의해 springPanel이 다시 disable되버리기 때문에, 필요한 경우 SpringPanel을 한번 enable시켜준다.
		if (_needTriggerSpringPanel)
		{
			_needTriggerSpringPanel = false;
			//SpringPanel sp = GetComponent<SpringPanel>();
			//sp.strength = 1000;
			//sp.enabled = true;
		}
	}

	/// <summary>
	///
	/// </summary>
	void Destory()
	{
		RemoveAll();
	}

	// ListView초기화. 재호출될 수 있다.
	// @itemCnt 총 아이템 개수
	// @onUpdateListViewItem 아이템 갱신필요 또는 포커스가 갱신될 때 호출되는 콜백
	// @onChangeFocusListViewItem 포커스가 갱신될 때 호출되는 콜백
	// @keepScrollPos true이면 이전 스크롤 위치를 위지한다. 초기화된다.
	public void Init(int itemCnt, OnUpdateEntryUi onUpdateListEntry, OnChangeFocusListEntry onChangeFocusListEntry,
		OnClickEntryUi onClickListEntry, bool keepScrollPos)
	{
		Init(itemCnt, -1, onUpdateListEntry, onChangeFocusListEntry, onClickListEntry, keepScrollPos ? GetCurrScrollPos() : float.MaxValue);
	}

	// ListView초기화. 재호출될 수 있다.
	// @itemCnt 총 아이템 개수
	// @focusIdx 포커스 인덱스 지정. 지정할 경우 해당 인덱스 아이템이 화면에 노출되는게 보장된다.
	// @onUpdateListViewItem 아이템 갱신필요 또는 포커스가 갱신될 때 호출되는 콜백
	// @onChangeFocusListViewItem 포커스가 갱신될 때 호출되는 콜백
	// @scrollPos 원하는 스크롤 위치로 초기화된다. GetScrollPos() 참고. (이 값이 있으면 focusIdx값은 무시된다)
	public void Init(int itemCnt, int focusIdx, OnUpdateEntryUi onUpdateListEntry, OnChangeFocusListEntry onChangeFocusListEntry, 
		OnClickEntryUi onClickListEntry, float scrollPos = float.MaxValue)
	{
		UIListViewFrame lvf = NGUITools.FindInParents<UIListViewFrame>(gameObject);
		if (lvf != null)
			lvf.Init();

		if (entryUiTempl == null)
			entryUiTempl = GuiUtil.CloneYFlippedIfNeeded(templatePrefab, transform.parent);

		// deactivate된 상태는 mPanel과 mTrans값이 얻어져 있지 않다.
		if (mPanel == null) mPanel = GetComponent<UIPanel>();
		mTrans = transform;

		_itemCount = itemCnt;

		if (_itemCount <= focusIdx)
			focusIdx = _itemCount - 1;
		_focusedIdx = focusIdx;

		this._onUpdateListEntry = onUpdateListEntry;
		this._onChangeFocusListEntry = onChangeFocusListEntry;
		this.onClickListEntry = onClickListEntry;

		mCalculatedBounds = true;
		mBounds = CalculateRelativeWidgetBounds3(mTrans);

		if (!_reuseEntryUi)
			RemoveAll();

		mTrans.localPosition = Vector3.zero;
		panel.clipOffset = Vector3.zero;

		//화면에 보여질 개수
		_maxShowableItemCnt = GetMaxCol() * GetMaxRow();

		int makeCount = Mathf.Min(_itemCount, _maxShowableItemCnt);

		if (_reuseEntryUi)
		{
			// 기존 node수보다 새 node수가 적으면 그만큼 node를 삭제한다.
			if (_nodeList.Count > makeCount)
			{
				int diff = _nodeList.Count - makeCount;
				for (int i = 0; i < diff; i++)
				{
					NGUITools.Destroy(_nodeList[makeCount].gameObject);
					_nodeList.RemoveAt(makeCount);
				}
			}

			// 기존 node들도 update가 될 수 있도록 유도
			for (int i = 0; i < _nodeList.Count; i++)
			{
				_nodeList[i].index = Invalid.idx;
			}
		}

		// 기존node수보다 새 node수가 많으면 그만큼 node를 생성한다.
		for (int i = _nodeList.Count; i < makeCount; i++)
		{
			GameObject obj = FrUtil.AddChild(gameObject, entryUiTempl);
			if (obj == null)
				continue;

			if (_templatePrefabScale != 1)
			{
				Vector3 newScale = obj.transform.localScale;
				newScale.x *= _templatePrefabScale;
				newScale.y *= _templatePrefabScale;
				obj.transform.localScale = newScale;
			}

			obj.SetActive(true);
			
			if (obj.GetComponent<UIDragScrollView>() == null)
				obj.AddComponent<UIDragScrollView>().scrollView = this;

			UIListEntry item = obj.GetComponent<UIListEntry>();
			if (item == null)
				item = obj.AddComponent<UIListEntry>();

			item.scrollView = this;
			item.index = Invalid.idx;
			_nodeList.Add(item);
		}

		_startPos = CalculateStartPos();
		
		int iDrawBegin = 0;
		//iDrawBegin = MovePosToIndexRoughly(focusIdx, true);

		if (scrollPos == float.MaxValue)
		{
			iDrawBegin = MovePosToIndexRoughly(focusIdx, true);
		}
		else
		{
			iDrawBegin = _ImmediateMovePosToScrollPos(scrollPos, true);

		}

		RebuildItemNodes(iDrawBegin, focusIdx);

		GameObject focusedEntry = GetListEntry(_focusedIdx);
		if (focusedEntry != null)
		{
			if (onChangeFocusListEntry != null)
				onChangeFocusListEntry(focusedEntry, _focusedIdx, true);
		}

		//if (movement == UIScrollView.Movement.Horizontal)
		//{
		//	//startPos = mTrans.localPosition;
		//	startPos.x = -Mathf.CeilToInt(panel.finalClipRegion.z / 2 - (cellWidth * maxPerLine) / 2);
		//	//savePos = mTrans.localPosition;
		//}
		//else
		//{
		//	//startPos = mTrans.localPosition;
		//	startPos.y = Mathf.CeilToInt(panel.finalClipRegion.w / 2 - ( cellHeight * maxPerLine ) / 2);
		//	//savePos = mTrans.localPosition;
		//}
	}

	/// <summary>
	/// </summary>
	void RebuildItemNodes(int iDrawBegin, int focusIdx)
	{
		focusIdx = (_itemCount == 0) ? -1 : Mathf.Clamp(focusIdx, 0, _itemCount - 1);

		if (useCenterOnChild)
			_focusedIdx = focusIdx;

		int makeCount = Mathf.Min(_itemCount, _maxShowableItemCnt);

		// focusIdx가 필요시에 draw를 시작하는 시작 노드 인덱스를 결정.
		if (focusIdx > 0 && useCenterOnChild)
		{
			int halfLineCnt = GetMaxLines() / 2;
			iDrawBegin = Mathf.Max(0, focusIdx - (maxPerLine * halfLineCnt));
			//--UUnitAssert.True(iDrawBegin >= 0, "iDrawBegin >= 0");

			// iDrawBegin인덱스가 목록의 뒤쪽이라도 'makeCount'만큼은 보장해야 한다.
			iDrawBegin = Mathf.Min(iDrawBegin, Mathf.Max(0, _GetLineCeiledCnt(_itemCount) - makeCount));
			// multi컬럼일 시, 해당라인의 첫 인덱스임을 보장
			iDrawBegin -= iDrawBegin % maxPerLine;
			//FrDebug.Log("iDrawBegin:" + iDrawBegin.ToString());
		}

		for (int i = 0; i < makeCount; i++)
		{
			UIListEntry item = _nodeList[i];

			bool needUpdateItem = false;
			int itemIdx = iDrawBegin + i;
			if (item.index != itemIdx && itemIdx < _itemCount)
			{
				item.index = itemIdx;
				needUpdateItem = true;
			}

			if (needUpdateItem)
				_onUpdateListEntry(item.gameObject, itemIdx);
		}

		UpdateNodesPosition();
		UpdateScrollbars(false);

		if (focusIdx >= 0 && useCenterOnChild && enabled)
		{
			//GameObject focusedObj = nodeList[focusIdx - iDrawBegin].gameObject;
			CenterOn2(focusIdx);
			_needTriggerSpringPanel = true;
		}
	}

	/// <summary>
	/// 해당 idx의 아이템이 scrollView의 bound내에 되도록이면 가운데 위치하도록 scroll의 위치를 '즉시' 조정한다.

	/// <summary>
	/// 해당 targetIdx의 아이템이 scrollView의 bound내에 되도록이면 가운데 위치하도록 scroll의 위치를 '즉시' 조정한다.
	/// 
	/// </summary>
	int MovePosToIndexRoughly(int targetIdx, bool isOnInit = false)
	{
		// spring이 동작중이라면 이 구현과 충돌하므로 끈다.
		SpringPanel sp = GetComponent<SpringPanel>();
		if (sp != null)
			sp.enabled = false;

		// 화면Rect에 채워질 line수를 얻는다.  주의: GetMaxLines()은 화면에 표시될 라인수 + 2개이기 때문에 사용하면 안된다. 
		float fRowsInRect = GetLinesInClipRect();
		int rowsInRect = Mathf.FloorToInt(fRowsInRect);

		bool isHorz = (movement == UIScrollView.Movement.Horizontal);

		// softBorderPadding기능을 사용할 때는 scroll을 추가 조정해야 하므로 
		// softness 두께값을 얻어놓는다. (clip softness를 라인단위로 normalize한 값)
		float fSoftnessLineSize = 0;
		if (mPanel.softBorderPadding && mPanel.clipping == UIDrawCall.Clipping.SoftClip)
		{
			if (isHorz)
				fSoftnessLineSize = cellWidth == 0 ? 0 : mPanel.clipSoftness.x / cellWidth;
			else
				fSoftnessLineSize = cellHeight == 0 ? 0 : mPanel.clipSoftness.y / cellHeight;
		}

		float scrollX = 0; // scroll Offset위치
		float scrollY = 0;
		int iDrawBegin = 0; // 실제 그리게 될 첫 아이템 인덱스
		float fTopRow = 0; // 실제 그리게 될 첫 라인의 위치

		// 'centerOnChild' 사용여부에 따라 transform을 이동할 offset이 다르다.
		if (useCenterOnChild)
		{
			int row = (targetIdx == Invalid.idx ? 0 : targetIdx) / maxPerLine;

			float itemSize = isHorz ? cellWidth : cellHeight;
			float clipRectSize = isHorz ? panel.finalClipRegion.z : panel.finalClipRegion.w;
			float scrollOffset = (float)row * itemSize - clipRectSize * 0.5f + itemSize * 0.5f;
			if (isHorz)
				scrollX = -scrollOffset;
			else
				scrollY = scrollOffset;

			iDrawBegin = (targetIdx - rowsInRect / 2 - 1) * maxPerLine;
		}
		else
		{
			int maxRowPos = (_itemCount - 1) / maxPerLine;

			// fTopRow가 가질 수 있는 최대값을 정한다(스크롤이 최대일 경우).
			float fTopRowMax = (float)maxRowPos - (fRowsInRect - 1) + fSoftnessLineSize;
			if (fTopRowMax < 0)
				fTopRowMax = 0;

			// idx의 아이템을 가운데 위치시킬 수 있는 topRowPos (가시영역의 첫 pos)를 결정한다.
			int centerRow = (targetIdx == Invalid.idx ? 0 : targetIdx) / maxPerLine;
			fTopRow = (float)centerRow - (fRowsInRect - 1) / 2; // 센터Idx에서 가시범위의 절반값(센터아이템을 하나뺀)을 빼서 Top위치를 구한다

			//// topRow는 topRowMax를 넘어설 수 없다.
			//int maxVisibleLines = (int)Mathf.Ceil(fRowsInRect);
			//if (_itemCount >= maxVisibleLines)
			//	if (fTopRow > fTopRowMax)
			//		fTopRow = fTopRowMax;

			// topRow의 최소, 최대값 적용
			fTopRow = Mathf.Clamp(fTopRow, -fSoftnessLineSize, fTopRowMax);

			// topRow값에 의해 스크롤 양을 결정한다.
			if (isHorz)
				scrollX = -fTopRow * cellWidth;
			else
				scrollY = fTopRow * cellHeight;

			if (isOnInit)
				scrollY += panel.finalClipRegion.y;

			// 아이템을 생성하기 시작하는 인덱스
			iDrawBegin = (int)fTopRow * maxPerLine;
		}

		//// iDrawBegin범위 재조정. 그려지는 아이템 수에 따라 iDrawBegin값 범위가 더 줄어들 수 있다.
		int makeCount = Mathf.Min(_itemCount, _maxShowableItemCnt);
		// iDrawBegin인덱스가 목록의 뒤쪽이라도 'makeCount'만큼은 보장해야 한다.
		iDrawBegin = Mathf.Clamp(iDrawBegin, 0, _GetLineCeiledCnt(_itemCount) - makeCount);
		// multi컬럼일 시, 해당라인의 첫 인덱스임을 보장
		iDrawBegin -= iDrawBegin % maxPerLine;

		//// topRowPos가 결정됐으므로 스크롤 량을 구해 즉시 transform을 이동시킨다.
		Vector3 offset = _startPos + new Vector3(scrollX, scrollY, 0);
		//offset = mTrans.TransformDirection(offset);

		mTrans.localPosition = offset;
		// panel자체가 이동하므로 clipOffset값은 반대로 이동시켜야 한다.
		mPanel.clipOffset = -offset;

		UpdateScrollbars(false);
		UpdateCurrentPosition();

		return iDrawBegin;
	}


	int _ImmediateMovePosToScrollPos(float scrollPos, bool isOnInit = false)
	{
		// spring이 동작중이라면 이 구현과 충돌하므로 끈다.
		SpringPanel sp = GetComponent<SpringPanel>();
		if (sp != null)
			sp.enabled = false;

		// 화면Rect에 채워질 line수를 얻는다.  주의: GetMaxLines()은 화면에 표시될 라인수 + 2개이기 때문에 사용하면 안된다. 
		float fRowsInRect = GetLinesInClipRect();
		//--int rowsInRect = Mathf.FloorToInt(fRowsInRect);

		bool isHorz = (movement == UIScrollView.Movement.Horizontal);

		// softBorderPadding기능을 사용할 때는 scroll을 추가 조정해야 하므로 
		// softness 두께값을 얻어놓는다. (clip softness를 라인단위로 normalize한 값)
		float fSoftnessLineSize = 0;
		if (mPanel.softBorderPadding && mPanel.clipping == UIDrawCall.Clipping.SoftClip)
		{
			if (isHorz)
				fSoftnessLineSize = cellWidth == 0 ? 0 : mPanel.clipSoftness.x / cellWidth;
			else
				fSoftnessLineSize = cellHeight == 0 ? 0 : mPanel.clipSoftness.y / cellHeight;
		}

		float scrollX = 0; // scroll Offset위치
		float scrollY = 0;
		int iDrawBegin = 0; // 실제 그리게 될 첫 아이템 인덱스
		float fTopRow = 0; // 실제 그리게 될 첫 라인의 위치

		//// 'centerOnChild' 사용여부에 따라 transform을 이동할 offset이 다르다.
		//if (useCenterOnChild)
		//{
		//	int row = (targetIdx == Invalid.idx ? 0 : targetIdx) / maxPerLine;

		//	float itemSize = isHorz ? cellWidth : cellHeight;
		//	float clipRectSize = isHorz ? panel.finalClipRegion.z : panel.finalClipRegion.w;
		//	float scrollOffset = (float)row * itemSize - clipRectSize * 0.5f + itemSize * 0.5f;
		//	if (isHorz)
		//		scrollX = -scrollOffset;
		//	else
		//		scrollY = scrollOffset;

		//	iDrawBegin = (targetIdx - rowsInRect / 2 - 1) * maxPerLine;
		//}
		//else
		{
			int maxRowPos = (_itemCount - 1) / maxPerLine;

			// fTopRow가 가질 수 있는 최대값을 정한다(스크롤이 최대일 경우).
			float fTopRowMax = (float)maxRowPos - (fRowsInRect - 1) + fSoftnessLineSize;
			if (fTopRowMax < 0)
				fTopRowMax = 0;

			if (GetComponent<UICenterOnChild>() != null)
			{
				Vector4 clip = mPanel.finalClipRegion;
				float halfViewSize = (isHorz ? clip.z : clip.w) * 0.5f;
				fTopRowMax += halfViewSize - (isHorz ? cellWidth : cellHeight) * 0.5f;
			}

			// 'scrollPos'이 주어진 경우의 fTopRow를 결정한다.
			float scrollPosNorm = scrollPos / (isHorz ? cellWidth : cellHeight); // cell사이즈로 normalize
			fTopRow = scrollPosNorm;

			// topRow의 최소, 최대값 적용
			fTopRow = Mathf.Clamp(fTopRow, -fSoftnessLineSize, fTopRowMax);

			// topRow값에 의해 스크롤 양을 결정한다.
			if (isHorz)
				scrollX = -fTopRow * cellWidth;
			else
				scrollY = fTopRow * cellHeight;

			if (isOnInit)
				//scrollY += panel.finalClipRegion.y;

			// 아이템을 생성하기 시작하는 인덱스
			iDrawBegin = (int)fTopRow * maxPerLine;
		}

		//// iDrawBegin범위 재조정. 그려지는 아이템 수에 따라 iDrawBegin값 범위가 더 줄어들 수 있다.
		int makeCount = Mathf.Min(_itemCount, _maxShowableItemCnt);

		// iDrawBegin인덱스가 목록의 뒤쪽이라도 'makeCount'만큼은 보장해야 한다.
		iDrawBegin = Mathf.Clamp(iDrawBegin, 0, _GetLineCeiledCnt(_itemCount) - makeCount);
		
		// multi컬럼일 시, 해당라인의 첫 인덱스임을 보장
		iDrawBegin -= iDrawBegin % maxPerLine;

		//// topRowPos가 결정됐으므로 스크롤 량을 구해 즉시 transform을 이동시킨다.
		Vector3 offset = _startPos + new Vector3(scrollX, scrollY, 0);
		//offset = mTrans.TransformDirection(offset);

		mTrans.localPosition = offset;
		// panel자체가 이동하므로 clipOffset값은 반대로 이동시켜야 한다.
		mPanel.clipOffset = -offset;

		UpdateScrollbars(false);
		UpdateCurrentPosition();

		return iDrawBegin;
	}

	/// <summary>
	/// 임의의 인덱스로 포커스를 '즉시' 이동한다.
	/// centerOnChild모드인 경우, 해당 index는 정확히 중앙 위치로 이동하며 centerOnChild모드가 아닌 경우엔,
	/// 가능한 범위내에서 중앙 근처 위치로 포커스가 이동한다.
	///
	/// 포커스 이동후 OnChangeFocusListViewItem과 OnUpdateListViewItem콜백(updateListViewItemOnFocusChanged이 true인 경우)이 호출된다.
	/// </summary>
	public void SetFocusIndex(int focusIdx)
	{
		if (focusIdx != -1 && focusIdx >= _itemCount)
		{
			Log.w("the 'focusIdx' must be '-1' or less than the 'itemCount'.");
			focusIdx = _itemCount - 1;
		}

		MovePosToIndexRoughly(focusIdx);

		// 만약 이전 포커스 인덱스가 view영역에 있다면 OnChangeFocusListEntry 콜백 호출 (unfocus에 대한 UI갱신용)
		GameObject prevFocusObj = GetListEntry(_focusedIdx);
		if (prevFocusObj != null)
		{
			if (_onChangeFocusListEntry != null)
				_onChangeFocusListEntry(prevFocusObj, _focusedIdx, false);
		}

		_focusedIdx = focusIdx;
		if (_focusedIdx != -1)
		{
			for (int i = 0; i < _nodeList.Count; i++)
			{
				if (_nodeList[i].index == _focusedIdx)
				{
					if (_onChangeFocusListEntry != null)
						_onChangeFocusListEntry(_nodeList[i].gameObject, _nodeList[i].index, true);
					break;
				}
			}
		}
	}

	/// <summary>
	/// 유저의 드래그 이후 'centerizing'동작 로직이 끝난 시점에 호출된다.
	/// </summary>
	void OnCenterizingFinished(int itemIndex)
	{
		if (!Application.isPlaying)
			return;

		if (itemIndex == -1)
			return;

		GameObject go = GetListEntry(itemIndex);
		if (go == null)
			return;
		UIListEntry item = go.GetComponent<UIListEntry>();
		if (_focusedIdx != item.index)
		{
			// 만약 이전 포커스 인덱스가 view영역에 있다면 OnUpdateListViewItem 콜백 호출 (unfocus에 대한 UI갱신용)
			if (_onUpdateListEntry != null && _focusedIdx != -1)
			{
				GameObject prevFocusObj = GetListEntry(_focusedIdx);
				if (prevFocusObj != null)
				{
					if (_onUpdateListEntry != null)
						_onUpdateListEntry(prevFocusObj, _focusedIdx);
				}
			}
			_focusedIdx = item.index;

			// 새 포커스 인덱스에 대한 콜백 호출
			if (_onUpdateListEntry != null)
				_onUpdateListEntry(item.gameObject, item.index);
			if (_onChangeFocusListEntry != null)
				_onChangeFocusListEntry(item.gameObject, item.index, true);
		}
	}

	/// <summary>
	/// </summary>
	public int getTopItemIndex()
	{
		UIListEntry head = _headNode;
		return (head == null) ? -1 : head.index;
	}

	/// <summary>
	/// 해당 인덱스의 GameObject를 리턴한다.
	/// 만약 관리되고 있는 인덱스 범위(화면 범위)가 아닌 경우 null을 리턴한다.
	/// </summary>
	public GameObject GetListEntry(int idx)
	{
		if (idx < 0)
			return null;
		foreach (var n in _nodeList)
		{
			if (n.index == idx)
				return n.gameObject;
		}
		return null;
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
				SpringPanel.Begin(panel.gameObject, mTrans.localPosition + constraint, 13f).onUpdateCurrentPosition = UpdateCurrentPosition;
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
		UpdateCurrentPosition();
	}

	/// <summary>
	/// Move the panel by the specified amount.
	/// </summary>
	public override void MoveRelative(Vector3 relative)
	{
		base.MoveRelative(relative);
		UpdateCurrentPosition();
	}

	/// <summary>
	/// </summary>
	public void TailToHead(int loop = 1)
	{
		if (_nodeList.Count <= 1)
			return;

		int multiColumns = maxPerLine;
		for (int iLoop = 0; iLoop < loop; iLoop++)
		{
			for (int i = 0; i < multiColumns; i++)
			{
				UIListEntry item = _tailNode;
				_nodeList.RemoveAt(_nodeList.Count - 1);
				_nodeList.Insert(0, item);
			}
		}
	}

	/// <summary>
	/// </summary>
	public void HeadToTail(int loop = 1)
	{
		if (_nodeList.Count <= 1)
			return;

		int multiColumns = maxPerLine;
		for (int iLoop = 0; iLoop < loop; iLoop++)
		{
			for (int i = 0; i < multiColumns; i++)
			{
				UIListEntry item = _headNode;
				_nodeList.RemoveAt(0);
				_nodeList.Insert(_nodeList.Count, item);
			}
		}
	}

	/// <summary>
	/// </summary>
	public void UpdateCurrentPosition()
	{
		Vector3 currentPos = mTrans.localPosition - _startPos;

		if (movement == UIScrollView.Movement.Horizontal)
		{
			if (currentPos.x != _prevPos.x && _headNode != null)
			{
				float fHeadIndex = -currentPos.x / cellWidth;
				_UpdateCurrentPositionInternal(fHeadIndex);
			}
		}
		else if (movement == UIScrollView.Movement.Vertical)
		{
			if (currentPos.y != _prevPos.y && _headNode != null)
			{
				float fHeadIndex = currentPos.y / cellHeight;
				_UpdateCurrentPositionInternal(fHeadIndex);
			}
		}
		_prevPos = currentPos;

		//Vector3 cp = mTrans.localPosition - _startPos;

		//if (movement == UIScrollView.Movement.Horizontal)
		//{
		//	int headIndex = Mathf.FloorToInt(-cp.x / cellWidth) * maxPerLine;
		//	headIndex = Mathf.Clamp(headIndex, 0, _itemCount - 1);

		//	bool isScrollRight = cp.x > _prevPos.x;
		//	if (isScrollRight) // 역방향 스크롤
		//	{
		//		if (_headNode != null && _headNode.index != headIndex && headIndex <= _itemCount - _nodeList.Count)
		//		{
		//			TailToHead();
		//			SetIndexHeadToTail(headIndex);
		//			UpdateNodesPosition();
		//		}
		//	}
		//	else // 순방향 스크롤
		//	{
		//		int tailIndex = headIndex + _nodeList.Count - 1;
		//		tailIndex = Mathf.Clamp(tailIndex, 0, _itemCount - 1);

		//		if (_tailNode != null && _tailNode.index != tailIndex && tailIndex >= _nodeList.Count)
		//		{
		//			HeadToTail();
		//			SetIndexTailToHead(tailIndex);
		//			UpdateNodesPosition();
		//		}
		//	}
		//}
		//else if (movement == UIScrollView.Movement.Vertical)
		//{
		//	int headIndex = Mathf.FloorToInt(cp.y / cellHeight) * maxPerLine;
		//	headIndex = Mathf.Clamp(headIndex, 0, _itemCount - 1);

		//	bool isScrollUp = cp.y < _prevPos.y;
		//	if (isScrollUp) // 역방향 스크롤
		//	{
		//		if (_headNode != null && _headNode.index != headIndex && headIndex <= _itemCount - _nodeList.Count)
		//		{
		//			TailToHead();
		//			SetIndexHeadToTail(headIndex);
		//			UpdateNodesPosition();
		//		}
		//	}
		//	else // 순방향 스크롤
		//	{
		//		int tailIndex = headIndex + _nodeList.Count - 1;
		//		tailIndex = Mathf.Clamp(tailIndex, 0, _itemCount - 1);

		//		if (_tailNode != null && _tailNode.index != tailIndex && tailIndex >= _nodeList.Count)
		//		{
		//			HeadToTail();
		//			SetIndexTailToHead(tailIndex);
		//			UpdateNodesPosition();
		//		}
		//	}
		//}
		//_prevPos = cp;
	}

	void _UpdateCurrentPositionInternal(float fHeadIndex)
	{
		int itemsPerLine = maxPerLine;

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
			SetIndexHeadToTail(headIndex);
			int posUpdateCnt = Mathf.Abs(deltaLine) * itemsPerLine;
			if (posUpdateCnt > _nodeList.Count)
				posUpdateCnt = _nodeList.Count;
			if (deltaLine > 0)
			{
				int activatedNodes = Mathf.Min(_itemCount - headIndex, _nodeList.Count); // 현재 사용중인 (node.index != 1) 노드 수
				if(posUpdateCnt > activatedNodes)
					posUpdateCnt = activatedNodes;
				UpdateNodesPosition(activatedNodes - posUpdateCnt, posUpdateCnt);
			}
			else
				UpdateNodesPosition(0, posUpdateCnt);
		}
	}

	/// <summary>
	/// </summary>
	public void SetIndexHeadToTail(int headIndex)
	{
		UIListEntry item = null;
		int index = -1;
		for (int i = 0; i < _nodeList.Count; i++)
		{
			index = i + headIndex;
			item = _nodeList[i];
			if (index >= _itemCount)
				index = -1;

			bool equal = (item.index == index) ? true : false;
			item.index = index;
			if(!equal)
				item.name = string.Format(@"item index:{0}", index);

			if (equal == false && index != -1)
				_onUpdateListEntry(item.gameObject, index);
		}
	}

	/// <summary>
	/// </summary>
	public void SetIndexTailToHead(int tailIndex)
	{
		UIListEntry item = null;
		int index = -1;
		for (int i = 0; i < _nodeList.Count; i++)
		{
			index = tailIndex - i;
			if (index >= _itemCount)
				index = -1;

			item = _nodeList[_nodeList.Count - i - 1];
			bool equal = (item.index == index) ? true : false;
			item.index = index;
			if (!equal)
				item.name = string.Format(@"item index:{0}", index);

			if (equal == false && index != -1)
				_onUpdateListEntry(item.gameObject, index);
		}
	}

	/// <summary>
	/// </summary>
	private void UpdateNodesPosition(int startPos = 0, int updateCnt = 0)
	{
		int iEnd = (updateCnt == 0) ? _nodeList.Count : startPos + updateCnt;
		for (int i = startPos; i < iEnd; i++)
		{
			Transform t = _nodeList[i].gameObject.transform;

			Vector3 position = Vector3.zero;
			if (movement == UIScrollView.Movement.Vertical)
			{
				position.x += (_nodeList[i].index % maxPerLine) * cellWidth;
				position.y -= (_nodeList[i].index / maxPerLine) * cellHeight;
			}
			else if (movement == UIScrollView.Movement.Horizontal)
			{
				position.x += (_nodeList[i].index / maxPerLine) * cellWidth;
				position.y -= (_nodeList[i].index % maxPerLine) * cellHeight;
			}
			t.localPosition = position;

			t.name = string.Format(@"item index:{0}", _nodeList[i].index);

		}
	}

	/// <summary>
	/// </summary>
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
	//		onUpdateListEntry(tmp.target, tmp.index, false);

	//		idx = tempIdx;
	//		tmp = tmp.next as ListNode;
	//	}

	//	ListNode tail = _tailNode;
	//	nodeList.Remove(item);

	//	if (itemCount < minShowCount)
	//	{
	//		GameObject.DestroyImmediate(item.target);
	//	}
	//	else
	//	{
	//		if (item == tail || _tailNode.index >= itemCount - 1)
	//		{
	//			// add head
	//			_headNode.prev = item;
	//			item.next = _headNode;
	//			item.prev = null;
	//			item.index = _headNode.index - 1;
	//			nodeList.Insert(0, item);
	//			onUpdateListEntry(item.target, item.index, false);

	//			Vector3 constraint = panel.CalculateConstrainOffset(bounds.min, bounds.max);
	//			SpringPanel.Begin( panel.gameObject, mTrans.localPosition + constraint, 13f ).onUpdateCurrentPosition = updateCurrentPosition;
	//		}
	//		else
	//		{
	//			// add tail
	//			_tailNode.next = item;
	//			item.prev = _tailNode;
	//			item.next = null;
	//			item.index = _tailNode.index + 1;
	//			nodeList.Add(item);

	//			onUpdateListEntry(item.target, item.index, false);
	//		}
	//	}

	//	updateNodesPosition();
	//}

	/// <summary>
	/// </summary>
	public void RemoveAll()
	{
		foreach (var n in _nodeList)
		{
			NGUITools.Destroy(n.gameObject);
		}
		_nodeList.Clear();
	}

	/// <summary>
	/// ListView에 새로운 항목을 하나 추가한다.
	/// 이 ListView는 실제 데이터를 onUpdateListEntry를 통해서 가져오며 자체적으로 가지고 있지 않기 때문에
	/// 별도의 list data의 관리는 이 클래스를 사용하는 객체가 처리해야 한다. 여기서는 단지
	/// entry의 count를 하나 증가시키고 표시영역을 새로 계산하고 가장 마지막으로 이동해서 표시한다.
	/// </summary>
	public void AddNextEntry(bool scrollToMax)
	{
		_itemCount++;
		mCalculatedBounds = false;

		// 아이템수가 클립 영역에 표현수보다 적으면 'scrollToMax'옵션이라도 스크롤 할 필요가 없다.
		if (_itemCount <= _maxShowableItemCnt)
		{
			Init(_itemCount, 0, _onUpdateListEntry, _onChangeFocusListEntry, onClickListEntry);

			// 단, 채워진 아이템이 클립 영역에 걸쳐있는 경우 스크롤이 필요하다
			if (scrollToMax)
			{
				int minShadowableCnt = _maxShowableItemCnt - maxPerLine; // 클립 영역 안쪽이라는게 보장되는 갯수 (걸쳐있을 수 있는 라인을 제외)
				if(_itemCount > minShadowableCnt)
					SetFocusIndex(_itemCount - 1);
			}
		}
		// 아이템수가 클립 영역에 보이는 갯수를 넘어가면 새로 초기화할 필요없이 포커스만 마지막 아이템으로 지정한다
		// (이때 마지막 아이템 UI의 갱신이 호출된다)
		else
		{
			if(scrollToMax)
				SetFocusIndex(_itemCount - 1);
		}
	}

	public void AddPrevEntry(int count)
	{
		_itemCount += count;
		mCalculatedBounds = false;

		// 현재의 스크롤 영역을 유지하며 재초기화한다. (이를 위해 스크롤 값을 cell사이즈 x count만큼 증가시킨다)
		float currScrollPos = GetCurrScrollPos();
		currScrollPos += (canMoveHorizontally ? cellWidth : cellHeight) * count;
		Init(_itemCount, 0, _onUpdateListEntry, _onChangeFocusListEntry, onClickListEntry, currScrollPos);
	}

	/// <summary>
	/// ListView에 항목을 하나 제거한다.
	/// 이 ListView는 실제 데이터를 onUpdateListEntry를 통해서 가져오며 자체적으로 가지고 있지 않기 때문에
	/// 별도의 list data의 관리는 이 클래스를 사용하는 객체가 처리해야 한다. 여기서는 단지
	/// entry의 count를 하나 감소시키고 표시영역을 새로 계산하고 화면을 refresh한다.
	/// </summary>
	public void RemoveEntry()
	{
		_itemCount--;
		mCalculatedBounds = false;
		Refresh();
	}

	public T[] GetVisibleEntries<T>() where T : Component
	{
		List<T> entries = new List<T>();
		for (int i = 0; i < _nodeList.Count; i++)
		{
			UIListEntry item = _nodeList[i];
			if (item.index != Invalid.idx)
			{
				T entry = item.GetComponent<T>();
				if (entry != null)
					entries.Add(entry);
			}
		}
		return entries.ToArray();
	}

	// 현재 노출되어 있는 EntryUi들에 대해 _onUpdateListEntry를 호출하여 갱신시킨다.
	// 주의 - ListView를 재초기화하는 것이 아님.
	public void Refresh()
	{
		//int focusIdx = focusedIdx;
		//focusIdx = (itemCount == 0) ? -1 : Mathf.Clamp(focusIdx, 0, itemCount - 1);

		//if (useCenterOnChild)
		//	focusedIdx = focusIdx;

		//int iDrawBegin = 0;
		//int makeCount = Mathf.Min(itemCount, minShowCount);

		//// focusIdx가 필요시에 draw를 시작하는 시작 노드 인덱스를 결정.
		//if (focusIdx > 0 && useCenterOnChild)
		//{
		//	int halfLineCnt = GetMaxLines() / 2;
		//	iDrawBegin = Mathf.Max(0, focusIdx - (maxPerLine * halfLineCnt));
		//	UUnitAssert.True(iDrawBegin >= 0);

		//	// iDrawBegin인덱스가 목록의 뒤쪽이라도 'makeCount'만큼은 보장해야 한다.
		//	iDrawBegin = Mathf.Min(iDrawBegin, Mathf.Max(0, itemCount - makeCount));
		//	// multi컬럼일 시, 해당라인의 첫 인덱스임을 보장
		//	iDrawBegin -= iDrawBegin % maxPerLine;
		//}

		//for (int i = 0; i < makeCount; i++)
		//{
		//	UIListEntry item = nodeList[i];
		//	onUpdateListEntry(item.gameObject, iDrawBegin + i);
		//}

		for (int i = 0; i < _nodeList.Count; i++)
		{
			UIListEntry item = _nodeList[i];
			if(item.index != Invalid.idx)
				_onUpdateListEntry(item.gameObject, item.index);
		}
	}

	/// <summary>
	/// </summary>
	public Bounds CalculateRelativeWidgetBounds3(Transform root)
	{
		if (_itemCount == 0 || maxPerLine == 0)
			return new Bounds(Vector3.zero, Vector3.zero);

		Vector3 vMin = Vector3.zero;
		Vector3 vMax = Vector3.zero;

		int itemLines = _itemCount / maxPerLine;
		if (_itemCount % maxPerLine != 0)
			itemLines += 1;

		float length = 0;

		if (movement == UIScrollView.Movement.Horizontal)
		{
			length = cellWidth * itemLines;
			float minLength = panel.finalClipRegion.z;
			if (panel.clipping == UIDrawCall.Clipping.SoftClip)
				minLength -= panel.clipSoftness.x * 2;
			length = Mathf.Max(length, minLength);
		}
		else
		{
			length = cellHeight * itemLines;
			float minLength = panel.finalClipRegion.w;
			if (panel.clipping == UIDrawCall.Clipping.SoftClip)
				minLength -= panel.clipSoftness.y * 2;
			length = Mathf.Max(length, minLength);
		}

		if (movement == UIScrollView.Movement.Horizontal)
			vMax = new Vector3(length, -cellHeight * maxPerLine, 0);
		else
			vMax = new Vector3(cellWidth * maxPerLine, -length, 0);

		Vector3 gridOffset = new Vector3(-cellWidth * 0.5f, +cellHeight * 0.5f, 0);
		vMin += gridOffset;
		vMax += gridOffset;

		if (movement == UIScrollView.Movement.Horizontal)
		{
			vMin.x -= _extraBoundsLower;
			vMax.x += _extraBoundsUpper;
		}
		else
		{
			vMin.y += _extraBoundsLower;
			vMax.y -= _extraBoundsUpper;
		}

		//FrDebug.Log("itemLInes:" + vMax.ToString());
		vMin = transform.localToWorldMatrix.MultiplyPoint3x4(vMin);
		vMax = transform.localToWorldMatrix.MultiplyPoint3x4(vMax);

		Matrix4x4 toLocal = root.worldToLocalMatrix;
		vMin = toLocal.MultiplyPoint3x4(vMin);//firstTemplate.position + new Vector3(-.cellWidth * 0.5f, +cellHeight * 0.5f, 0));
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
		for (int i = 0; i < _nodeList.Count; i++)
		{
			if (_nodeList[i].gameObject == go)
			{
				var prev = (i == 0) ? null : _nodeList[i - 1].gameObject;
				UIListEntry entry = null;
				if (prev != null && (entry = prev.GetComponent<UIListEntry>()) != null && entry.index != -1)
					return prev;
			}
		}
		return null;
	}

	/// <summary>
	/// go의 다음 노드의 gameObject를 리턴한다.
	/// </summary>
	public GameObject GetNextNodeObj(GameObject go)
	{
		for (int i = 0; i < _nodeList.Count; i++)
		{
			if (_nodeList[i].gameObject == go)
			{
				var next = (i == _nodeList.Count - 1) ? null : _nodeList[i + 1].gameObject;
				UIListEntry entry = null;
				if (next != null && (entry = next.GetComponent<UIListEntry>()) != null && entry.index != -1)
					return next;
			}
		}
		return null;
	}

	/// <summary>
	/// </summary>
	public List<UIListEntry> GetListNodes()
	{
		return _nodeList;
	}

	/// <summary>
	/// </summary>
	public void OnClickEntry(UIListEntry item)
	{
		if (onClickListEntry != null)
		{
			string name = item.gameObject.name;
			foreach (var node in _nodeList)
			{
				if (node.gameObject.name == name)
					onClickListEntry(item.gameObject, node.index);
			}
		}
	}

	public void OnClickEntry(UIListEntryOld item)
	{
		if (onClickListEntry != null)
		{
			string name = item.gameObject.name;
			foreach (var node in _nodeList)
			{
				if (node.gameObject.name == name)
					onClickListEntry(item.gameObject, node.index);
			}
		}
	}

	/// <summary>
	/// </summary>
	public void OnLongTouchEntry(UIListEntry item)
	{
		if (onLongTouchListEntry != null)
		{
			string name = item.gameObject.name;
			foreach (var node in _nodeList)
			{
				if (node.gameObject.name == name)
					onLongTouchListEntry(item.gameObject, node.index);
			}
		}
	}
	public void OnLongTouchEntry(UIListEntryOld item)
	{
		if (onLongTouchListEntry != null)
		{
			string name = item.gameObject.name;
			foreach (var node in _nodeList)
			{
				if (node.gameObject.name == name)
					onLongTouchListEntry(item.gameObject, node.index);
			}
		}
	}

	Vector3 CalculateStartPos()
	{
		// 초기 Offset값을 구한다. (센터정렬을 가정)
		Vector3 pos = Vector3.zero;

		if (movement == UIScrollView.Movement.Horizontal)
		{
			pos.x = -/*Mathf.CeilToInt*/(panel.finalClipRegion.z / 2 - cellWidth / 2);
			pos.y = /*Mathf.CeilToInt*/(cellHeight * (maxPerLine - 1) / 2);
		}
		else
		{
			pos.x = -/*Mathf.CeilToInt*/(cellWidth * (maxPerLine - 1) / 2);
			pos.y = /*Mathf.CeilToInt*/(panel.finalClipRegion.w / 2 - cellHeight / 2);
		}

		
		
		return pos;
	}

	/// <summary>
	/// 현재 스크롤 값을 얻는다.
	/// </summary>
	/// <returns></returns>
	public float GetCurrScrollPos()
	{
		Vector4 clip = mPanel.finalClipRegion;

		if (canMoveHorizontally)
		{
			float halfViewSize = clip.z * 0.5f;
			//if (mPanel.clipping == UIDrawCall.Clipping.SoftClip)
			//	halfViewSize -= mPanel.clipSoftness.x;

			return -(mTrans.localPosition.x - halfViewSize + cellWidth * 0.5f);
		}
		else
		{
			float halfViewSize = clip.w * 0.5f;
			//if (mPanel.clipping == UIDrawCall.Clipping.SoftClip)
			//	halfViewSize -= mPanel.clipSoftness.y;

			return mTrans.localPosition.y - halfViewSize + cellHeight * 0.5f;
		}
	}

	/// <summary>
	/// 최대 스크롤 값을 얻는다.
	/// </summary>
	/// <returns></returns>
	public float GetScrollMaxPos()
	{
		Vector4 clip = mPanel.finalClipRegion;

		if (canMoveHorizontally)
		{
			float viewSize = clip.z;
			if (mPanel.clipping == UIDrawCall.Clipping.SoftClip)
				viewSize -= mPanel.clipSoftness.x * 2;
			return Mathf.Max(0, bounds.size.x - viewSize);
		}
		else
		{
			float viewSize = clip.w;
			if (mPanel.clipping == UIDrawCall.Clipping.SoftClip)
				viewSize -= mPanel.clipSoftness.y * 2;
			return Mathf.Max(bounds.size.y - viewSize);
		}
	}

	// 라인의 빈자리를 꽉 채웠을 때의 수량 예측. maxPerLine의 배수가 된다.
	int _GetLineCeiledCnt(int itemCnt)
	{
		int tailSludge = _itemCount % maxPerLine;
		return tailSludge == 0 ? _itemCount : (_itemCount - tailSludge + maxPerLine);
	}

#if UNITY_EDITOR

	[ContextMenu("Test 'Init without ScrollPos Keep'")]
	public void TestScrollPosKeep0()
	{
		Init(_itemCount, _onUpdateListEntry, _onChangeFocusListEntry, this.onClickListEntry, false);
	}

	// 스크롤 유지한 채 Refresh되는 상황을 테스트
	[ContextMenu("Test 'Init with ScrollPos Keep'")]
	public void TestScrollPosKeep1()
	{
		Init(_itemCount, _onUpdateListEntry, _onChangeFocusListEntry, this.onClickListEntry, true);
	}

	/// <summary>
	/// </summary>
	void OnDrawGizmos()
	{
		if (NGUITools.GetActive(this))
		{
			Gizmos.matrix = transform.localToWorldMatrix;
			Gizmos.color = new Color(0f, 1f, 1f, 0.2f);
			Vector3 size = new Vector3(cellWidth, cellHeight, 0.001f);
			Vector3 halfW = new Vector3(cellWidth * 0.5f, 0, 0);
			Vector3 halfH = new Vector3(0, cellHeight * 0.5f, 0);
			
			if (Application.isPlaying)
			{
				for (int i = 0; i < _nodeList.Count; i++)
				{
					Vector3 center = _nodeList[i].gameObject.transform.localPosition;
					Gizmos.DrawWireCube(center, size);
					Gizmos.DrawLine(center - halfW - halfH, center + halfW + halfH);
					Gizmos.DrawLine(center - halfW + halfH, center + halfW - halfH);
				}
			}
			else
			{
				// 편집모드에서는 위치를 시뮬레이션 한다.
				int tooMany = 1000;
				int maxCol = GetMaxCol();
				int maxRow = GetMaxRow();
				bool isVertical = (movement == UIScrollView.Movement.Vertical);
				int linesStart = (Application.isPlaying && _headNode != null) ? (_headNode.index / maxPerLine) : 0;

				int cBegin = isVertical ? 0 : linesStart;
				int rBegin = isVertical ? linesStart : 0;

				Vector3 startPos_ = CalculateStartPos();

				for (int c = cBegin; c < maxCol + cBegin; c++)
				{
					for (int r = rBegin; r < maxRow + rBegin; r++)
					{
						if (--tooMany == 0)
							return;
						Vector3 center = startPos_ + new Vector3(size.x * c, -size.y * r, 0);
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