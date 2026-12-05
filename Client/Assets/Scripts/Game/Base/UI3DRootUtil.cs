#define NO_CHECK_LOCALIZE // localize helper툴의 '로컬라이즈 안된 텍스트가 검색'에서 제외시킨다.
using UnityEngine;
using System.Collections;

public class UI3DRootUtil
{
	public static UI3DRoot FindUI3DRoot()
	{
		if (UI3DRoot.Instance != null)
			return UI3DRoot.Instance;

		// Edit mode
		return GameObject.FindFirstObjectByType<UI3DRoot>();
	}
	public static bool CreateUI3DTree()
	{
		// 이미 존재하나
		if (FindUI3DRoot() != null)
			return false;

		// Create UI3DRoot Object
		//--UI3DRoot root = null;
		GameObject rootGo = null;
		{
			rootGo = new GameObject("UI3DRoot", typeof(UI3DRoot));
			//--root = rootGo.GetComponent<UI3DRoot>();
			rootGo.layer = Layers.UI3D;

			//mainFrame._createdAtRunTime = true;
		}

		{
			UIPanel panel = rootGo.AddComponent<UIPanel>();
			panel.renderQueue = UIPanel.RenderQueue.StartAt;
			panel.startingRenderQueue = (int)GuiLayer.World;
			panel.depth = (int)GuiLayer.World;
		}

		// Create Main Camera for UI3D
		{
			Camera cam = NGUITools.AddChild<Camera>(rootGo, false);
			cam.name = "MainCamera for UI3D";
			cam.tag = "MainCamera";
			cam.clearFlags = CameraClearFlags.SolidColor;
			cam.backgroundColor = Color.black;
			cam.cullingMask = -1;
			cam.cullingMask = LayerMasks.UI3D | LayerMasks.Default | LayerMasks.TransparentFX;
			cam.depth = CameraDepth.WorldUiCamera;

			cam.nearClipPlane = 0.1f;
			cam.farClipPlane = 1000f;
			cam.transform.localPosition = new Vector3(0f, 300f, -300f);
			cam.transform.localRotation = Quaternion.Euler(new Vector3(60f, 0f, 0f));
			cam.fieldOfView = 35;

			UICamera uiCam = cam.gameObject.AddComponent<UICamera>();
			uiCam.eventType = UICamera.EventType.UI_3D;
			uiCam.eventReceiverMask = LayerMasks.UI3D;
		}

		// Create UIPanel
		return true;
	}

	// NGUITools.CreateUI를 변형
	public static UIPanel CreateUI(Transform trans, int layer)
	{
		if (layer != Layers.UI3D)
		{
			FrDebug.Error("UI3D 레이어가 아닙니다");
			return null;
		}
		//// Find the existing UI Root
		UI3DRoot root = UI3DRootUtil.FindUI3DRoot();
		if (root == null)
		{
			FrDebug.Error("UI3DRoot 오브젝트를 찾을 수 없습니다");
			return null;
		}
		UIPanel panel = root.GetComponentInChildren<UIPanel>();

		if (trans == null)
			return null;

		// Find the root object
		while (trans.parent != null) trans = trans.parent;

		if (NGUITools.IsChild(trans, panel.transform))
		{
			// Odd hierarchy -- can't reparent
			panel = trans.gameObject.AddComponent<UIPanel>();
		}
		else
		{
			// Reparent this root object to be a child of the panel
			trans.parent = panel.transform;
			trans.localScale = Vector3.one;
			trans.localPosition = Vector3.zero;
			NGUITools.SetChildLayer(panel.cachedTransform, Layers.UI3D);
		}

		return panel;
	}
}
