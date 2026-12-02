using UnityEngine;
using System.Collections;
using System.Collections.Generic;
using System;
#if UNITY_EDITOR
using UnityEditor;
using System.Linq;
#endif

public class GuiUtil
{
	public static UiCtrl InstantiateUi(UiCtrl parentCtrl, UiId uiId, GameObject parentGo, string manualAssetPath = null)
	{
		string prefabPath = (manualAssetPath) == null ? ResourcesPath.GetUiPrefabPath(uiId) : manualAssetPath;
		FrDebug.Assert(String.IsNullOrEmpty(prefabPath) == false);

		UnityEngine.Object asset = FrResources.Instance.Load(prefabPath, typeof(GameObject));

		FrDebug.Assert(asset != null, @"Invalid prefabPath : " + prefabPath);

		GameObject ui = UnityEngine.Object.Instantiate(
			asset,
			Vector3.zero,
			Quaternion.identity) as GameObject;
		FrDebug.Assert(ui != null, @"Fail to Instantiate. prefabPath : " + prefabPath);

		FrDebug.Assert(parentCtrl != null, @"parentCtrl is null. prefabPath : " + prefabPath);
		FrDebug.Assert(parentCtrl.gameObject != null, @"parentCtrl.gameObject is null. prefabPath : " + prefabPath);
		ui.name = asset.name;
		//GameObject newAnchor = SetParent(parent, ui, applyTopmostAnchorScale);
		if (parentCtrl != null && parentCtrl.gameObject == parentGo)
		{
			Transform childrenT = parentGo.transform.Find(@"__children");
			if (childrenT == null)
			{
				childrenT = NGUITools.AddChild(parentGo).transform;
				childrenT.name = @"__children";
			}
			parentGo = childrenT.gameObject;
		}

		ui.transform.parent = parentGo.transform;

		ui.transform.localPosition = Vector3.zero;
		ui.transform.localScale = Vector3.one;

		var uiCtrl = ui.GetComponent<UiCtrl>();
		FrDebug.Assert(uiCtrl != null, @"Invalid uiCtrl. uiName : " + ui.name);

		uiCtrl.uiId = uiId;
		uiCtrl._SetParent(parentCtrl);

#if UNITY_EDITOR
		uiCtrl._guid = AssetDatabase.AssetPathToGUID(FrameworkConst.RESOURCE_ROOT_DIR + prefabPath + @".prefab");
#endif

		uiCtrl.UpdateAllAnchors();

		return uiCtrl;
	}


	/// <summary>
	/// Window의 renderQUeue 및 depth를 GuiLayer에 정렬시킨다.
	/// </summary>
	//static public void AdjustWindowToLayer(UIWindow w, GuiLayer layer)
	//{
	//	UIPanel panel = w.GetComponent<UIPanel>();
	//	if (layer == GuiLayer.Undefined)
	//	{
	//		panel.renderQueue = UIPanel.RenderQueue.Automatic;
	//		panel.startingRenderQueue = (layer == GuiLayer.Undefined) ? ClientViewDefine.BaseRenderQueue : ((int)layer + ClientViewDefine.BaseRenderQueue);
	//		panel.depth = (int)layer;
	//	}
	//	else
	//	{
	//	}
	//	panel.renderQueue = (layer==GuiLayer.Undefined) ? UIPanel.RenderQueue.Automatic : UIPanel.RenderQueue.StartAt;
	//	panel.startingRenderQueue = (layer == GuiLayer.Undefined) ? ClientViewDefine.BaseRenderQueue : ((int)layer + ClientViewDefine.BaseRenderQueue);
	//	panel.depth = (int)layer;
	//}

