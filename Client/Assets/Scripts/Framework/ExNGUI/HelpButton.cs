using UnityEngine;
using System.Collections;

// SmartButton에 도움말(HelpContent 프리팹)을 연결할 때 쓰임.
// UISmartButton과 같은 오브젝트에 추가하면 된다.
[RequireComponent(typeof(UISmartButton))]
public class HelpButton : MonoBehaviour
{
	[Header("[도움말 프리팹 경로. ex) Arena/ArenaHelp]")]
	public string _helpContentPath;

	void Start ()
	{
		UISmartButton smartBt = GetComponent<UISmartButton>();
		smartBt.SetClickHandler(_OnClickBt);
	}

	void _OnClickBt()
	{
		//HelpPopupUi.Show(_helpContentPath, 0);
	}
}
