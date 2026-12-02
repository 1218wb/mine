using UnityEngine;
using System.Collections;

public class ConnectingUi : UiCtrl
{
	protected override bool OnEscapeKey()
	{
		// ConnectingUi창에서는 EscapeKey시 게임종료창을 띄운다.
		MainFrame.showQuitAppMsgBoxByEscapeKey = true;
		return true;
	}
}
