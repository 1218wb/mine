using UnityEditor;
using UnityEngine;
using System.Collections.Generic;
using System.Linq;

/// <summary>
/// HierarchyWindow에 panel depth를 표기해준다.
/// </summary>
[InitializeOnLoad]
public class MyHierarchyIcon
{
	[MenuItem("Tools/Options/HierachyWindow/Hide Panel Icon", false, 10)]
	static public void HidePanelIcon() { MyHierarchyIcon.showPanelIcon = false; EditorApplication.RepaintHierarchyWindow();  }

	[MenuItem("Tools/Options/HierachyWindow/Hide Panel Icon", true, 10)]
	static public bool HidePanelIconCheck() { return MyHierarchyIcon.showPanelIcon; }


	[MenuItem("Tools/Options/HierachyWindow/Show Panel Icon", false, 10)]
	static public void ShowPanelIcon() { MyHierarchyIcon.showPanelIcon = true; EditorApplication.RepaintHierarchyWindow(); }

	[MenuItem("Tools/Options/HierachyWindow/Show Panel Icon", true, 10)]
	static public bool ShowPanelIconCheck() { return !MyHierarchyIcon.showPanelIcon; }
		
	static int _showPanelIcon = -1;
	public static bool showPanelIcon
	{
		get
		{
			if (_showPanelIcon == -1)
				_showPanelIcon = UnityEditor.EditorPrefs.GetInt("showPanelIcon", 1);
			return (_showPanelIcon == 1);
		}
		set
		{
			int newVal = value ? 1 : 0;
			if (_showPanelIcon != newVal)
			{
				_showPanelIcon = newVal;
				UnityEditor.EditorPrefs.SetInt("showPanelIcon", newVal);
			}
		}
	}

	static Texture2D _panelIconS;
	static Texture2D _panelIconA;
	static Texture2D _panelIconE;
	static Texture2D _prefabIcon;

	struct PanelInfo
	{
		public int instId;
		public int depth;
		//public int depthFrom;
		//public int depthOffset;
		public int renderQueueNo;
		public UIPanel.RenderQueue renderQueueType;
		public bool useAnchor;
		public string jobOwner { get; set;  }
	}

	static List<PanelInfo> _panelInfoes = new List<PanelInfo>();
	static HashSet<int> _animatedObjects = new HashSet<int>();
	//static HashSet<int> _nestedPrefabObjects = new HashSet<int>();
	static Dictionary<int, ResolutionAnchor.AlignFlags> _resolutionAnchorObjects = new Dictionary<int, ResolutionAnchor.AlignFlags>();
	static Dictionary<int, UIAnchor.Side> _uiAnchorObjects = new Dictionary<int, UIAnchor.Side>();
	static HashSet<int> _anchorUseWidgets = new HashSet<int>();
	static HashSet<int> _hierarchyHighlighters = new HashSet<int>();
	static float _lastLazyUpdateTime = 0;

	//static BetterList<int> _objectsHasPanelInChildren = new BetterList<int>();
	static MyHierarchyIcon()
	{
		// Init
		_panelIconS = AssetDatabase.LoadAssetAtPath("Assets/Scripts/Tool/EditorAssets/icon_panel_s.png", typeof(Texture2D)) as Texture2D;
		_panelIconE = AssetDatabase.LoadAssetAtPath("Assets/Scripts/Tool/EditorAssets/icon_panel_e.png", typeof(Texture2D)) as Texture2D;
		_panelIconA = AssetDatabase.LoadAssetAtPath("Assets/Scripts/Tool/EditorAssets/icon_panel_a.png", typeof(Texture2D)) as Texture2D;
		_prefabIcon = AssetDatabase.LoadAssetAtPath("Assets/Scripts/Tool/EditorAssets/icon_nestedPrefab.png", typeof(Texture2D)) as Texture2D;
		
		EditorApplication.update += OnUpdate;
		EditorApplication.hierarchyWindowItemOnGUI += OnHierarchyWindowItemOnGUI;
		EditorApplication.hierarchyChanged += OnHierarchyWindowChanged;

		OnHierarchyWindowChanged();
	}