	/// <summary>
	/// 상위트리에서 UIPanel을 찾는다.
	/// </summary>
	static public UIPanel GetOwnerPanel(Transform transform)
	{
		Transform t = transform;
		while (t != null)
		{
			UIPanel panel = t.GetComponent<UIPanel>();
			if (panel)
				return panel;
			t = t.parent;
		}
		return null;
		// 상위에 UIPanel이 없을리가 없지만 테스트 등의 경우 가능성이 있다. 이 경우 대체 panel을 찾아 준다.
		//UIRoot root = (transform != null) ? NGUITools.FindInParents<UIRoot>(transform.gameObject) : null;
		//if (root == null && UIRoot.list.Count > 0)
		//    root = UIRoot.list[0];
		//if(root = null)
		//    return null;
		//return root.GetComponentInChildren<UIPanel>();
	}

	//static public UIWindow GetOwnerWindow(Transform transform)
	//{
	//	Transform t = transform;
	//	while (t != null)
	//	{
	//		UIWindow w = t.GetComponent<UIWindow>();
	//		if (w)
	//			return w;
	//		t = t.parent;
	//	}
	//	return null;
	//}

	static public void GetScrollViewHorzScrollPos(UIScrollView scrollView, out float scrollSize, out float scrollPos)
	{
		UIPanel panel = scrollView.GetComponent<UIPanel>();
		Vector4 clip = panel.finalClipRegion;
		float extents = clip.z * 0.5f;

		float softnessSize = 0;
		if (panel.clipping == UIDrawCall.Clipping.SoftClip)
			softnessSize = panel.clipSoftness.x;

		scrollSize = extents + softnessSize * 2;
		scrollPos = -scrollView.transform.localPosition.x + softnessSize;
	}

#if UNITY_EDITOR
	static public GuiLayer GetNextGuiLayerValue(GuiLayer value)
	{
		return (from GuiLayer val in Enum.GetValues(typeof(GuiLayer))
				where val > value
				orderby val
				select val).DefaultIfEmpty().First();
	}
#endif

#if UNITY_EDITOR
	static public GuiLayer FindGuiLayerByRenderQueueNo(int renderQueue, bool exact)
	{
		int layerNum = renderQueue - ClientViewDefine.BaseRenderQueue;

		if (exact)
		{
			if (Enum.IsDefined(typeof(GuiLayer), layerNum))
				return (GuiLayer)layerNum;

			return GuiLayer.Undefined;
		}
		else
		{
			GuiLayer prevLayer = GuiLayer.Undefined;
			foreach (GuiLayer layer in Enum.GetValues(typeof(GuiLayer)))
			{
				if (layerNum < (int)layer)
					return prevLayer;
				prevLayer = layer;
			}
			return prevLayer;
		}
	}
#endif

#if UNITY_EDITOR
	static public string BuildGuiLayerDepthRangesString()
	{
		string s = String.Empty;
		foreach (GuiLayer layer in Enum.GetValues(typeof(GuiLayer)))
		{
			GuiLayer nextLayer = GetNextGuiLayerValue(layer);
			s += string.Format(@"{0,-20}", layer.ToString()) + @"\t [" + (int)layer + @" ~ " + (nextLayer == GuiLayer._LastValue ? string.Empty : ((int)nextLayer).ToString()) + @"]";
			s += @"\n";
			if (nextLayer == GuiLayer._LastValue)
				break;
		}
		return s;
	}
#endif


