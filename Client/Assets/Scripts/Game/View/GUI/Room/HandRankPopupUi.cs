using HoldemLogic;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class HandRankPopupUi : UiCtrlT<HandRankPopupUiParam>
{
	public UIAlignHelper _rankEntries;
	public GameObject _indicator;

	protected override void OnTest()
	{
		_uiParam = new HandRankPopupUiParam() { rankType = HandRankType.Flush };
	}
	protected override void OnInit()
	{
		_supressPopupCollider = true;

		SetHandRank(_uiParam.rankType);
	}

	public void SetHandRank(HandRankType rankType)
	{
		if (rankType == HandRankType.None)
		{
			_indicator.SetActiveEx(false);
			return;
		}
		_indicator.SetActiveEx(true);
		var parentTransform = _rankEntries._objects[HandRankType.RoyalFlush - rankType].transform;
		_indicator.transform.SetParent(parentTransform, false);
	}
}


public class HandRankPopupUiParam : UiParam
{
	public HandRankType rankType;
}