//#define USE_VISIBILITY_TOP // 최적화 테스트

using UnityEngine;
using System.Collections;
#if UNITY_EDITOR
using UnityEditor;
#endif
using System.Collections.Generic;
using System.IO;

#pragma warning disable 0219 // unused variable


// Scene Save 동작 양식 변경

public class MyAssetModificationProcessor : UnityEditor.AssetModificationProcessor
{
	static string _sceneName = null;
	static bool _isUiPrefab = false;

	public static string[] OnWillSaveAssets(string[] paths)
	{
		_sceneName = null;
		_isUiPrefab = false;
		
		foreach (string path in paths)
		{
			if (path.Contains(".unity"))
			{
				_sceneName = Path.GetFileNameWithoutExtension(path);
			}
			
			if (path.Contains("Resources/GUI"))
				_isUiPrefab = true;
		}

		// 씬에셋도 아니고, 선택도 없는 경우(빌드 프로세스 중인 경우)
		if (_sceneName == null && Selection.activeGameObject == null)
			return paths;

		if (_isUiPrefab)
		{
			if (!_TestUiPrefab())
				return new string[] { "" };
		}
		else if (Selection.activeGameObject != null)
		{
			if (!_TestGeneralPrefab(Selection.activeGameObject))
				return new string[] { "" };
		}
		else if (_sceneName != null)
		{
			if(!_TestScene())
				return new string[] { "" };
		}

		if (_sceneName != null)
			FrEditorUtil.ShowSaveSceneProgress();

		// 저장하기전 적용해야 할 것들.
		_DoProcesses();

		return paths;
	}

	// UI Prefab 저장시
	static bool _TestUiPrefab()
	{
		if (ResolutionManager.Instance && ResolutionManager.Instance.CurrentContentSize != ResolutionManager.DefaultContentSize)
		{
			FrEditorUtil.MsgBox("되도록 기본 컨텐츠 크기(1280x720, 16:9) 상태에서 저장해 주세요.");
			return false;
		}

		if (Selection.activeGameObject.GetComponentInChildren<Rigidbody>(true) != null
				|| Selection.activeGameObject.GetComponentInChildren<Rigidbody2D>(true) != null)
		{
			FrEditorUtil.MsgBox("Rigidboy 또는 Rigidbody2D 컴포넌트를 제거하고 저장해 주세요.");
			return false;
		}

		if (!_CheckAnchoredWidgets())
		{
			if (!FrEditorUtil.ConfirmMsgBox("'UIWidgetAnchorPreupdater'컴포넌트가 없어서 위젯의 미끄러짐 현상이 발생할 수 있습니다. 그래도 저장하시겠습니까?"))
				return false;
		}
		return true;
	}

	// 기타 Prefab 저장시
	static bool _TestGeneralPrefab(GameObject go)
	{
		//// DollModel은 모든 gameObject의 layer가 UI이어야 한다.
		//DollModel doll = go.GetComponent<DollModel>();
		//if (doll)
		//{
		//	Transform[] allTransforms = doll.GetComponentsInChildren<Transform>(true);
		//	foreach (Transform t in allTransforms)
		//		if (t.gameObject.layer != Layers.UI)
		//		{
		//			FrEditorUtil.MsgBox("DollModel은 모든 하위 GameObject가 'UI'Layer여야 합니다.");
		//			return false;
		//		}
		//}

		//다른 체크항목이 있으면 추가할 것.
		return true;
	}
	
	// 씬 저장시(SceneConfig가 있으면 씬으로 본다) 구분 체크사항들
	static bool _TestScene()
	{
		SceneConfig sceneConfig = GameObject.FindFirstObjectByType<SceneConfig>();

		// SceneConfig가 없으면 비표준 씬이므로 어떠한 체크도 안함.
		if (sceneConfig == null)
			return true;
		
		if (!sceneConfig.enabled)
		{
			FrEditorUtil.MsgBox("SceneConfig컴포넌트가 켜져 있어야 합니다.");
			return false;
		}
		if (sceneConfig._sceneId != SceneId.SkillTestScene)
		{
			if (GameObject.FindFirstObjectByType<MainFrame>() != null)
			{
				FrEditorUtil.MsgBox("MainFrame을 제거하고 저장해 주세요.");
				return false;
			}
		}
		

		Camera camera = sceneConfig.GetComponentInChildren<Camera>();
		if (camera != null)
		{
			if (camera.tag != Tags.MainCamera)
			{
				FrEditorUtil.MsgBox("[SceneConfig/Main Camera]의 Tag가 'MainCamera'가 아닙니다. 원본 프리팹에서 Tag를 교정해 주십시오");
				return false;
			}
	
			if (camera.GetComponentInChildren<Animation>() != null)
			{
				FrEditorUtil.MsgBox("[SceneConfig/Main Camera]의 'Animation'컴포넌트(사용하지 않음)를 제거하고 저장해 주시면 감사하겠습니다.");
				return false;
			}
		}
	

		// Default-Material이 있나 검사
		GameObject[] sceneRootObjs = UnityEngine.SceneManagement.SceneManager.GetActiveScene().GetRootGameObjects();
		foreach (GameObject sceneRootObj in sceneRootObjs)
		{
			Renderer[] renderers = sceneRootObj.GetComponentsInChildren<Renderer>(true);
			foreach (Renderer r in renderers)
			{
				if (r.sharedMaterial != null && r.sharedMaterial.name == "Default-Material")
				{
					if (!FrEditorUtil.ConfirmMsgBox("'Default Material'이 포함되어 있습니다(" + FrUtil.GetPathInScene(r.gameObject) + "). 그래도 저장하시겠습니까?"))
						return false;
				}
			}
		}
		return true;
	}