	static void OnHierarchyWindowChanged()
	{
		_animatedObjects.Clear();
		//_nestedPrefabObjects.Clear();
		_resolutionAnchorObjects.Clear();
		_uiAnchorObjects.Clear();
		_anchorUseWidgets.Clear();
		_hierarchyHighlighters.Clear();

		if (showPanelIcon == false)
			return;

		Animation[] animations = FindObjectsOfTypeAll<Animation>();// GameObject.FindObjectsByType<Animation>(UnityEngine.FindObjectsSortMode.InstanceID);
		foreach (Animation anim in animations)
		{
			if (anim == null)
				continue;
			AnimationClip[] clips = AnimationUtility.GetAnimationClips(anim.gameObject);
			foreach (AnimationClip clip in clips)
			{
				if (clip == null)
					continue;
				EditorCurveBinding[] curves = AnimationUtility.GetCurveBindings(clip);
				//AnimationClipCurveData[] curves = AnimationUtility.GetAllCurves(clip, true);

				foreach (var curveData in curves)
				{
					Transform tAnimatedChild = anim.gameObject.transform.Find(curveData.path);
					if (tAnimatedChild != null)
						_animatedObjects.Add(tAnimatedChild.gameObject.GetInstanceID());
				}
			}
		}
		//PrefabTag[] prefabTags = FindObjectsOfTypeAll<PrefabTag>();//GameObject.FindObjectsByType<PrefabTag>(UnityEngine.FindObjectsSortMode.InstanceID);
		//foreach (PrefabTag tag in prefabTags)
		//{
		//	_nestedPrefabObjects.Add(tag.gameObject.GetInstanceID());
		//}

		ResolutionAnchor[] anchors = FindObjectsOfTypeAll<ResolutionAnchor>();//GameObject.FindObjectsByType<ResolutionAnchor>(UnityEngine.FindObjectsSortMode.InstanceID);
		foreach (ResolutionAnchor anchor in anchors)
		{
			_resolutionAnchorObjects.Add(anchor.gameObject.GetInstanceID(), anchor._alignFlags);
		}
		UIAnchor[] uiAnchors = FindObjectsOfTypeAll<UIAnchor>();//GameObject.FindObjectsByType<ResolutionAnchor>(UnityEngine.FindObjectsSortMode.InstanceID);
		foreach (UIAnchor anchor in uiAnchors)
		{
			_uiAnchorObjects.Add(anchor.gameObject.GetInstanceID(), anchor.side);
		}
		UIWidget[] widgets = FindObjectsOfTypeAll<UIWidget>();//GameObject.FindObjectsByType<UIWidget>(UnityEngine.FindObjectsSortMode.InstanceID);
		foreach (UIWidget widget in widgets)
		{
			if (_WidgetUseAnchor(widget))
				_anchorUseWidgets.Add(widget.gameObject.GetInstanceID());
		}
		HierarchyHighlighter[] highlighters = FindObjectsOfTypeAll<HierarchyHighlighter>();
		foreach (HierarchyHighlighter hh in highlighters)
			_hierarchyHighlighters.Add(hh.gameObject.GetInstanceID());

	}

	static void OnUpdate()
	{
        if (EditorApplication.timeSinceStartup > _lastLazyUpdateTime + 1f)
        {
            _lastLazyUpdateTime = (float)EditorApplication.timeSinceStartup;
            _OnLazyUpdate();
            
        }
	}

