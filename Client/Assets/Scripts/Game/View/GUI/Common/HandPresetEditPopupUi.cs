using HoldemLogic;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class HandPresetEditPopupUi : UiCtrlT<HandPresetEditPopupUiParam>
{
	public CardButtonUi[] _cards;
	public UIInput[] _moneys;
	public UILabel[] _playerTitles;

	HandPreset _edit;
	bool _modified;

	protected override void OnTest()
	{
		_uiParam = new HandPresetEditPopupUiParam(new HandPreset(5, new System.Random(0)));
	}

	protected override void OnInit()
	{
		_edit = _uiParam.Preset.Clone();

		for (int i = 0; i < 5; i++)
			_playerTitles[i].text = "Player " + (i + 1);

		for (int i = 0; i < 10; i++)
			_cards[i].CardUi.Setup(_edit.HoleCards[i]);

		for (int i = 0; i < 5; i++)
			_cards[10 + i].CardUi.Setup(_edit.CommCards[i]);

		for (int i = 0; i < _cards.Length; i++)
			_cards[i].Button.SetClickHandler(_OnClickCard);

		for (int i = 0; i < 5; i++)
		{
			_moneys[i].value = _edit.Moneys[i].ToString();
			_moneys[i].onChange.Add(new EventDelegate(_OnSubmitMoney));
			_moneys[i].onSubmit.Add(new EventDelegate(_OnSubmitMoney));
		}
	}

	void _OnClickCard()
	{
		int idx = _cards.FindIndex(btUi => btUi.Button == UISmartButton.current);
		GuiManager.Instance.ShowPopup(UiId.CardDeckPopupUi,
			new CardDeckPopupUiParam(_cards[idx].CardUi.CardId)).SetResultCb(delegate (CardDeckPopupUiResult uiResult)
		{
			if (uiResult.btId == ButtonId.OK)
				foreach (var card in _cards)
					if (card.CardUi.CardId == uiResult.CurrSel)
						card.CardUi.Setup(CardId.Invalid);

			_cards[idx].CardUi.Setup(uiResult.CurrSel);

			_OnModified();
		});
	}

	void _OnSubmitMoney()
	{
		_OnModified();
	}

	void _OnModified()
	{
		bool isAllValid = true;

		for (int i = 0; i < 10; i++)
		{
			if ((_edit.HoleCards[i] = _cards[i].CardUi.CardId) == -1)
				isAllValid = false;
		}

		for (int i = 0; i < 5; i++)
			if ((_edit.CommCards[i] = _cards[10 + i].CardUi.CardId) == -1)
				isAllValid = false;

		for (int i = 0; i < 5; i++)
			if ((_edit.Moneys[i] = long.Parse(_moneys[i].value)) < GameConst.DevTestBBMoney)
				isAllValid = false;

		FindButton("OK", false).buttonEnabled = isAllValid;
		_modified = true;
	}

	protected override void OnClose()
	{
		if (this.uiResult.btId == ButtonId.OK && _modified)
		{
			_uiParam.Preset.HoleCards = _edit.HoleCards;
			_uiParam.Preset.CommCards = _edit.CommCards;
			_uiParam.Preset.Moneys = _edit.Moneys;
		}

		base.OnClose();
	}

}

public class HandPresetEditPopupUiParam : UiParam
{
	public HandPreset Preset { get; set; }
	public HandPresetEditPopupUiParam(HandPreset preset)
	{
		this.Preset = preset;
	}
}