	static public SpringPanel CenterOn(Transform target, UIScrollView view, float fHarfHeight, int nAlign = 0, bool instant = true, SpringPanel.OnFinished _finished = null)
	{
		if (view.panel != null)
		{
			Vector3[] corners = view.panel.worldCorners;
			Vector3 panelCenter = (corners[2] + corners[0]) * 0.5f;
			Vector3 targetLocalPos = target.localPosition;

			if (nAlign == 1)  // top center
			{
				panelCenter = (corners[1] + corners[2]) * 0.5f;

			}
			else if (nAlign == 2) // bottom center
			{
				panelCenter = (corners[0] + corners[3]) * 0.5f;
			}

			if (target != null && view.panel != null)
			{
				Transform panelTrans = view.panel.cachedTransform;

				// y축으로 방향이 + 임 left_top 기준 
				if (nAlign == 1)  // top center
				{
					targetLocalPos.y = targetLocalPos.y + fHarfHeight;

				}
				else if (nAlign == 2) // bottom center
				{
					targetLocalPos.y = targetLocalPos.y - fHarfHeight;
				}
				Vector3 targetPos = panelTrans.TransformPoint(targetLocalPos);

				// Figure out the difference between the chosen child and the panel's center in local coordinates
				Vector3 cp = panelTrans.InverseTransformPoint(targetPos);
				Vector3 cc = panelTrans.InverseTransformPoint(panelCenter);

				Vector3 localOffset = cp - cc;

				localOffset.z = 0f;
				localOffset.x = 0f;

				// Spring the panel to this calculated position
				if (!Application.isPlaying || instant)
				{
					panelTrans.localPosition = panelTrans.localPosition - localOffset;

					Vector4 co = view.panel.clipOffset;
					co.x += localOffset.x;
					co.y += localOffset.y;
					view.panel.clipOffset = co;
					return null;
				}
				else
				{
					SpringPanel panel = SpringPanel.Begin(view.panel.cachedGameObject,
						panelTrans.localPosition - localOffset, 8f);

					if (_finished != null)
					{
						panel.onFinished = _finished;
					}
					return panel;
				}

			}

		}
		return null;
	}


	public static string GetTitleTextFileName(bool secondary = false)
	{
		string filename = @"Event_Title_" + I18N.GetCurrentFileNameSuffix();
		if (secondary)
			filename += ((int)1).ToString();
		return filename;
	}

	public static T CloneYFlippedIfNeeded<T>(T comp, Transform cloneParent) where T : Component
	{
		if (comp == null)
			return null;
		if (GuiManager.Instance.YFlip && comp.transform.parent == null)
		{
			GameObject clone = UnityEngine.Object.Instantiate(comp.gameObject, cloneParent) as GameObject;
			clone.SetActive(false);
			GuiUtil.FlipAllChildrenWidgets(clone.transform);
			return clone.GetComponent<T>();
		}
		return comp;
	}
	public static GameObject CloneYFlippedIfNeeded(GameObject go, Transform cloneParent)
	{
		if (go == null)
			return null;
		if (GuiManager.Instance.YFlip && go.transform.parent == null)
		{
			GameObject clone = UnityEngine.Object.Instantiate(go, cloneParent) as GameObject;
			clone.SetActive(false);
			GuiUtil.FlipAllChildrenWidgets(clone.transform);
			return clone;
		}
		return go;
	}

	public static void FlipAllChildrenWidgets(Transform root)
	{
		flipAllWidgets(root);
		HFlipFlip[] flipflips = root.GetComponentsInChildren<HFlipFlip>(true);
		foreach (HFlipFlip ff in flipflips)
		{
			Vector3 scale = ff.transform.localScale;
			scale.x = -scale.x;
			ff.transform.localScale = scale;
			flipAllWidgets(ff.transform);
		}
	}

	static void flipAllWidgets(Transform root)
	{
		UIWidget[] widgets = root.GetComponentsInChildren<UIWidget>(true);
		foreach (UIWidget w in widgets)
		{
			UILabel label = w as UILabel;
			if (label != null)
			{
				label.localFlip = !label.localFlip;
				continue;
			}
			UIBasicSprite tex = w as UIBasicSprite;
			if (tex != null && tex.HFlipFlip)
			{
				switch (tex.flip)
				{
					case UIBasicSprite.Flip.Nothing:
						tex.flip = UIBasicSprite.Flip.Horizontally;
						break;
					case UIBasicSprite.Flip.Horizontally:
						tex.flip = UIBasicSprite.Flip.Nothing;
						break;
					case UIBasicSprite.Flip.Vertically:
						tex.flip = UIBasicSprite.Flip.Both;
						break;
					case UIBasicSprite.Flip.Both:
						tex.flip = UIBasicSprite.Flip.Vertically;
						break;
				}
			}
		}

	}
}