    static void _OnLazyUpdate()
    {
        bool refreshWindow = false;

		// 패널 수가 아예 다르다. 정보를 다시 구축
        if (_panelInfoes.Count != UIPanel.list.Count)
        {
            _panelInfoes.Clear();
            foreach (UIPanel panel in UIPanel.list)
            {
                if (panel == null)
                    continue;
                PanelInfo info = new PanelInfo();
                info.instId = panel.gameObject.GetInstanceID();
                info.depth = panel.depth;
                info.renderQueueNo = panel.startingRenderQueue;
                info.renderQueueType = panel.renderQueue;
				info.useAnchor = _PanelUseAnchor(panel);
				info.jobOwner = null;
                _panelInfoes.Add(info);
            }
            refreshWindow = true;
        }
        else
        {
			// 패널싸이즈가 같다. 패널 하나하나 비교
            for (int i = 0; i < _panelInfoes.Count; i++)
            {
                PanelInfo info = _panelInfoes[i];
                UIPanel panel = UIPanel.list[i];
                if (panel == null)
                    continue;
                if (panel.gameObject.GetInstanceID() != info.instId
					|| panel.depth != info.depth || panel.startingRenderQueue != info.renderQueueNo || panel.renderQueue != info.renderQueueType || _PanelUseAnchor(panel) != info.useAnchor)
                {
					// 패널 정보가 다르다. 정보 갱신.
                    refreshWindow = true;

                    info.instId = panel.gameObject.GetInstanceID();
                    info.depth = panel.depth;
                    info.renderQueueNo = panel.startingRenderQueue;
                    info.renderQueueType = panel.renderQueue;
					info.useAnchor = _PanelUseAnchor(panel);
                    _panelInfoes[i] = info;
                }
            }
        }

        if (refreshWindow)
            EditorApplication.RepaintHierarchyWindow();
    }
	//static void CollectHierarchicalParentGameObjects(GameObject go)
	//{
	//	Transform t = go.transform;
	//	while(true)
	//	{
	//		Transform parent = t.parent;
	//		if (parent == null) break;
	//		t = parent;
	//		_objectsHasPanelInChildren.Add(parent.gameObject.GetInstanceID());
	//	}
	//}

	static string temp;

