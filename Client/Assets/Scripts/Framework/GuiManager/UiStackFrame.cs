using UnityEngine;
using System.Collections;
using System.Collections.Generic;

// UI StackFrame을 거슬러 올라가며 삭제할 때 필요한 모드
public enum UiStackBackMode
{
	KeepLastFrame = 0, // 마지막 프레임을 유지한다(노출시킨다)
	KeepLastFrameButClosePopupUis, // 마지막 프레임을 유지하되, 팝업UI는 닫아준다.
	CloseLastFrameAllUis, // 마지막 프레임까지 제거한다.
}

/// <summary>
/// UI를 스택으로 관리하기 위한 구조체. GuiManager에 의해 목록 형태로 관리된다.
/// 스택프레임은 한개의 mainUi, 다수의 팝업UI, 기타 타입의 UI들를 포함할 수 있다.
/// </summary>
public class UiStackFrame
{
	public UiCtrl mainUi;
	public List<UiCtrl> popupUis;
	public List<GameObject> extraUis;
	public SceneId sceneId;

	public UiStackFrame(UiCtrl mainUi, List<UiCtrl> popupUis, List<GameObject> extraUis, SceneId sceneId) { this.mainUi = mainUi; this.popupUis = popupUis; this.extraUis = extraUis; this.sceneId = sceneId; }

	public bool Contains(UiCtrl uiCtrl)
	{
		if (mainUi == uiCtrl || popupUis.Contains(uiCtrl))
			return true;
		return false;
	}
	
	public bool Contains(UiId uiId)
	{
		if (uiId == UiId.Invalid)
			return false;
		if (mainUi != null && mainUi.uiId == uiId)
			return true;

		return popupUis.Exists(popup => (popup != null && popup.uiId == uiId));
	}
}