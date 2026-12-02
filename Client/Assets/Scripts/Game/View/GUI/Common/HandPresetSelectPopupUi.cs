using HoldemLogic;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class HandPresetSelectPopupUi : UiCtrlT<UiParam, HandPresetSelectPopupUiResult>
{
	public UIListView _listView;

	List<HandPreset> _presets = new List<HandPreset>();
	bool _presetsModified = false;

	protected override void OnInit()
	{
		_LoadHandPresets();

		while (_presets.Count < 10)
		{
			_presets.Add(new HandPreset(5, new System.Random()));
			_presetsModified = true;
		}

		_listView.Init(_presets.Count, _OnUpdateEntryUi, null, _OnClickEntryUi, false);
	}

	protected override void OnClose()
	{
		if (_presetsModified)
			_SaveHandPreset();
	}

	void _OnUpdateEntryUi(GameObject entryGo, int index)
	{
		HandPresetEntryUi entryUi = entryGo.GetComponent<HandPresetEntryUi>();
		entryUi.Setup(_presets[index]);
	}

	void _OnClickEntryUi(GameObject entryGo, int index)
	{
		FrDebug.Log("OnClick EntryUi");

		if (UISmartButton.current._btId == "Sel")
		{
			Close(new HandPresetSelectPopupUiResult(_presets[index]));
		}
		if (UISmartButton.current._btId == "Edit")
		{
			GuiManager.Instance.ShowPopup(UiId.HandPresetEditPopupUi, new HandPresetEditPopupUiParam(_presets[index]), UiPush.Push).SetResultCb(delegate(UiResult uiResult)
			{
				_OnUpdateEntryUi(entryGo, index);
				_presetsModified = true;
			});
		}
	}

	
	void _LoadHandPresets()
	{
		try
		{
			_presets.Clear();
			HandPreset[] presets = FrUtil.JsonToObj<HandPreset[]>(PlayerFileManager.LoadText("HandPresets"));
			_presets.AddRange(presets);
		}
		catch(System.Exception e)
		{
			Debug.Log(e.Message);
			_presets = new List<HandPreset>();
		}
		
	}

	void _SaveHandPreset()
	{
		string json = FrUtil.ObjToJson(_presets);
		PlayerFileManager.SaveText("HandPresets", json);
	}
}

public class HandPresetSelectPopupUiResult : UiResult
{
	public HandPreset HandPreset { get; set; }

	public HandPresetSelectPopupUiResult()
		:base(ButtonId.Cancel)
	{
	}

	public HandPresetSelectPopupUiResult(HandPreset preset)
	{
		this.HandPreset = preset;
	}
}