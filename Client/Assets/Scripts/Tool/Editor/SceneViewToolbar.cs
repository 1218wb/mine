using UnityEngine;
using UnityEditor;

[InitializeOnLoad]
public class SceneViewToolbar
{
	public bool m_showSceneToolbar = false;

	static public SceneViewToolbar m_instance = new SceneViewToolbar();

	[MenuItem("Tools/Scene Toolbar")]
	static public void CreateToolBar()
	{
		m_instance.Show(true);
		if(SceneView.currentDrawingSceneView)
			SceneView.currentDrawingSceneView.Focus();
	}

	public SceneViewToolbar()
	{
		m_showSceneToolbar = EditorPrefs.GetBool("SceneViewToolbar.showToolBar");
		
		SceneView.duringSceneGui += OnSceneGUI;
		EditorApplication.update += OnUpdate;
		EditorApplication.hierarchyChanged += OnHierarchyWindowChanged;
		if (m_showSceneToolbar)
			Show(true);
	}

	//[MenuItem("Tools/Options/DesignShot Tool/Hide Tool", false, 10)]
	//static public void HideDesignShotTool() { SceneViewToolbar.showDesignShotTool = false; SceneView.lastActiveSceneView.Repaint(); }
	//[MenuItem("Tools/Options/DesignShot Tool/Hide Tool", true, 10)]
	//static public bool HideDesignShotToolCheck() { return SceneViewToolbar.showDesignShotTool; }
	//[MenuItem("Tools/Options/DesignShot Tool/Show Tool", false, 10)]
	//static public void ShowDesignShotTool() { SceneViewToolbar.showDesignShotTool = true; SceneView.lastActiveSceneView.Repaint(); }
	//[MenuItem("Tools/Options/DesignShot Tool/Show Tool", true, 10)]
	//static public bool ShowDesignShotToolCheck() { return !SceneViewToolbar.showDesignShotTool; }
	static int _rightSideToolType = -1;

	public enum RightSideToolType
	{
		Invalid = -1,
		None = 0,
		CenterBeaconCamera,
	}

	public static RightSideToolType rightSideToolType
	{
		get
		{
			if (_rightSideToolType == -1)
				_rightSideToolType = UnityEditor.EditorPrefs.GetInt("RightSideToolType", 0);
			return (RightSideToolType)_rightSideToolType;
		}
		set
		{
			int newVal = (int)value;
			if (_rightSideToolType != newVal)
			{
				_rightSideToolType = newVal;
				UnityEditor.EditorPrefs.SetInt("RightSideToolType", newVal);
			}
		}
	}

	static float _nextDesignShotAlphaUpdateTime;

	//--static int _screenWidth = 0;
	//--static int _screenHeight = 0;
	//--static int _screenSizeRetry = 0;

	//static bool _isSkillTestScene = false;

	static public void OnUpdate()
	{
		//_isSkillTestScene = false;
		//if(rightSideToolType == RightSideToolType.CenterBeaconCamera)
		//{
		//	SceneConfig config = GameObject.FindFirstObjectByType<SceneConfig>();
		//	if (config != null && config._sceneId == SceneId.SkillTestScene)
		//		_isSkillTestScene = true;
		//}
		
		//Camera cam = Camera.main;
		//if (cam == null)
		//{
		//	if (Camera.allCameras.Length > 0)
		//		cam = Camera.allCameras[0];
		//}
		//if (_doCameraFollowEditor && cam != null)
		//{
		//	_OnUpdate_CameraFollowMode();
		//}
		//else if (_doCameraFollowCenterBeacon.value && (!Application.isPlaying/* || _isSkillTestScene*/))
		//{
		//	_OnUpdate_FollowCenterBeacon(cam);
		//}

		//if (rightSideToolType==RightSideToolType.DesignOveray && !EditorApplication.isPlaying && _nextDesignShotAlphaUpdateTime < EditorApplication.timeSinceStartup
		//	&& _needDeginShotAlphaUpdate)
		//{
		//	_nextDesignShotAlphaUpdateTime = (float)EditorApplication.timeSinceStartup + 0.5f;
		//	_needDeginShotAlphaUpdate = false;
		//	_UpdateDesignShotAlpha();

		//}

		
	}

	static void _OnUpdate_CameraFollowMode()
	{
		Camera svcam = SceneView.lastActiveSceneView.camera;
		cameraControllerTransform.position = svcam.transform.position;
		cameraControllerTransform.rotation = SceneView.lastActiveSceneView.rotation;
	}

