using UnityEngine;
using System.Collections;
using System;
using System.Collections.Generic;

public enum TabState
{
	None,
	Enable,
	Disable,
	Lock,
	Excited, // 이것은 항상 enable 되어진 상태를 말한다.
}

public class UISmartTab : MonoBehaviour
{
	[System.Serializable]
	public class Entry
	{
		public UISmartButton Button;
		public GameObject delimiter;
		public string Title;
		public GameObject lockGo;
		public TabState state = TabState.None;
		public Action<TabState> onActive;
		public Action<int, TabState> onActive2;
		public Action<Entry> onUpdate;
		public string PagePrefabPath;
		public UiCtrl PageUi;
		public int Index { get; set; }
	}

	public bool _useColor = true;
	public Color _selectedColor = Color.white;
	public Color _normalColor = Color.gray;
	public Color _lockedColor = Color.gray;

	public List<Entry> Entries = new List<Entry>();
	public int _currIdx = -1;
	public int currIdx
	{
		get { return _currIdx; }
		set
		{
			if (Entries == null || value < 0 || Entries.Count <= value)
			{
				FrDebug.Assert(false);
				return;
			}

			CustomChangeTab(value);
		}
	}

	public UiCtrl Parent { get; private set; }

	void Awake()
	{
		this.Parent = FrUtil.FindInParents<UiCtrl>(transform.parent.gameObject);

		for(int i=0; i<this.Entries.Count; i++)
		{
			var entry = this.Entries[i];
			entry.Index = i;
			if (entry.Button != null)
				entry.Button.SetClickHandler(OnButtonClick);
			if (entry.PageUi != null)
			{
				entry.PageUi._SetParent(this.Parent);
				entry.PageUi.SetActiveEx(i == _currIdx);
			}
		}
	}

	void Update()
	{
		// 매 프레임마다 호출되는 곳이므로 직접 돌린다.
		for (int i = 0; i < Entries.Count; ++i)
		{
			Entry b = Entries[i];
			if (b != null && b.onUpdate != null)
			{
				b.onUpdate(b);
			}
		}
	}

	public void Clear()
	{
		_currIdx = -1;
		Entries.ForEach(b => {
			b.Title = string.Empty;
			b.state = TabState.None;
			b.onActive = null;
			b.onUpdate = null;
			if (b.state == TabState.None)
			{
				b.Button.gameObject.SetActive(false);
				if (b.delimiter != null)
					b.delimiter.SetActive(false);
			}
		});
	}

	public bool Setup(int idx, string title, TabState state, Action<TabState> onActive, Action<Entry> onUpdate = null)
	{
		return Setup(idx, title, string.Empty, state, onActive, onUpdate);
	}

	// onActive 콜백이 (tabIdx, tabState) 형태. 곧 Setup()과 통합 예정.
	public bool Setup2(int idx, string title, TabState state, Action<int, TabState> onActive2, Action<Entry> onUpdate = null)
	{
		return Setup2(idx, title, string.Empty, state, onActive2, onUpdate);
	}

	public bool Setup(int idx, string title, string buttonId, TabState state, Action<TabState> onActive, Action<Entry> onUpdate = null)
	{
		if (!_SetupInternal(idx, title, buttonId, state, onUpdate))
			return false;
		Entries[idx].onActive = onActive;
		return true;
	}

	// onActive 콜백이 (tabIdx, tabState) 형태. 곧 Setup()과 통합 예정. 
	public bool Setup2(int idx, string title, string buttonId, TabState state, Action<int, TabState> onActive2, Action<Entry> onUpdate = null)
	{
		if (!_SetupInternal(idx, title, buttonId, state, onUpdate))
			return false;
		Entries[idx].onActive2 = onActive2;
		return true;
	}

	bool _SetupInternal(int idx, string title, string buttonId, TabState state, Action<Entry> onUpdate = null)
	{
		if (idx < 0 || idx > Entries.Count)
			return false;

		Entries[idx].Title = title;
		//buttons[idx].state = state;
		SetState(idx, state);

		Entries[idx].onUpdate = onUpdate;
		Entries[idx].Button.gameObject.SetActive(true);
		if (Entries[idx].delimiter)
			Entries[idx].delimiter.SetActive(true);

		UILabel label = Entries[idx].Button.gameObject.GetComponentInChildren<UILabel>();
		if (label != null && !string.IsNullOrEmpty(title))
			label.text = title;

		if (!string.IsNullOrEmpty(buttonId))
			Entries[idx].Button._btId = buttonId;

		return true;
	}

