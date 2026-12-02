using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using UnityEngine;

public class UIScrollViewEx : UIScrollView
{
	UIListEntry[] _entryUis;

	public OnUpdateEntryUi OnUpdateEntryUi { get; set; }

	public OnClickEntryUi OnClickEntryUi { get; set; }

	protected override void Start()
	{
		base.Start();
		mPanel.onClipMove += OnClippingMoved;
	}

	public void Init(UIListEntry[] entryUis, int validEntryCnt, int centerIdx = -1)
	{
		Vector3 prevScrollPos = transform.localPosition;

		_entryUis = entryUis;
		for(int i=0; i<_entryUis.Length; i++)
		{
			var entryUi = _entryUis[i];
			entryUi.scrollView = this;
			entryUi.VisibilityState = false;

			if (i < validEntryCnt)
			{
				entryUi.index = i;
				entryUi.SetActiveEx(true);
			}
			else
			{
				entryUi.index = -1;
				entryUi.SetActiveEx(false);
			}
		}

		// 아래 코드에서 panel clip영역이 변경되기 때문에 우선 콜백 제거.
		mPanel.onClipMove -= OnClippingMoved;
		
		ResetPosition();

		if (centerIdx == -1) // 이전 scroll 포지션을 유지한다.
		{
			MoveRelative(prevScrollPos - transform.localPosition);
		}
		else
		{
			if (centerIdx < _entryUis.Length)
				GuiUtil.CenterOn(entryUis[centerIdx].transform, this, 0, 0);
		}


		RestrictWithinBounds(true, canMoveHorizontally, canMoveVertically);

		checkVisibilityAndUpdate();

		mPanel.onClipMove += OnClippingMoved;
	}

	private void OnDestroy()
	{
		panel.onClipMove -= OnClippingMoved;
	}

	void OnClippingMoved(UIPanel panel)
	{
		checkVisibilityAndUpdate();
	}

	void checkVisibilityAndUpdate()
	{
		if (_entryUis == null)
			return;

		foreach (var entry in _entryUis)
		{
			if (entry.index == -1)
			{
				entry.VisibilityState = false;
				continue;
			}
			if (!entry.VisibilityState)
			{
				if (IsEntryVisible(entry.BaseWidget))
				{
					entry.VisibilityState = true;
					OnUpdateEntryUi?.Invoke(entry.gameObject, entry.index);
				}
			}
		}
	}

	public void HandleClickEntryUi(UIListEntry entryUi)
	{
		if (OnClickEntryUi != null)
			OnClickEntryUi(entryUi.gameObject, entryUi.index);
	}
	//public void HandleUpdateEntryUi(UIListEntry entryUi)
	//{
	//	if (OnUpdateEntryUi != null)
	//		OnUpdateEntryUi(entryUi.gameObject, entryUi.index);
	//}

	public bool IsEntryVisible(UIWidget w)
	{
		UIPanel p = mPanel;
		Vector3[] corners = null;

		if ((p.clipping == UIDrawCall.Clipping.None || p.clipping == UIDrawCall.Clipping.ConstrainButDontClip) && !w.hideIfOffScreen)
			return true;

		if (corners == null) corners = w.worldCorners;
		return p.IsVisible(corners[0], corners[1], corners[2], corners[3]);
	}

}