	// 저장하기전 적용해야 할 것들.
	static void _DoProcesses()
	{
		if (_isUiPrefab)
		{
			_FixWidgetsVisibilityTop();

			_FixAnchoredWidgets();
		}
	}

	static void _FixWidgetsVisibilityTop()
	{
#if USE_VISIBILITY_TOP
			// Visibility Top 연결
			UIWidget[] widgets = Selection.activeGameObject.GetComponentsInChildren<UIWidget>(true);
			UIWidget topWidget = widgets.Find(w => w.mIsVisibilityTop == true);
			if (topWidget == null)
			{
				foreach (UIWidget w in widgets)
					w.mVisibilityParent = null;
			}
			else
			{
				foreach (UIWidget w in widgets)
				{
					UIWidget tw = _FindVisibilityTopWidget(w);
					w.mVisibilityParent = tw;
				}
			}
#endif

	}


#if USE_VISIBILITY_TOP
	static UIWidget _FindVisibilityTopWidget(UIWidget widget)
	{
		Transform t = widget.transform.parent;
		while (t != null)
		{
			UIWidget w = t.GetComponent<UIWidget>();
			if (w && w.mIsVisibilityTop)
				return w;
			t = t.parent;
		}
		return null;
	}
#endif

	// 위젯이 Anchor기능으로 인해 미끄러지는 현상을 방지하기 위해
	// Anchor를 사용하는 위젯이 있는지, 아니면 'UIWidgetAnchorPreupdater'컴포넌트가 있는지 검사.
	static bool _CheckAnchoredWidgets()
	{
		// Preupdater가 이미 있으므로 안심.
		if(Selection.activeGameObject.GetComponent<UIWidgetAnchorPreupdater>() != null)
			return true;
		// NestedPrefab은 체크하지 않음
		if (Selection.activeGameObject.GetComponent<PrefabTag>() != null)
			return true;
		// UiCtrl이 아니면 체크하지 않음
		if (Selection.activeGameObject.GetComponent<UiCtrl>() == null)
			return true;
		UIWidget[] widgets = Selection.activeGameObject.transform.GetComponentsInChildren<UIWidget>(true);
		foreach (UIWidget w in widgets)
		{
			if (!w.isAnchored)
				continue;
			// 해상도 대응을 하기 위한(ResolutionAnchor가 있는 GameObject가 타겟인) 위젯은 건너뛴다
			if (_IsAnchoredWithResolutionAnchor(w.topAnchor.target)
				|| _IsAnchoredWithResolutionAnchor(w.bottomAnchor.target)
				|| _IsAnchoredWithResolutionAnchor(w.leftAnchor.target)
				|| _IsAnchoredWithResolutionAnchor(w.rightAnchor.target))
				continue;
			// anchorUpdater필요하므로 경고박스를 유발시킨다.
			return false;
		}
		return true;
	}

	static void _FixAnchoredWidgets()
	{
		// WidgetAnchorUpdater가 있으면 필요한 위젯등록을 자동으로 실행.
		UIWidgetAnchorPreupdater anchorUpdater = Selection.activeGameObject.GetComponent<UIWidgetAnchorPreupdater>();
		if (anchorUpdater != null)
		{
			List<UIWidget> anchoredWidgets = new List<UIWidget>();
			UIWidget[] widgets = Selection.activeGameObject.transform.GetComponentsInChildren<UIWidget>(true);
			foreach (UIWidget w in widgets)
			{
				if (!w.isAnchored)
					continue;
				// 해상도 대응을 하기 위한(ResolutionAnchor가 있는 GameObject가 타겟인) 위젯은 건너뛴다
				if (_IsAnchoredWithResolutionAnchor(w.topAnchor.target)
					|| _IsAnchoredWithResolutionAnchor(w.bottomAnchor.target)
					|| _IsAnchoredWithResolutionAnchor(w.leftAnchor.target)
					|| _IsAnchoredWithResolutionAnchor(w.rightAnchor.target))
					continue;
				// 등록
				anchoredWidgets.Add(w);
			}
			anchorUpdater._widgets = anchoredWidgets.ToArray();
		}
	}

	static bool _IsAnchoredWithResolutionAnchor(Transform w)
	{
		if (w == null)
			return false;
		return (w.GetComponent<ResolutionAnchor>() != null);
	}

}