	static GameObject _dummyCharsRootGo = null;

	static void OnHierarchyWindowChanged()
	{
	}

	public void Show(bool show)
	{
		m_showSceneToolbar = show;
		EditorPrefs.SetBool("SceneViewToolbar.showToolBar", m_showSceneToolbar);
	}

	public static bool OnSceneGUI()
	{
		Event e = Event.current;

		if (m_toolBarRect.xMin > e.mousePosition.x || m_toolBarRect.xMax < e.mousePosition.x || m_toolBarRect.yMin > e.mousePosition.y || m_toolBarRect.yMax < e.mousePosition.y)
			return false;
		OnSceneGUI(null);
		return true;
	}

	public static void OnSceneGUI(SceneView sceneview)
	{
		if (!m_instance.m_showSceneToolbar)
		{
			_doCameraFollowEditor = false;
			return;
		}

		if (m_instance != null)
			m_instance.DrawTool();
	}

	//static private GameObject draggedObj;

	static Rect m_toolBarRect = new Rect(0, 0, 1000, 40);
	Vector2 m_mouseDownPosOffset = Vector2.zero;
	bool m_isDraggingWidgetSortToolBar = false;

	static bool _doCameraFollowEditor = false;
	static bool _minimizeToolbar = false;

	static EditorPrefBool _doCameraFollowCenterBeacon = new EditorPrefBool("SceneViewToolbar.doCameraFollowCenterBeacon");

	static EditorPrefBool _victoryViewMode = new EditorPrefBool("SceneViewToolbar.victoryViewMode");
	static bool victoryViewMode
	{
		get { return _victoryViewMode.value; }
		set { _victoryViewMode.value = value; }
	}

	static EditorPrefInt _centerBeaconCamViewMode = new EditorPrefInt("SceneViewToolbar.centerBeaconCamViewMode");

	static RoomCameraViewMode centerBeaconCamViewMode
	{
		get { return (RoomCameraViewMode)_centerBeaconCamViewMode.value; }
		set { _centerBeaconCamViewMode.value = (int)value; }
	}

	SceneView _sceneView = null;
	bool _camSaveMode = false;
	public void DrawTool()
	{
		_sceneView = SceneView.lastActiveSceneView;

		Vector2 oldBarRectPos = new Vector2(m_toolBarRect.x, m_toolBarRect.y);
		Event e = Event.current;
		
		if (e.type == EventType.MouseDown && e.button == 1)
		{
			FrDebug.Log("MouseDown:" + e.type.ToString());

			m_isDraggingWidgetSortToolBar = m_toolBarRect.Contains(e.mousePosition);
			if (m_isDraggingWidgetSortToolBar)
			{
				m_mouseDownPosOffset = e.mousePosition - new Vector2(m_toolBarRect.x, m_toolBarRect.y);
			}
		}
		else if (e.type == EventType.MouseDrag && e.button == 1 && m_isDraggingWidgetSortToolBar)
		{
			Vector2 pos = e.mousePosition - m_mouseDownPosOffset;
			m_toolBarRect.x = pos.x;
			m_toolBarRect.y = pos.y;
		}
		else if (e.type == EventType.MouseUp && e.button == 1 && m_isDraggingWidgetSortToolBar)
		{
			m_isDraggingWidgetSortToolBar = false;
		}

		m_toolBarRect.x = Mathf.Clamp(m_toolBarRect.x, 0, Mathf.Max(0, Screen.width - m_toolBarRect.width));
		m_toolBarRect.y = Mathf.Clamp(m_toolBarRect.y, 0, Screen.height - m_toolBarRect.height * 2);
		if (oldBarRectPos.x != m_toolBarRect.x || oldBarRectPos.y != m_toolBarRect.y)
		{
			EditorPrefs.SetFloat("SceneViewToolbar.ToolBar.x", m_toolBarRect.x);
			EditorPrefs.GetFloat("SceneViewToolbar.ToolBar.y", m_toolBarRect.y);
		}

		Color oldColor = GUI.color;
		Color oldCColor = GUI.contentColor;

		Handles.BeginGUI();
		GUILayout.BeginArea(m_toolBarRect);

		_DrawToolGUI();

		GUILayout.EndArea();
		Handles.EndGUI(); 

		GUI.color = oldColor;
		GUI.contentColor = oldCColor;

		//if (GUI.changed)
		//	e.Use();
	}

	static bool _settingLoaded = false;
	//--static List<string> _tempTextList = new List<String>();
	static float _toolbarAlpha = 0;