	static void OnHierarchyWindowItemOnGUI(int instanceID, Rect selectionRect)
	{
		//_lastLazyUpdateTime = (float)EditorApplication.timeSinceStartup;
		if (Event.current.type != EventType.Repaint)
			return;

		if (showPanelIcon == false)
			return;

		bool isPanelUseAnchor = false;

		GameObject itemGo = null;

		if (_hierarchyHighlighters.Contains(instanceID) && !Selection.instanceIDs.Contains(instanceID))
		{
			itemGo = EditorUtility.InstanceIDToObject(instanceID) as GameObject;
			HierarchyHighlighter hh;
			if (itemGo != null && (hh = itemGo.GetComponent<HierarchyHighlighter>()) != null)
			{
				GUI.backgroundColor = HierarchyHighlighter.TypeColors[(int)hh._type];
				GUI.Box(selectionRect, "", EditorStyles.toolbar);
				GUI.backgroundColor = Color.white;
			}
		}

		bool panelDepthHasDrawn = false;

		{
			int rightOffset = 38;// 70;
			Rect rc = new Rect(selectionRect);
			rc.x = rc.x + rc.width - rightOffset - 10;
			rc.y += 4;
			rc.width = 13;

			Rect rc2 = new Rect(selectionRect);
			rc2.x = rc2.x + rc2.width - rightOffset;
			rc2.width = 200;

			//bool found = false;
			for (int i = 0; i < _panelInfoes.Count; i++)
			{
				PanelInfo info = _panelInfoes[i];
				if (info.instId == instanceID)
				{
					if (info.renderQueueType == UIPanel.RenderQueue.StartAt)
						GUI.Label(rc, _panelIconS);
					else if (info.renderQueueType == UIPanel.RenderQueue.Automatic)
						GUI.Label(rc, _panelIconA);
					else
						GUI.Label(rc, _panelIconE);

					//GUI.Label(rc2, info.depthOffset == 0 ? info.depthFrom.ToString() : string.Format("{0}{1:+#;-#;+0}", info.depthFrom, info.depthOffset), EditorStyles.miniLabel);
					GUI.Label(rc2, info.depth.ToString(), miniLabelStyle);
					panelDepthHasDrawn = true;

					if (info.jobOwner != null)
					{
						Color oldColor = GUI.color;
						GUI.color = /*(info.jobOwner == JobToolUtil._userName.value) ? Color.yellow :*/ new Color(1, 0.5f, 1);
						Rect rc3 = new Rect(selectionRect);
						rc3.xMax = selectionRect.xMin - 10;
						rc3.xMin = rc3.xMax - selectionRect.width;
						GUI.Label(rc3, "[" + info.jobOwner + "]", rightAlignStyle);
						GUI.color = oldColor;
					}
					if(info.useAnchor)
						isPanelUseAnchor = true;
					//found = true;

					break;
				}
			}
		}

		//if (!found)
		//{
		//	GameObject go = EditorUtility.InstanceIDToObject(instanceID) as GameObject;
		//	if (go_objectsHasPanelInChildren.Contains(instanceID))
		//		GUI.Label(r, _panelIconE);
		//}

		if (_animatedObjects.Contains(instanceID))
		{
			Rect rc = new Rect(selectionRect);

			rc.x -= 6;
			Color oldColor = GUI.color;
			GUI.color = Color.yellow;
			GUI.Label(rc, "●", leftAlignStyle);
			GUI.color = oldColor;
		}

		if(!itemGo)
			itemGo = EditorUtility.InstanceIDToObject(instanceID) as GameObject;

		if(itemGo && PrefabUtility.GetNearestPrefabInstanceRoot(itemGo) == itemGo)
		{
			if (PrefabUtility.GetOutermostPrefabInstanceRoot(itemGo) != itemGo)
			{
				Object asset = PrefabUtility.GetCorrespondingObjectFromOriginalSource(itemGo);
				if (asset && asset != itemGo)
				{
					//int width = 200;
					Rect rc2 = selectionRect;
					if (panelDepthHasDrawn)
						rc2.width -= 50;
					//rc2.x = rc2.x + rc2.width - width;
					//rc2.width = width;
					temp = string.Format("({0})", asset.name);
					GUI.color = new Color(1, 1, 1, 0.5f);
					GUI.Label(rc2, temp, rightAlignStyle);
					GUI.color = Color.white;
				}
			}
			
		}
		//if (_nestedPrefabObjects.Contains(instanceID))
		//{
		//	Rect rc = new Rect(selectionRect);
		//	rc.y = rc.y + 5;
		//	rc.x = rc.x + rc.width - 56;

		//	rc.height = 10;
		//	rc.width = 10;

		//	GUI.Label(rc, _prefabIcon);
		//}

		ResolutionAnchor.AlignFlags alignFlags;
		bool isResolutionAnchor = _resolutionAnchorObjects.TryGetValue(instanceID, out alignFlags);
		UIAnchor.Side anchorSide;
		bool isUiAnchor = _uiAnchorObjects.TryGetValue(instanceID, out anchorSide);
		bool isWidgetUsingAnchor = _anchorUseWidgets.Contains(instanceID);

		if(isResolutionAnchor || isWidgetUsingAnchor || isPanelUseAnchor || isUiAnchor)
		{
			Rect rc = new Rect(selectionRect);
			rc.xMax  = selectionRect.xMin - 10;
			rc.xMin = rc.xMax - selectionRect.width;

			Color oldColor = GUI.color;
			GUI.color = Color.green;

			string label = string.Empty;
			if (isResolutionAnchor)
			{
    //            label = string.Format("{0}{1}{2}{3}{4}{5}{6}{7}",
				// IntBitFlags.HasFlag((int)alignFlags, (int)ResolutionAnchor.AlignFlags.PositionList) ? "P" : string.Empty,
				//IntBitFlags.HasFlag((int)alignFlags, (int)ResolutionAnchor.AlignFlags.PosTop) ? "T" : string.Empty,
    //            IntBitFlags.HasFlag((int)alignFlags, (int)ResolutionAnchor.AlignFlags.PosBottom) ? "B" : string.Empty,
    //            IntBitFlags.HasFlag((int)alignFlags, (int)ResolutionAnchor.AlignFlags.PosRight) ? "R" : string.Empty,
    //            IntBitFlags.HasFlag((int)alignFlags, (int)ResolutionAnchor.AlignFlags.PosLeft) ? "L" : string.Empty,
    //            IntBitFlags.HasFlag((int)alignFlags, (int)ResolutionAnchor.AlignFlags.ScaleList) ? "S" : string.Empty,
    //            IntBitFlags.HasFlag((int)alignFlags, (int)ResolutionAnchor.AlignFlags.FullScreenWidget) ? "F" : string.Empty,
    //            (isWidgetUsingAnchor || isPanelUseAnchor) ? "a" : string.Empty);
				label = string.Format("{0}{1}{2}{3}{4}{5}{6}",
				 IntBitFlags.HasFlag((int)alignFlags, (int)ResolutionAnchor.AlignFlags.PosTop) ? "T" : string.Empty,
				 IntBitFlags.HasFlag((int)alignFlags, (int)ResolutionAnchor.AlignFlags.PosBottom) ? "B" : string.Empty,
				 IntBitFlags.HasFlag((int)alignFlags, (int)ResolutionAnchor.AlignFlags.PosRight) ? "R" : string.Empty,
				 IntBitFlags.HasFlag((int)alignFlags, (int)ResolutionAnchor.AlignFlags.PosLeft) ? "L" : string.Empty,
				 IntBitFlags.HasFlag((int)alignFlags, (int)ResolutionAnchor.AlignFlags.ScaleFit) ? "S" : string.Empty,
				 IntBitFlags.HasFlag((int)alignFlags, (int)ResolutionAnchor.AlignFlags.FullScreenWidget) ? "F" : string.Empty,
				 (isWidgetUsingAnchor || isPanelUseAnchor) ? "a" : string.Empty);
				GUI.Label(rc, label, rightAlignStyle);
			}
			
			if (isWidgetUsingAnchor || isPanelUseAnchor)
			{
				GUI.color = Color.magenta;
				label = "▤";
				GUI.Label(rc, label, rightAlignStyle);
			}

			if(isUiAnchor)
			{
				rc.x -= 10;
				GUI.color = Color.magenta;
				switch(anchorSide)
				{
					case UIAnchor.Side.BottomLeft: label = "BL";  break;
					case UIAnchor.Side.Left: label = "L"; break;
					case UIAnchor.Side.TopLeft: label = "TL"; break;
					case UIAnchor.Side.Top: label = "T"; break;
					case UIAnchor.Side.TopRight: label = "TR"; break;
					case UIAnchor.Side.Right: label = "R"; break;
					case UIAnchor.Side.BottomRight: label = "BR"; break;
					case UIAnchor.Side.Bottom: label = "B"; break;
					case UIAnchor.Side.Center: label = "C"; break;
				}
				GUI.Label(rc, label, rightAlignStyle);
			}
			

			
			GUI.color = oldColor;
		}
		

	}


