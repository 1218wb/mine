using UnityEngine;
using System.Collections;

/// <summary>
/// gameobject가 enable될 때 등록된 모든 UITweener들을 실행시킨다.
/// 주의점: gameObject가 enable될 때 한번만 실행하는 트리거 방식이므로, 다시 동작시키려면 gameObject를 직접 다시 켜줘야 한다.
/// 
/// 각종 효과들이 모여있는 gameObject 그룹을 통째로 켜서 효과를 재생하고자 할 때 사용하면 편리하다.
/// (특히 Animation과 연계될 때 이 gameObject만 켜면 하위 tweener들이 재생되게 되어 편리함).
/// </summary>
public class UITweenRestart : MonoBehaviour
{
	public UITweener[] _tweeners;
	void OnEnable()
	{
		foreach (UITweener tweener in _tweeners)
		{
			if (tweener != null)
			{
				tweener.ResetToBeginning();
				tweener.PlayForward();
			}
		}
	}

	//void OnDisable()
	//{
	//	if(Application.isPlaying)
	//		gameObject.SetActive(false);
	//}
}