	string[] toolbarAlphaEnum = new string[] { "툴바 투명도", "0.2", "0.4", "0.6", "0.8", "1.0" };
	void _DrawToolGUI()
	{
		Event e = Event.current;

		if (!_settingLoaded)
		{
			_toolbarAlpha = Mathf.Clamp(EditorPrefs.GetFloat("SceneViewToolbar.alpha", 0.6f), 0.2f, 1f);
			_settingLoaded = true;
		}
		/**Rect localRect = new Rect(3, 3, m_toolBarRect.width - 6, m_toolBarRect.height - 6);**/
		GUI.color = new Color(1f, 1f, 1f, _toolbarAlpha);
		GUI.contentColor = Color.white;

		GUILayoutOption h = GUILayout.Height(20);// GUILayout.Height(localRect.height - 4);
		/*GUILayoutOption w = GUILayout.Width(localRect.width / 4.5f);*/
		//GUILayout.BeginVertical();
		//GUILayout.FlexibleSpace();

		GUILayout.BeginHorizontal();
		{
			GUILayout.BeginVertical();
			{
				if (GUILayout.Button("x", GUILayout.Width(20), GUILayout.Height(15)))
				{ Show(false); }
				if (GUILayout.Button(_minimizeToolbar ? ">" : "<", GUILayout.Width(20), GUILayout.Height(20)))
					_minimizeToolbar = !_minimizeToolbar;
			}
			GUILayout.EndVertical();

			GUILayout.BeginVertical(GUILayout.Width(250));
			{
				GUILayout.BeginHorizontal();
				{
					if (e.type == EventType.KeyDown && Event.current.keyCode == KeyCode.LeftControl)
						_camSaveMode = true;
					if (e.type == EventType.KeyUp && Event.current.keyCode == KeyCode.LeftControl)
						_camSaveMode = false;

					if (!_minimizeToolbar)
					{
						Color prevColor = GUI.color;

						GUILayout.BeginVertical();
						{
							GUI.color = _doCameraFollowEditor ? new Color(1, 1, 0, _toolbarAlpha) : new Color(1, 1, 1, _toolbarAlpha);
							if (GUILayout.Button(_doCameraFollowEditor ? "CamSync켜짐" : "CamSync꺼짐", GUILayout.Width(100), h))
								_doCameraFollowEditor = !_doCameraFollowEditor;
							GUI.color = prevColor;


						}
						GUILayout.EndVertical();


						//if (GUILayout.Button("Test", GUILayout.Width(70), h))
						//{
						//	FrDebug.Log("pivot:" + _sceneView.pivot.ToString());
						//	FrDebug.Log("size:" + _sceneView.size);
						//}
						if (GUILayout.Button("UI Cam", GUILayout.Width(70), h))
						{
							SceneView.lastActiveSceneView.in2DMode = true;
							if (UIRoot.list.Count > 0)
							{
								Vector3 wantPos = UIRoot.list[0].transform.position - new Vector3(0, 0, 0);
								//_sceneView.LookAt(wantPos, Quaternion.identity);
								//_sceneView.camera.transform.position = UIRoot.list[0].transform.position - new Vector3(0, 0, -10);

								_sceneView.pivot = wantPos;
								_sceneView.size = 2.5f;
								//FrDebug.Log("Pivot:" + _sceneView.pivot.ToString());
								_sceneView.Repaint();
							}
							//if (isCtrlKeyDown)
							//	_SaveCamPose("UI");
						}

						GUI.color = _camSaveMode ? new Color(0, 1, 1, _toolbarAlpha) : new Color(1, 1, 1, _toolbarAlpha);

						for (int i = 0; i < 5; i++)
						{

							if (GUILayout.Button(string.Format("Cam " + i), GUILayout.Width(60), h))
							{
								if (_camSaveMode)
								{
									if (!SceneView.lastActiveSceneView.in2DMode)
									{
										_SaveCamPose(i.ToString());
									}
								}
								else
								{
									SceneView.lastActiveSceneView.in2DMode = false;
									_RestoreCamPose(i.ToString());
								}
							}
						}
						//GUI.color = prevColor;
					}
				}

				GUILayout.FlexibleSpace();
				GUILayout.EndHorizontal();

				GUILayout.BeginHorizontal();
				{
					if (GUILayout.Button("Edit→Game"))
						_SceneCameraToMainCamera();
					if (GUILayout.Button("Game→Edit"))
						_MainCameraToSceneCamera();

					
					GUILayout.FlexibleSpace();

					EditorGUIUtility.labelWidth = 60;
					// 투명도 Slider대신 드롭박스로 그리는 이유: 입력박스가 있으면 SceneView상의 기즈모 컨트롤이 불가. 해결책 아직 없음 /ukyang
					//float newAlpha = EditorGUILayout.Slider("투명도", _toolbarAlpha, 0.2f, 1f, GUILayout.Width(200)); 
					int newAlphaSel = EditorGUILayout.Popup(0, toolbarAlphaEnum, GUILayout.Width(70));
					if (newAlphaSel != 0)
					{
						_toolbarAlpha = 0.2f * newAlphaSel;
						EditorPrefs.SetFloat("SceneViewToolbar.alpha", _toolbarAlpha);
					}


				}
				GUILayout.EndHorizontal();

			}
			GUILayout.EndVertical();

			GUILayout.BeginVertical(GUILayout.Width(50));
			{
				NGUIEditorTools.BeginContents();
				//FrEditorUtil.FillRect(new Rect(0, 0, 50, 20), new Color(1, 1, 1, _toolbarAlpha));
				GUILayout.Label("오른쪽 툴 선택");
				rightSideToolType = (RightSideToolType)EditorGUILayout.EnumPopup(rightSideToolType, GUILayout.Width(80));
				NGUIEditorTools.EndContents();
			}
			GUILayout.EndVertical();

			GUILayout.BeginVertical();
			{
				//if (!EditorApplication.isPlaying)
				_DrawRightSideTool();
			}
			GUILayout.EndVertical();

			GUILayout.FlexibleSpace();
		}
		GUILayout.EndHorizontal();

		GUILayout.FlexibleSpace();
		//	GUILayout.EndVertical();
		GUI.color = new Color(1, 1, 1, 0.2f);
		GUI.Button(new Rect(0, 0, m_toolBarRect.width, m_toolBarRect.height), "");


	}

