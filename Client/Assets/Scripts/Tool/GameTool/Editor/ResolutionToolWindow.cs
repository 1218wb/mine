using UnityEngine;
using UnityEditor;
using System.Collections.Generic;

public class ResolutionToolWindow : EditorWindow
{
	Vector2 _scroll = Vector2.zero;

	[MenuItem("Tools/Resolution Tool")]
	static void StaticInit()
	{
		ResolutionToolWindow wnd = (ResolutionToolWindow)EditorWindow.GetWindow(typeof(ResolutionToolWindow));
		wnd.titleContent = new GUIContent("Resolution Tool");
		wnd.Init();
		wnd.Show();
	}

	void Init()
	{

	}

	void OnEnable()
	{
		EditorApplication.update += UpdateInEditMode;
	}

	void OnDisable()
	{
		EditorApplication.update -= UpdateInEditMode;
	}

	int frameCnt = 0;
	void UpdateInEditMode()
	{
		if ((frameCnt++ % 10) == 0)
		{
			Repaint();

			if (!Application.isPlaying)
			{
				UIAnchor[] anchors = GameObject.FindObjectsByType<UIAnchor>(UnityEngine.FindObjectsSortMode.InstanceID);
				foreach (var anchor in anchors)
					if (anchor != null)
						anchor.DoUpdateOnEditor();
			}
		}
	}
	
	List<string> manualScreenRatioList = new List<string>();
	void OnGUI()
	{
		FrEditorUtil.HelpButtonOnCurrLine("https://docs.google.com/document/d/1QRQCt6HDM0yiDKbcIB9c2EB0uD2sENcLwkmkhrfXO9E");

		EditorGUIUtility.labelWidth = 180;
		
		if (ResolutionSettings.Instance == null)
		{
			GUILayout.Label("ResolutionSettings Instance없음");
			return;
		}

		// 동작모드 강제지정 활성화 여부 및 강제동작모드 설정
		ResolutionManager.enableOverrideOpType = EditorGUILayout.Toggle("강제 동작모드 사용", ResolutionManager.enableOverrideOpType);

		GUI.color = ResolutionManager.enableOverrideOpType ? Color.white : Color.gray;
		if (ResolutionManager.enableOverrideOpType)
			ResolutionManager.overrideOpType = (ResolutionManager.OpType)EditorGUILayout.EnumPopup("강제 동작모드", ResolutionManager.overrideOpType);
		GUI.color = Color.white;

		ResolutionManager._enableResolutionApplyInEditMode = EditorGUILayout.Toggle("편집모드에서 해상도 대응 켜기", ResolutionManager._enableResolutionApplyInEditMode);
		if (ResolutionManager._enableResolutionApplyInEditMode)
		{
			bool flicking = (int)(EditorApplication.timeSinceStartup * 4) % 2 == 0;
			GUI.color = flicking ? Color.yellow : Color.clear;
			GUILayout.Label("지금은 프리팹을 저장하면 안됩니다!!");
			GUI.color = Color.white;
		}
		_DrawManualRatioSelectionMenu();

		ResolutionManager resMgr = ResolutionManager.Instance;
		if (resMgr == null)
		{
			GUILayout.Label("SceneResolution Instance없음");
			return;
		}

		NGUIEditorTools.BeginContents();

		GUILayout.Label(string.Format("동작모드 {0}", resMgr._opType.ToString()), EditorStyles.boldLabel);
		GUILayout.Label(string.Format("현재 화면 크기 {0}x{1} ({2:0.000})", resMgr._currScreenWidth, resMgr._currScreenHeight, (float)resMgr._currScreenWidth / resMgr._currScreenHeight), EditorStyles.boldLabel);

		if (UIRoot.list.Count == 0 || UIRoot.list[0] == null)
		{
			GUILayout.Label("UIRoot Instance없음");
			return;
		}
		UIRoot uiRoot = UIRoot.list[0];

		GUILayout.Label(string.Format("결정된 UI크기 ({0}x{1}, {2:0.000})", uiRoot.manualWidth, uiRoot.manualHeight, (float)uiRoot.manualWidth / uiRoot.manualHeight), EditorStyles.boldLabel);
		GUILayout.Label("뷰포트 컷팅 필요: " + (resMgr._needViewportCut ? "Yes" : "No") + " 수정된 뷰포트 W,H: (" + resMgr._modCamRect.width + ", " + resMgr._modCamRect.height + ")");

		NGUIEditorTools.EndContents();

		//if(GUILayout.Button("Test", GUILayout.Width(100)))
		//{
		//	resMgr.DoUpdate();
		//}
		GUILayout.Space(10);
		_scroll = GUILayout.BeginScrollView(_scroll);
		GUI.changed = false; // 스크롤에 의해 modified 켜지는 걸 막음
		DrawAnchorsInScene();
		GUILayout.EndScrollView();
	}