	// 이것은 상태만 바꾼다. 
	// 어떤 탭이 상태를 바꾼다고 해서 ChangeTab 같은 것이 호출되지 않으므로 신중히 사용해야 한다.
	public bool SetState(int idx, TabState state)
	{
		if (idx < 0 || idx > Entries.Count)
			return false;

		Entries[idx].state = state;

		UISmartButton bt = Entries[idx].Button;
		GameObject lockGo = Entries[idx].lockGo;
		if (state == TabState.Enable || state == TabState.Excited)
		{
			if (_useColor)
				bt.SetColor(_selectedColor);

			if (lockGo != null)
				lockGo.SetActive(false);

			bt.Select(true);
		}
		else if (state == TabState.Disable)
		{
			if (_useColor)
				bt.SetColor(_normalColor);

			if (lockGo != null)
				lockGo.SetActive(false);

			bt.Select(false);
		}
		else if (state == TabState.Lock)
		{
			if (_useColor)
				bt.SetColor(_lockedColor);

			if (lockGo != null)
				lockGo.SetActive(true);

			bt.Select(false);
		}
		return true;
	}

	public bool Show(int idx)
	{
		if (idx < 0 || idx >= Entries.Count)
			return false;

		CustomChangeTab(idx);
		return true;
	}

	void OnButtonClick()
	{
		int idx = -1;
		for (int i = 0; i < Entries.Count; i++)
		{
			UISmartButton b = Entries[i].Button;
			if (b == UISmartButton.current)
			{
				idx = i;
				break;
			}
		}
		if (idx == -1)
		{
			FrDebug.Assert(false);
			return;
		}

		// lock 이 걸린 경우는 선택이 되지 않아야 한다.
		if (Entries[idx].state == TabState.Lock)
		{
			if (Entries[idx].onActive != null)
				Entries[idx].onActive(TabState.Lock);
			else if (Entries[idx].onActive2 != null)
				Entries[idx].onActive2(idx, TabState.Lock);
			return;
		}

		CustomChangeTab(idx);
	}

	public Action<int> onCustomChangeTab;
	public void CustomChangeTab(int idx)
	{
		if (currIdx == idx)
			return;

		if (onCustomChangeTab != null)
			onCustomChangeTab(idx);
		else
			ChangeTab(idx);
	}

	public void ChangeTab(int idx)
	{
		if (currIdx != idx)
		{
			if (currIdx >= 0 && currIdx < Entries.Count)
			{
				// PageUI 비활성화
				var oldEntry = Entries[currIdx];
				if (oldEntry.PageUi != null)
					oldEntry.PageUi.SetActiveEx(false);

				if (oldEntry.onActive != null)
					oldEntry.onActive(TabState.Disable);
				else if (Entries[currIdx].onActive2 != null)
					oldEntry.onActive2(currIdx, TabState.Disable);
			}
			_currIdx = idx;
			
			if (currIdx >= 0 && currIdx < Entries.Count)
			{
				var newEntry = Entries[currIdx];

				// PageUI 로드 또는 활성화
				if (newEntry.PageUi != null)
					newEntry.PageUi.SetActiveEx(true);
				else if (!string.IsNullOrEmpty(newEntry.PagePrefabPath))
					loadUiPrefab(newEntry);

				if (newEntry.onActive != null)
					newEntry.onActive(TabState.Enable);
				else if (Entries[currIdx].onActive2 != null)
					newEntry.onActive2(currIdx, TabState.Enable);
			}
		}

		for (int i = 0; i < Entries.Count; i++)
		{
			UISmartButton bt = Entries[i].Button;
			if (i == currIdx)
			{
				if (_useColor)
					bt.SetColor(_selectedColor);
				bt.Select(true);
			}
			else
			{
				if (_useColor)
					bt.SetColor(Entries[i].state == TabState.Lock ? _lockedColor : _normalColor);
				bt.Select(false);
			}

			if (Entries[i].state == TabState.Excited)
			{
				if (_useColor)
					bt.SetColor(_selectedColor);
				bt.Select(true);
			}
		}
	}

	void loadUiPrefab(Entry entry)
	{
		UiCtrl ui = GuiManager.Instance.LoadChildUi(this.Parent, entry.PagePrefabPath, entry.PagePrefabPath, null);
		entry.PageUi = ui;
	}
}
