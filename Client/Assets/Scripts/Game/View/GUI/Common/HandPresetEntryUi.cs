using HoldemLogic;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class HandPresetEntryUi : UIListEntry
{
	public CardUi[] _cards;
	public UILabel[] _moneys;

	public void Setup(HandPreset handPreset)
	{
		for (int i = 0; i < GameConst.DevTestPlayerNum; i++)
		{
			_cards[i * 2 + 0].Setup(handPreset.HoleCards[i * 2 + 0]);
			_cards[i * 2 + 1].Setup(handPreset.HoleCards[i * 2 + 1]);
			_cards[i * 2 + 1].IncDepth(100);
			_moneys[i].text = "$" + handPreset.Moneys[i];
		}

		for (int i = 0; i < 5; i++)
			_cards[10 + i].Setup(handPreset.CommCards[i]);
	}

	public void OnClickSel()
	{
		base.OnClickBt();
	}

	public void OnClickEdit()
	{
		base.OnClickBt();
	}
}