	void _DrawManualRatioSelectionMenu()
	{
		int sel = 0;
		manualScreenRatioList.Clear();
		manualScreenRatioList.Add("안함");
		foreach (ResolutionDef def in ResolutionSettings.Instance.resolutions)
		{
			if (def.GetEnabled())
			{
				manualScreenRatioList.Add(def.ratioType.ToString());
				if ((int)def.ratioType == ResolutionManager.forceRatioType)
					sel = manualScreenRatioList.Count - 1;
			}
		}
		int selNew = EditorGUILayout.Popup("직접 화면 비율 결정", sel, manualScreenRatioList.ToArray());

		int forceRatioTypeNew = ResolutionManager.forceRatioType;
		if (sel != selNew)
		{
			if (selNew == 0)
				forceRatioTypeNew = -1;
			else
			{
				int counter = 0;
				foreach (ResolutionDef def in ResolutionSettings.Instance.resolutions)
				if (def.GetEnabled())
				{
					if (selNew - 1 == counter)
					{
						forceRatioTypeNew = (int)def.ratioType;
						break;
					}
					counter++;
				}
			}

			if (ResolutionManager.forceRatioType != forceRatioTypeNew)
			{
				ResolutionManager.forceRatioType = forceRatioTypeNew;
				if (ResolutionManager.Instance != null)
				{
					ResolutionManager.Instance.DoUpdate();
					//System.Reflection.Assembly assembly = typeof(UnityEditor.EditorWindow).Assembly;
					//System.Type type = assembly.GetType("UnityEditor.GameView");
					//EditorWindow gameview = EditorWindow.GetWindow(type);
					//gameview.Repaint();
				}
			}
		}

		CameraResolutionAnchor.updateAnchorPerFrameForDeveloper = EditorGUILayout.Toggle("카메라 FOV 매 프레임마다 적용", CameraResolutionAnchor.updateAnchorPerFrameForDeveloper);

	}

	void DrawAnchorsInScene()
	{
		FrEditorUtil.FillRect(new Rect(0, 0, Screen.width, 2), new Color(0, 0, 0, 0.2f), true);

		for (int i = 0; i < ResolutionAnchor.list.Count; i++)
		{
			ResolutionAnchor anchor = ResolutionAnchor.list[i];
			if (anchor == null)
				continue;

			GUILayout.BeginHorizontal();
			string pathInScene = FrUtil.GetPathInScene(anchor.gameObject, false);
			int posUiRoot = pathInScene.IndexOf("UI Root");
			if (posUiRoot != -1)
				pathInScene = pathInScene.Substring(posUiRoot + 7);
			GUILayout.Label(string.Format("[{0}] {1}", i, pathInScene));
			GUILayout.FlexibleSpace();
			GUI.color = Color.green;
			GUILayout.Label(string.Format("{0}{1}{2}{3}{4}{5}",
                IntBitFlags.HasFlag((int)anchor._alignFlags, (int)ResolutionAnchor.AlignFlags.FullScreenWidget) ? "F " : string.Empty,
                IntBitFlags.HasFlag((int)anchor._alignFlags, (int)ResolutionAnchor.AlignFlags.PosTop) ? "T " : string.Empty,
                IntBitFlags.HasFlag((int)anchor._alignFlags, (int)ResolutionAnchor.AlignFlags.PosBottom) ? "B " : string.Empty,
                IntBitFlags.HasFlag((int)anchor._alignFlags, (int)ResolutionAnchor.AlignFlags.PosRight) ? "R " : string.Empty,
                IntBitFlags.HasFlag((int)anchor._alignFlags, (int)ResolutionAnchor.AlignFlags.PosLeft) ? "L " : string.Empty,
                IntBitFlags.HasFlag((int)anchor._alignFlags, (int)ResolutionAnchor.AlignFlags.ScaleFit) ? "S " : string.Empty));
			GUI.color = Color.white;


			GUI.color = anchor._modified ? Color.white : Color.gray;
			bool doSave = GUILayout.Button("저장", GUILayout.Width(40));
			
			if(doSave)
			{
				//anchor._scales = ResolutionAnchorInspector._TryResizeField(anchor._scales, anchor.transform.localScale.x);
				//anchor._positions = ResolutionAnchorInspector._TryResizeField(anchor._positions, new Vector2(anchor.transform.localPosition.x, anchor.transform.localPosition.y));
				//anchor._zPositions = ResolutionAnchorInspector._TryResizeField(anchor._zPositions, anchor.transform.localPosition.z);

				anchor.UpdateAnchor();
				if (Application.isPlaying)
					ResolutionAnchorInspector.SaveToPrefab(anchor);
				anchor._modified = false;
			}
			GUI.color = Color.white;

			if (GUILayout.Button("삭제", GUILayout.Width(40)))
			{
				if (FrEditorUtil.ConfirmMsgBox("ResolutionAnchor를 제거하시겠습니까? PlayMode에서는 Prefab원본에서도 제거됩니다."))
				{
					if (Application.isPlaying)
						ResolutionAnchorInspector.RemoveFromPrefab(anchor);
					Object.DestroyImmediate(anchor, true);
				}
			}
			
			if(GUILayout.Button("추적", GUILayout.Width(40)))
				EditorGUIUtility.PingObject(anchor.gameObject);
			GUILayout.EndHorizontal();
			FrEditorUtil.FillRect(new Rect(0, 0, Screen.width, 2), new Color(0, 0, 0, 0.2f), true);
		}
	}
}