	void _DrawRightSideTool()
	{
		GUILayout.BeginHorizontal();

		switch(rightSideToolType)
		{
			case RightSideToolType.CenterBeaconCamera:
				_DrawRightSideTool_CenterBeaconCamera();
				break;
		}
		GUILayout.FlexibleSpace();
		GUILayout.EndHorizontal();
		
	}

	static string[] _camViewModeCaptions = { "Normal", "Control", "Side", "Tactic", "Victory" };
	void _DrawRightSideTool_CenterBeaconCamera()
	{
		GUILayout.BeginVertical();
		GUILayout.BeginHorizontal();

		int viewMode = victoryViewMode ? 4 : (int)centerBeaconCamViewMode;
		int viewModeNew = EditorGUILayout.Popup(viewMode, _camViewModeCaptions, GUILayout.Width(80));
		if(viewModeNew != viewMode)
		{
			if(viewModeNew == 4)
			{
				centerBeaconCamViewMode = RoomCameraViewMode.Normal;
				victoryViewMode = true;
			}
			else
			{
				centerBeaconCamViewMode = (RoomCameraViewMode)viewModeNew;
				victoryViewMode = false;
			}
		}

		//CameraViewUseType newUseType = (CameraViewUseType)EditorGUILayout.EnumPopup(centerBeaconViewUseType, GUILayout.Width(80));
		//if (newUseType != centerBeaconViewUseType)
		//{
		//	centerBeaconViewUseType = newUseType;
		//	// useType에 따라 전투영역이 달라지므로 DummyChars를 다시 생성
		//	if (_dummyCharsRootGo != null)
		//	{
		//		Beacon centerBeacon = _FindCenterBeaconWithSelectedParent();
		//		if (centerBeacon != null)
		//		{
		//			_RemoveDummyChars();
		//			_CreateDummyChars();
		//		}
		//	}
		//}

		Camera cam = Camera.main;
		float fov = (cam == null) ? 0 : cam.fieldOfView;
		GUILayout.Label("FOV:" + (int)fov);// + " " + _screenWidth + "," + _screenHeight);

		GUILayout.EndHorizontal();

		GUILayout.BeginHorizontal();

		Color prevColor = GUI.color;
		GUI.color = _doCameraFollowCenterBeacon.value ? new Color(1, 1, 0, _toolbarAlpha) : new Color(1, 1, 1, _toolbarAlpha);
		//if (GUILayout.Button(_doCameraFollowCenterBeacon.value ? "Cam켜짐" : "Cam꺼짐", GUILayout.Width(80), GUILayout.Height(20)))
		//{
		//	_doCameraFollowCenterBeacon.value = !_doCameraFollowCenterBeacon.value;
		//	if (_doCameraFollowCenterBeacon.value)
		//	{
		//		_prevCenterBeacon = _FindCenterBeaconWithSelectedParent();
		//		if (_prevCenterBeacon == null)
		//			_doCameraFollowCenterBeacon.value = false;
		//		else
		//			_prevCenterBeaconPos = _prevCenterBeacon.transform.position;
		//	}
		//	else
		//		_prevCenterBeacon = null;
		//}
		GUI.color = prevColor;

		
		if (GUILayout.Button("더미캐릭 생성", GUILayout.Width(80)))
		{
			_RemoveDummyChars();
			_CreateDummyChars();
		}
		if (GUILayout.Button("더미캐릭 삭제", GUILayout.Width(80)))
		{
			_RemoveDummyChars();
		}

		GUILayout.EndHorizontal();

		GUILayout.EndVertical();
		
	}

