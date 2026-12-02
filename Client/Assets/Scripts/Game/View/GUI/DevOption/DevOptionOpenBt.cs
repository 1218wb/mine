using UnityEngine;
using System.Collections;

public class DevOptionOpenBt : MonoBehaviour
{
	public void OnClickDevOptionOpen()
	{
		GuiManager.Instance.ShowQueuedPopup(UiId.DevOptionMainUi, null);
	}

}
