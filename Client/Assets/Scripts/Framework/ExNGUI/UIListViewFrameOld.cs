using UnityEngine;
using System.Collections;
using System.Collections.Generic;
using Holoville.HOTween;

public class UIListViewFrameOld : MonoBehaviour
{
	public UIListViewOld _scrollView;
	
	public delegate void OnItemDrag(GameObject itemGo, Vector2 delta);
	public OnItemDrag _onItemDrag;

	bool _isFoldingAnimPlaying = false;
	Tweener[] _tweeners;

	public class ScrollValue
	{
		public Vector3 scrollPos = Vector3.zero;
		public int drawBegin = -1;
	}

	void Start () {
	}
	
	
	void Update () {
	
	}

	// true로 지정시, Focus를 잃거나 얻는 Item에 대해서 OnUpdateListViewItem콜백이 호출된다.
	public bool updateListEntryOnFocusChanged
	{
		get { return _scrollView.updateListEntryOnFocusChanged; }
		set { _scrollView.updateListEntryOnFocusChanged = value; }
	}

	/// <summary>
	/// ListView초기화. 재호출 가능.
	/// </summary>
	/// <param name="itemCnt">총 아이템 개수</param>
	/// <param name="focusIdx">포커스 인덱스 지정. SetFocusIndex() 참고</param>
	/// <param name="onUpdateListEntry">아이템 갱신필요 또는 포커스가 갱신될 때 호출되는 콜백</param>
	/// <param name="onChangeFocusListEntry">포커스가 갱신될 때 호출되는 콜백</param>
	public void Init(int itemCnt, int focusIdx, OnUpdateEntryUi onUpdateListEntry, OnUpdateEntryUi onChangeFocusListEntry = null, OnClickEntryUi onClickEntry = null)
	{
		_scrollView.Init(itemCnt, focusIdx, null, onUpdateListEntry, onChangeFocusListEntry, onClickEntry);
	}
	public void Init(int itemCnt, int focusIdx, bool keepScrollPos, OnUpdateEntryUi onUpdateListEntry, OnUpdateEntryUi onChangeFocusListEntry = null, OnClickEntryUi onClickEntry = null)
	{
		_scrollView.Init(itemCnt, focusIdx, keepScrollPos ? GetScrollValue() : null, onUpdateListEntry, onChangeFocusListEntry, onClickEntry);
	}
	
	/// <summary>
	/// 임의의 인덱스로 포커스를 '즉시' 이동한다.
	/// centerOnChild모드인 경우, 해당 index는 정확히 중앙 위치로 이동하며 centerOnChild모드가 아닌 경우엔,
	/// 가능한 범위내에서 중앙 근처 위치로 포커스가 이동한다.
	/// 
	/// 포커스 이동후 OnChangeFocusListEntry과 OnUpdateListEntry콜백(updateListEntryOnFocusChanged이 true인 경우)이 호출된다.
	/// </summary>
	public void SetFocusIndex(int idx)
	{
		_scrollView.SetFocusIndex(idx);
	}

	/// <summary>
	/// 현재 포커스된 인덱스를 얻는다. (포커스 기능 사용시 유효)
	/// </summary>
	public int GetFocusIndex()
	{
		return _scrollView.GetFocusIndex();
	}

	/// <summary>
	/// 해당 인덱스의 GameObject를 리턴한다.
	/// 만약 관리되고 있는 인덱스 범위(화면 범위)가 아닌 경우 null을 리턴한다.
	/// </summary>
	public GameObject GetListEntry(int idx)
	{
		return _scrollView.GetListViewItem(idx);
	}

	void OnDrag(Vector2 delta)
	{
		if (_onItemDrag != null)
			_onItemDrag(null, delta);
		//HidePieMenu();
	}

	void OnDestroy()
	{
		_RemoveTweeners();
	}

	/// <summary>
	/// ListView초기화 후 아이템들이 펼쳐지는 연출을 시작.
	/// 아직은 랭크씬(수직스크롤 리스트 이면서 1컬럼)일때만 제한적으로만 쓰고 있음.
	/// </summary>
	public void StartFoldAnim(float firstDelay, bool isFolding)
	{
		_isFoldingAnimPlaying = true;

		_RemoveTweeners();

		float boundWidth = _scrollView.bounds.size.x;
		List<UIListViewOld.ListNode> nodes = _scrollView.GetListNodes();

		_tweeners = new Tweener[nodes.Count];

		float delay = firstDelay;
		for (int i = 0; i < nodes.Count; i++)
		{
			GameObject nodeGo = nodes[i].target;
			Vector3 pos = nodeGo.transform.localPosition;
			if (isFolding)
			{
				_tweeners[i] = HOTween.To(nodeGo.transform, 0.3f, new TweenParms().Prop(@"position", new Vector3(boundWidth, 0, 0), true).Ease(EaseType.EaseOutSine).Delay(delay).OnComplete(OnFoldAnimComplete));
			}
			else
			{
				//HOTween.From(nodeGo.transform, 0, new TweenParms().Prop("position", new Vector3(-boundWidth, pos.y, 0), true));
				nodeGo.transform.localPosition = new Vector3(-boundWidth, pos.y, 0);
				TweenParms parms = new TweenParms().Prop(@"position", new Vector3(boundWidth, 0, 0), true).Ease(EaseType.EaseOutSine).Delay(delay);
				if (i == nodes.Count - 1)
					parms.OnComplete(OnFoldAnimComplete);
				_tweeners[i] = HOTween.To(nodeGo.transform, 0.3f, parms);
			}
			delay += 0.05f;
		}
	}

	void OnFoldAnimComplete()
	{
		_isFoldingAnimPlaying = false;
	}

	public bool IsFoldAnimPlaying()
	{
		//return _tweeners != null && _tweeners.Length > 0 && _tweeners[_tweeners.Length - 1].IsTweening(0);
		return _isFoldingAnimPlaying;
	}

	void _RemoveTweeners()
	{
		if (_tweeners != null)
		{
			for (int i = 0; i < _tweeners.Length; i++)
			{
				if (_tweeners[i] != null)
					_tweeners[i].Kill();
			}
		}
		_tweeners = null;
	}

	public void Refresh()
	{
		_scrollView.Refresh();
	}

	public ScrollValue GetScrollValue()
	{
		return _scrollView.GetScrollValue();
	}
}