	static void _CreateDummyChars()
	{
		_dummyCharsRootGo = GameObject.Find("DummyChars");
		if (!_dummyCharsRootGo)
		{
			_dummyCharsRootGo = new GameObject("DummyChars");
			_dummyCharsRootGo.hideFlags = HideFlags.DontSave;
		}
		
	}
	static void _RemoveDummyChars()
	{
		GameObject dummyCharsRootGo = GameObject.Find("DummyChars");
		if (dummyCharsRootGo)
			GameObject.DestroyImmediate(dummyCharsRootGo);
	}

	public class Test
	{
		public float val;
	}
	void _SaveCamPose(string id)
	{
		//Camera svcam = SceneView.lastActiveSceneView.camera;
		
		//SceneViewPose pose = new SceneViewPose();
		//pose.SetPosition(_sceneView.pivot);
		//pose.SetRotation(_sceneView.rotation.eulerAngles);
		string json = FrUtil.ObjToJson(CameraUtil.GetSceneViewPose(_sceneView));
		EditorPrefs.SetString("SceneViewToolbar." + SceneLoadingManager.GetSceneNameForEditor() + ".CamPose_" + id, json);
	}
	void _RestoreCamPose(string id)
	{
		//Camera svcam = SceneView.lastActiveSceneView.camera;
		string json = EditorPrefs.GetString("SceneViewToolbar." + SceneLoadingManager.GetSceneNameForEditor() + ".CamPose_" + id, "");
		if(string.IsNullOrEmpty(json))
			return;
		SceneViewPose pose = FrUtil.JsonToObj<SceneViewPose>(json);
		CameraUtil.SetSceneViewPose(_sceneView, pose);
		//_sceneView.pivot = pose.GetPosition();
		//_sceneView.rotation = Quaternion.Euler(pose.GetRotation());
		
		_sceneView.Repaint();
		
	}
	void _ResetCamPose()
	{
	}

	static Transform _cameraControllerTransform = null;

	static Transform cameraControllerTransform
	{
		get
		{
			if (_cameraControllerTransform == null)
			{
				Transform camParent = (Camera.main == null) ? null : Camera.main.transform.parent;

				CameraController controller = null;
				if (camParent != null)
					controller = camParent.GetComponent<CameraController>();

				if (controller == null)
					_cameraControllerTransform = (Camera.main == null) ? null : Camera.main.transform;
				else
					_cameraControllerTransform = controller.transform;
			}
			return _cameraControllerTransform;
		}
	}

	void _SceneCameraToMainCamera()
	{
		Camera svcam = SceneView.lastActiveSceneView.camera;
		CameraController controller = cameraControllerTransform.GetComponent<CameraController>();
		if (controller != null)
		{
			controller.basePosition = svcam.transform.position;
			controller.baseRotation = SceneView.lastActiveSceneView.rotation;
			controller.ClearOffset();
		}
		else
		{
			cameraControllerTransform.position = svcam.transform.position;
			cameraControllerTransform.rotation = SceneView.lastActiveSceneView.rotation;
		}
	}
	void _MainCameraToSceneCamera()
	{
		//_sceneView.pivot = Camera.main.transform.position;

		_sceneView.size = 10;
		_sceneView.pivot = cameraControllerTransform.position + cameraControllerTransform.forward * _sceneView.size;
		_sceneView.rotation = cameraControllerTransform.rotation;
		
		//FrDebug.Log("Size: " + _sceneView.size);
	}

}