	static GUIStyle rightAlignStyle
	{
		get
		{
			GUIStyle style = new GUIStyle(UnityEditorInternal.InternalEditorUtility.HasPro() ? EditorStyles.label : EditorStyles.whiteLabel);
			style.alignment = TextAnchor.MiddleRight;
			return style;
		}
	}
	static GUIStyle leftAlignStyle
	{
		get
		{
			GUIStyle style = new GUIStyle(UnityEditorInternal.InternalEditorUtility.HasPro() ? EditorStyles.label : EditorStyles.whiteLabel);
			style.alignment = TextAnchor.MiddleLeft;
			return style;
		}
	}
	static GUIStyle miniLabelStyle
	{
		get
		{
			return UnityEditorInternal.InternalEditorUtility.HasPro() ? EditorStyles.miniLabel : EditorStyles.whiteMiniLabel; 
		}
		
	}
	static bool _PanelUseAnchor(UIPanel panel)
	{
		return panel.bottomAnchor.target != null || panel.topAnchor.target != null || panel.leftAnchor.target != null || panel.rightAnchor.target != null;
	}
	static bool _WidgetUseAnchor(UIWidget widget)
	{
		return widget.bottomAnchor.target != null || widget.topAnchor.target != null || widget.leftAnchor.target != null || widget.rightAnchor.target != null;
	}

	static T[] FindObjectsOfTypeAll<T>() where T : Component
	{
		return Resources.FindObjectsOfTypeAll<T>();
			////.Cast<T>()
			//// Only get objects from the active scene.
			//.Where(comp => comp.gameObject.scene == UnityEngine.SceneManagement.SceneManager.GetActiveScene())
			//// Ignore hidden objects.
			//.Where(comp => (comp.gameObject.hideFlags & HideFlags.HideInHierarchy) != HideFlags.HideInHierarchy).ToArray();
	}
}