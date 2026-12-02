using HoldemLogic;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public struct UiDef
{
	public UiDef(UiId id, string path)
	{
		this.id = id;
		this.path = path;
	}
	public UiId id;
	public string path;
}

public class CardDeckPopupUi : UiCtrlT<CardDeckPopupUiParam, CardDeckPopupUiResult>
{
	const UiId ID = UiId.CardDeckPopupUi;
	const string Path = "GUI/Common/CardDeckPopupUi";

	public override UiDef UiDef { get { return new UiDef(UiId.CardDeckPopupUi, "GUI/Lobby/RoomMainUi"); } }
	
	public UILabel _title;
	public CardButtonUi[] _cardButtons;

#if UNITY_EDITOR
	[ContextMenu("GetArrayFromAlignHelper")]
	public void GetArrayFromAlignHelper()
	{
		var helper = transform.Find("BackFrame/Cards").GetComponent<UIAlignHelper>();
		_cardButtons = new CardButtonUi[helper._objects.Length];
		for (int i = 0; i < _cardButtons.Length; i++)
			_cardButtons[i] = helper._objects[i].GetComponent<CardButtonUi>();
	}
#endif

	int _currSel;

	protected override void OnInit()
	{
		_currSel = _uiParam.CurrSel;

		for (int i = 0; i < _cardButtons.Length; i++)
		{
			var cardButton = _cardButtons[i];
			cardButton.CardUi.Setup(i);
			cardButton.CardUi.SetHighlight(_currSel == i);

			cardButton.Button.SetClickHandler(_OnClickCard);
		}
	}

	void _OnClickCard()
	{
		if (_currSel != -1)
			_cardButtons[_currSel].CardUi.SetHighlight(false);

		_currSel = _cardButtons.FindIndex(bt => bt.Button == UISmartButton.current);
		_cardButtons[_currSel].CardUi.SetHighlight(true);

		Close(new CardDeckPopupUiResult(_currSel));
	}
}

public class CardDeckPopupUiParam : UiParam
{
	//public string title;
	//public int num;
	//public List<int> selectedCards;
	public int CurrSel;

	public CardDeckPopupUiParam(int currSel)
	{
		this.CurrSel = currSel;
	}
}

public class CardDeckPopupUiResult : UiResult
{
	public int CurrSel;

	public CardDeckPopupUiResult()
		:base(ButtonId.Cancel)
	{
	}
	public CardDeckPopupUiResult(int currSel)
		: base(ButtonId.OK)
	{
		this.CurrSel = currSel;
	}
}