using UnityEngine;
using System.Collections;

// 위젯 앵커 즉시 갱신 도우미.
//  앵커기능을 사용하는 위젯들의 갱신이 한프레임씩 느려 애니메이션 동작으로 보이는 시각적 오류를 없애기 위해
//  해당UI의 Awake단계에서 앵커기능이 있는 Widget들을 강제 갱신시킨다.
// 사용방법
//  컴포넌트를 UI에 추가해 두면 Prefab저장시 자동으로 해당 위젯들을 등록한다(class MyAssetModificationProcesser 참고). 
public class UIWidgetAnchorPreupdater: MonoBehaviour
{
	[Header("[끌려가는 쪽의 위젯을 등록(Prefab저장시 자동 등록됩니다]")]
	public UIWidget[] _widgets;
	
	void Start()
	{
		if (_widgets != null)
		{
			foreach (UIWidget w in _widgets)
			{
				if (w != null && w.isActiveAndEnabled)
					w.UpdateAnchors();
			}
		}
	}
	
}
