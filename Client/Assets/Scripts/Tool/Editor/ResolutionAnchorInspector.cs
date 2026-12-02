#pragma warning disable 0618 // obsolete feature
using UnityEngine;
using UnityEditor;
using System.Collections;
using System.Linq;

[CustomEditor(typeof(ResolutionAnchor))]
public class ResolutionAnchorInspector : Editor
{
	ResolutionAnchor _target;
	ResolutionManager _resMgr;
	ResolutionSettings _settings;
	//ScreenRatioType _currRatioType;

	// 인스펙터에서는 편의상 ScreenRatioType 순서 보다는 비율순으로 나열되어 있는 ResolutionSettings의 엔트리 순으로 나열해준다.
	int[] _sortedRatioTypes = new int[(int)ScreenRatioType._NumOfTypes];
		
	void OnEnable()
	{
		EditorApplication.update += UpdateInEditMode;
	}

	void OnDisable()
	{
		EditorApplication.update -= UpdateInEditMode;
	}

	//ScreenRatioType _prevRatioType = ResolutionManager.DefaultScreenRatioType;
	void UpdateInEditMode()
	{
		//ResolutionManager resMgr = ResolutionManager.Instance;
		//if (resMgr != null && resMgr._currRatioType != _prevRatioType)
		//{
		//	_prevRatioType = resMgr._currRatioType;
		//	Repaint();
		//}
	}

	public override void OnInspectorGUI()
	{
		_target = target as ResolutionAnchor;
		_resMgr = ResolutionManager.Instance;
		_settings = ResolutionSettings.Instance;

		
		
		if (_resMgr == null)
		{
			GUILayout.Label("ResolutionManager Instance가 없습니다");
			return;
		}

		//_currRatioType = _resMgr._currRatioType;

		int counter = 0;
		for (int i = 0; i < ResolutionSettings.Instance.resolutions.Length; i++)
		{
			ResolutionDef resolutionDef = ResolutionSettings.Instance.resolutions[i];
			_sortedRatioTypes[counter] = resolutionDef.GetEnabled() ? (int)resolutionDef.ratioType : -1;
			counter++;
		}
		for (int i = counter; i < (int)ScreenRatioType._NumOfTypes; i++)
		{
			_sortedRatioTypes[counter] = -1;
		}
		
		_DrawInspector();

		if (GUI.changed)
			FrUtil.SetDirty(_target);
	}

	void _DrawInspector()
	{
		if(_target._posFromTop != 0)
		{
			_target._topOfs = new AnchorOffset(0, Mathf.RoundToInt(_target._posFromTop));
			_target._posFromTop = 0;
		}
		if (_target._posFromBottom != 0)
		{
			_target._bottomOfs = new AnchorOffset(0, Mathf.RoundToInt(_target._posFromBottom));
			_target._posFromBottom = 0;
		}

		GUILayout.BeginHorizontal();
		//GUILayout.BeginVertical(GUILayout.Width(100));
		//GUI.color = _target._modified ? Color.white : Color.gray;
		GUILayout.BeginHorizontal();
		bool doSave = GUILayout.Button("앵커값 갱신(비율만)", GUILayout.Width(150));
		bool doSave2 = GUILayout.Button("앵커값 갱신(오프셋만)", GUILayout.Width(150));
		GUILayout.EndHorizontal();
		//GUI.color = Color.white;

		bool doRemove = false;
		if(Application.isPlaying)
			doRemove = GUILayout.Button("제거");
		GUILayout.EndHorizontal();

		if(doSave||doSave2)
		{
			_target.UpdateAnchor(true, doSave2);
			_target._modified = false;
			if(Application.isPlaying)
				SaveToPrefab(_target);
		}
		if (doRemove)
		{
			if (FrEditorUtil.ConfirmMsgBox("ResolutionAnchor를 제거하시겠습니까? PlayMode에서는 Prefab원본에서도 제거됩니다."))
			{
				if (!RemoveFromPrefab(_target))
				{
					FrEditorUtil.MsgBox("프리팹 원본에서 ResolutionAnchor를 찾을 수 없습니다");
					return;
				}
				Object.DestroyImmediate(_target, true);
				GUI.changed = false; // SetDirty가 호출되지 않게.
				return;
			}
		}
		//GUILayout.EndVertical();
		//GUILayout.BeginVertical();
		if (Application.isPlaying)
			EditorGUILayout.HelpBox("PlayMode에서는 Prefab원본에셋에 직접 저장됩니다.", MessageType.Info);
		else
			EditorGUILayout.HelpBox("EditMode에서는 Prefab인스턴스에 저장됩니다.\n'Apply'를 따로 하셔야 합니다.", MessageType.Info);
		//GUILayout.EndVertical();
		

		_DrawAlignItem("풀스크린 정렬", ResolutionAnchor.AlignFlags.FullScreenWidget);
		_DrawAlignItem("◀왼쪽 정렬", ResolutionAnchor.AlignFlags.PosLeft);
		_DrawAlignItem("▶오른쪽 정렬", ResolutionAnchor.AlignFlags.PosRight);
		_DrawAlignItem("▲위쪽 정렬", ResolutionAnchor.AlignFlags.PosTop);
		_DrawAlignItem("▼아랫쪽 정렬", ResolutionAnchor.AlignFlags.PosBottom);
		_DrawAlignItem("스케일 맞춤", ResolutionAnchor.AlignFlags.ScaleFit);
		//_DrawAlignItem("스케일 목록", ResolutionAnchor.AlignFlags.ScaleList);
		//_DrawAlignItem("포지션 목록", ResolutionAnchor.AlignFlags.PositionList);
		//_DrawAlignItem("Z포지션 목록", ResolutionAnchor.AlignFlags.ZPositionList);

		GUILayout.Space(10);
		_target._supressZScaling = GUILayout.Toggle(_target._supressZScaling, "Z스케일링 끄기(문제가 있는 경우 사용)");

		//GUILayout.BeginHorizontal();
		//{
		//	bool oldHas = BitFlags.HasFlag(_target._alignFlags, ResolutionAnchor.AlignFlags.Scale);
		//	bool newHas = EditorGUILayout.Toggle("Scale", oldHas);
		//	if (oldHas != newHas)
		//	{
		//		if (newHas)
		//			BitFlags.SetFlag(ref _target._alignFlags, ResolutionAnchor.AlignFlags.Scale);
		//		else
		//			BitFlags.ClearFlag(ref _target._alignFlags, ResolutionAnchor.AlignFlags.Scale);
		//		_target.UpdateAnchorValues();
		//	}
		//	_target._posFromTop = EditorGUILayout.FloatField(_target._posFromTop);
		//}
		//GUILayout.EndHorizontal();

		//_target._alignFlags = (ResolutionAnchor.AlignFlags)EditorGUILayout.EnumPopup(_target._alignFlags);


		//ScreenRatioType currRatioType = _resMgr._currRatioType;

		//_TryCreateArray();

		//if (BitFlags.HasFlag(_target._alignFlags, ResolutionAnchor.AlignFlags.ScaleList))
		//	_DrawScaleList();

		//for (int i = 0; i < (int)ScreenRatioType._NumOfTypes; i++)
		//{
		//	int defIdx = _settings.resolutions.FindIndex(r => (int)r.ratioType == i && r.enabled);
		//	if (defIdx == -1)
		//		continue;

		//	if (i == (int)currRatioType)
		//		FrEditorUtil.FillRect(new Rect(0, 1, Screen.width, 20), new Color(1, 1, 0, 0.2f));

		//	GUILayout.BeginHorizontal();
		//	{
		//		GUILayout.Label(((ScreenRatioType)i).ToString(), GUILayout.Width(100));
		//		GUI.color = _target._useFlags[i] ? Color.white : Color.gray;
		//		_target._positions[i].x = EditorGUILayout.FloatField(_target._positions[i].x);
		//		_target._positions[i].y = EditorGUILayout.FloatField(_target._positions[i].y);
		//		_target._positions[i].z = EditorGUILayout.FloatField(_target._positions[i].z);
		//		GUI.color = Color.white;
		//		bool doUse = GUILayout.Button("사용", GUILayout.Width(80));
		//		bool doUnuse = GUILayout.Button("제거", GUILayout.Width(80));
		//		if (doUse)
		//			_RegisterCurrValue();
		//		if (doUnuse)
		//			_MarkUnuse();
		//	}
		//	GUILayout.EndHorizontal();
		//}

	}

	void _DrawAlignItem(string name, ResolutionAnchor.AlignFlags flag)
	{
        bool oldHas = IntBitFlags.HasFlag((int)_target._alignFlags, (int)flag);
		bool newHas = oldHas;

		EditorGUIUtility.labelWidth = 20;
		//EditorGUIUtility.fieldWidth = 200;

		GUILayout.BeginHorizontal();
		{
			// 체크박스 컬럼
			GUILayout.BeginVertical(GUILayout.Width(100));
			{
				//GUILayout.BeginHorizontal();
				{
					newHas = GUILayout.Toggle(oldHas, name);
					if (oldHas != newHas)
					{
						bool canSet = true;
						if (newHas && flag == ResolutionAnchor.AlignFlags.FullScreenWidget)
						{
							UIWidget widget = _target.GetComponent<UIWidget>();
							if (widget == null)
							{
								canSet = false;
								FrEditorUtil.MsgBox("FullScreenAnchor는 위젯이 필요합니다.");
							}
							else
							{
								Vector2 curSize = _resMgr.CurrentContentSize;
								widget.width = (int)curSize.x;
								widget.height = (int)curSize.y;
							}
						}

						if (flag == ResolutionAnchor.AlignFlags.PosLeft)
							allocAnchorOffset(newHas, ref _target._leftOfs);
						if (flag == ResolutionAnchor.AlignFlags.PosTop)
							allocAnchorOffset(newHas, ref _target._topOfs);
						if (flag == ResolutionAnchor.AlignFlags.PosRight)
							allocAnchorOffset(newHas, ref _target._rightOfs);
						if (flag == ResolutionAnchor.AlignFlags.PosBottom)
							allocAnchorOffset(newHas, ref _target._bottomOfs);

						if (newHas)
                        {
                            if (canSet)
                            {
                                uint tempFlag = (uint)_target._alignFlags;
                                IntBitFlags.SetFlag(ref tempFlag, (int)flag);
                                _target._alignFlags = (ResolutionAnchor.AlignFlags)tempFlag;
                            }
                        }
                        else
                        {
                            uint tempFlag = (uint)_target._alignFlags;
                            IntBitFlags.ClearFlag(ref tempFlag, (int)flag);
                            _target._alignFlags = (ResolutionAnchor.AlignFlags)tempFlag;
                        }

						_target.UpdateAnchor();
					}
				}
				//GUILayout.FlexibleSpace();
				//GUILayout.EndHorizontal();
			}
			GUILayout.EndVertical();

			// 값 출력 컬럼

			GUILayout.BeginVertical();
			if (newHas)
			{
				GUILayout.BeginHorizontal();
				switch (flag)
				{
					case ResolutionAnchor.AlignFlags.PosLeft:
						editAnchorOffset(_target._leftOfs);
						break;
					case ResolutionAnchor.AlignFlags.PosTop:
						editAnchorOffset(_target._topOfs);
						break;
					case ResolutionAnchor.AlignFlags.PosRight:
						editAnchorOffset(_target._rightOfs);
						break;
					case ResolutionAnchor.AlignFlags.PosBottom:
						editAnchorOffset(_target._bottomOfs);
						break;
					case ResolutionAnchor.AlignFlags.ScaleFit:
						//GUILayout.Label(name);
						editOrigScale();
						break;
					//case ResolutionAnchor.AlignFlags.PositionList:
					//	//GUILayout.Label(name);
					//	_DrawPositionList();
					//	break;
					//case ResolutionAnchor.AlignFlags.ZPositionList:
					//	//GUILayout.Label(name);
					//	_DrawZPositionList();
					//	break;
					case ResolutionAnchor.AlignFlags.FullScreenWidget:
						break;
					default:
						FrDebug.Error("Unhandled flag:" + flag);
						break;
				}
				GUILayout.EndHorizontal();
			}
			GUILayout.EndVertical();
			
		}
		GUILayout.EndHorizontal();
	}

	void allocAnchorOffset(bool mode, ref AnchorOffset ofs)
	{
		if (mode)
		{
			ofs = new AnchorOffset(0, 0);
			_target.UpdateAnchor();
		}
		else
			ofs = null;
	}

	void editAnchorOffset(AnchorOffset ofs)
	{
		if (ofs == null)
			return;
		var rel = EditorGUILayout.FloatField("%", ofs.Rel);
		if (rel != ofs.Rel)
		{
			ofs.Rel = rel;
			_target.UpdateResolutionAnchorForce();
		}
		var abs = EditorGUILayout.IntField("+", ofs.Abs);
		if (abs != ofs.Abs)
		{
			ofs.Abs = abs;
			_target.UpdateResolutionAnchorForce();
		}
	}

	public static T[] _TryResizeField<T>(T[] array, T defaultVal)
	{
		int numRatioTypes = (int)ScreenRatioType._NumOfTypes;

		int oldSize = (array == null) ? 0 : array.Length;
		if (oldSize != numRatioTypes)
		{
			T[] newArray = array.Resize(numRatioTypes);
			for (int i = 0; i < numRatioTypes; i++)
			{
				if (i < oldSize)
					newArray[i] = array[i];
				else
				{
					if(i==(int)ScreenRatioType.SR_185_9 || i==(int)ScreenRatioType.SR_18_9)
						newArray[i] = newArray[(int)ScreenRatioType.SR_16_9];
					else
						newArray[i] = defaultVal;
				}
			}
			GUI.changed = true;
			return newArray;
		}
		return array;
	}

	void editOrigScale()
	{
		float oldLabelWidth = EditorGUIUtility.labelWidth;
		
		EditorGUIUtility.labelWidth = 100;
		var newVal = EditorGUILayout.Vector3Field("Orig Scale", _target._origScale);
		EditorGUIUtility.labelWidth = oldLabelWidth;

		if (newVal != _target._origScale)
		{
			_target._origScale = newVal;
		}
	}

	//void _DrawScaleList()
	//{
	//	_target._scales = _TryResizeField(_target._scales, _target.transform.localScale.x);

	//	for (int iNonSort = 0; iNonSort < (int)ScreenRatioType._NumOfTypes; iNonSort++)
	//	{
	//		int i = _sortedRatioTypes[iNonSort];
	//		int defIdx = _settings.resolutions.FindIndex(r => (int)r.ratioType == i && r.GetEnabled());
	//		if (defIdx == -1)
	//			continue;

	//		//GUILayout.BeginHorizontal();
	//		{
	//			GUI.color = (i == (int)_currRatioType) ? Color.yellow : Color.white;
	//			GUILayout.Label(((ScreenRatioType)i).ToString(), GUILayout.Width(100));
	//			_target._scales[i] = EditorGUILayout.FloatField("",_target._scales[i]);
	//			GUI.color = Color.white;
	//		}
	//		//GUILayout.EndHorizontal();
	//	}
	//}
	//void _DrawPositionList()
	//{
	//	_target._positions = _TryResizeField(_target._positions, new Vector2(_target.transform.localPosition.x, _target.transform.localPosition.y));

	//	for (int iNonSort = 0; iNonSort < (int)ScreenRatioType._NumOfTypes; iNonSort++)
	//	{
	//		int i = _sortedRatioTypes[iNonSort];

	//		int defIdx = _settings.resolutions.FindIndex(r => (int)r.ratioType == i && r.GetEnabled());
	//		if (defIdx == -1)
	//			continue;

	//		//GUILayout.BeginHorizontal();
	//		{
	//			GUI.color = (i == (int)_currRatioType) ? Color.yellow : Color.white;
	//			GUILayout.Label(((ScreenRatioType)i).ToString(), GUILayout.Width(100));
	//			_target._positions[i] = EditorGUILayout.Vector2Field("", _target._positions[i]);
	//			GUI.color = Color.white;
	//		}
	//		//GUILayout.EndHorizontal();
	//	}
	//}
	//void _DrawZPositionList()
	//{
	//	_target._zPositions = _TryResizeField(_target._zPositions, _target.transform.localPosition.z);

	//	for (int iNonSort = 0; iNonSort < (int)ScreenRatioType._NumOfTypes; iNonSort++)
	//	{
	//		int i = _sortedRatioTypes[iNonSort];

	//		int defIdx = _settings.resolutions.FindIndex(r => (int)r.ratioType == i && r.GetEnabled());
	//		if (defIdx == -1)
	//			continue;

	//		//GUILayout.BeginHorizontal();
	//		{
	//			GUI.color = (i == (int)_currRatioType) ? Color.yellow : Color.white;
	//			GUILayout.Label(((ScreenRatioType)i).ToString(), GUILayout.Width(100));
	//			_target._zPositions[i] = EditorGUILayout.FloatField("", _target._zPositions[i]);
	//			GUI.color = Color.white;
	//		}
	//		//GUILayout.EndHorizontal();
	//	}
	//}
	void _RegisterCurrValue()
	{
		//_target._useFlags[(int)_resMgr._currRatioType] = true;

		//switch (_target._flags)
		//{
		//	case ResolutionAnchor.AlignFlags.Position:
		//		{
		//			_target._positions[(int)_resMgr._currRatioType] = _target.transform.localPosition;
		//		}
		//		break;
		//}
	}
	void _MarkUnuse()
	{
		//_target._useFlags[(int)_resMgr._currRatioType] = false;
	}

	public static bool RemoveFromPrefab(ResolutionAnchor anchor)
	{
		if (!Application.isPlaying) // PlayMode에서만 삭제 지원. EditMode에서는 Prefab Apply로 하라.
			return false;

		GameObject prefabRoot = FindPrefabRootAtRuntime(anchor.gameObject) as GameObject;

		if (prefabRoot == null)
		{
			FrDebug.Warning("Prefab Root not exists.: " + anchor.name);
			return false;
		}

		GameObject prefabGo = null;
		
		UiCtrl prefabRootUi = prefabRoot.GetComponent<UiCtrl>();
		if(prefabRootUi != null)
			prefabGo = AssetDatabase.LoadAssetAtPath(AssetDatabase.GUIDToAssetPath(prefabRootUi._guid), typeof(GameObject)) as GameObject;

        //--TutorialTask tutorial = prefabRoot.GetComponent<TutorialTask>();
        //--if(tutorial != null)
        //--    prefabGo = AssetDatabase.LoadAssetAtPath(AssetDatabase.GUIDToAssetPath(tutorial._guid), typeof(GameObject)) as GameObject;

        string pathInPrefab = GetRelPathInScene(prefabRoot, anchor.gameObject, false);

		Transform trans = prefabGo.transform.Find(pathInPrefab);
		if (trans == null)
		{
			FrDebug.Warning("Prefab 원본에서 '" + anchor.name + "'을 찾을 수 없습니다.");
			return false;
		}

		ResolutionAnchor anchorInParent = trans.GetComponent<ResolutionAnchor>();
		if (anchorInParent == null)
		{
			FrDebug.Warning("Prefab 원본에 ResolutionAnchor가 없습니다");
		}

		Object.DestroyImmediate(anchorInParent, true);
		AssetDatabase.Refresh();
		return true;
	}

	public static void SaveToPrefab(ResolutionAnchor anchor)
	{
		GameObject prefabRoot = null;
		GameObject prefabGo = null;

		if (Application.isPlaying)
		{
			prefabRoot = FindPrefabRootAtRuntime(anchor.gameObject) as GameObject;

			if (prefabRoot == null)
			{
				FrEditorUtil.MsgBox("Prefab Root not exists.: " + anchor.name);
				return;
			}
			UiCtrl prefabRootUi = prefabRoot.GetComponent<UiCtrl>();
			if (prefabRootUi != null)
			{
				prefabGo = AssetDatabase.LoadAssetAtPath(AssetDatabase.GUIDToAssetPath(prefabRootUi._guid), typeof(GameObject)) as GameObject;
				if (prefabGo == null)
				{
					FrEditorUtil.MsgBox("Prefab Root not exists.: " + anchor.name);
					return;
				}
			}
            //--TutorialTask tut = prefabRoot.GetComponent<TutorialTask>();
            //--if (tut != null)
            //--	prefabGo = AssetDatabase.LoadAssetAtPath(AssetDatabase.GUIDToAssetPath(tut._guid), typeof(GameObject)) as GameObject;
        }
        else
		{
			prefabRoot = PrefabUtility.FindPrefabRoot(anchor.gameObject);
			if (prefabRoot == null)
			{
				FrEditorUtil.MsgBox("Prefab Root not exists.: " + anchor.name);
				return;
			}
			GameObject prefabParent = PrefabUtility.GetCorrespondingObjectFromSource(prefabRoot) as GameObject;
			if (prefabParent == null)
			{
				FrEditorUtil.MsgBox("Prefab Root not exists.: " + anchor.name);
				return;
			}
			string assetPath = AssetDatabase.GetAssetPath(prefabParent);
			prefabGo = AssetDatabase.LoadAssetAtPath(assetPath, typeof(GameObject)) as GameObject;
		}
		
		string pathInPrefab = GetRelPathInScene(prefabRoot, anchor.gameObject, false);

		Transform trans = prefabGo.transform.Find(pathInPrefab);
		if (trans == null)
		{
			FrEditorUtil.MsgBox("Prefab 원본에서 '" + anchor.name + "'을 찾을 수 없습니다.");
			return;
		}
		
		if (anchor.GetComponent<PrefabTag>() != null)
		{
			FrEditorUtil.MsgBox("현재 오브젝트는 NestedPrefab Tag가 포함되어 있어서 저장할 수 없습니다.");
			return;
		}
		if (prefabGo.GetComponent<PrefabTag>() != null)
		{
			FrEditorUtil.MsgBox("원본프리팹 루트에 NestedPrefab Tag가 포함되어 있어서 저장할 수 없습니다.");
			return;
		}

		ResolutionAnchor anchorInParent = trans.GetComponent<ResolutionAnchor>();
		if (anchorInParent == null)
			anchorInParent = trans.gameObject.AddComponent<ResolutionAnchor>();
		
		anchorInParent.CopyFrom(anchor);

		EditorUtility.SetDirty(anchorInParent);

		AssetDatabase.Refresh();
	}

	public static GameObject FindPrefabRootAtRuntime(GameObject go)
	{
		// Runtime시는 FindPrefabRoot가 동작하지 않으므로 UI로드시 기록해 놓았던 guid를 찾는다.
		UiCtrl ui = go.GetComponent<UiCtrl>();
		if (ui != null && ui._guid != null)
			return ui.gameObject;
        /*--
        TutorialTask tut = go.GetComponent<TutorialTask>();
        if (tut != null && tut._guid != null)
        	return tut.gameObject;

        Transform t = go.transform.parent;
		while (t != null)
		{
			ui = t.GetComponent<UiCtrl>();
			tut = t.GetComponent<TutorialTask>();
			t = t.parent;
			
			if (ui != null && ui._guid != null)
				return ui.gameObject;

			if (tut != null && tut._guid != null)
				return tut.gameObject;
		}
        --*/
		return null;
	}

	public static string GetRelPathInScene(GameObject rootGo, GameObject go, bool includeRootGoName)
	{
		if (go == rootGo) return includeRootGoName ? rootGo.name : "";
		string path = go.name;
		Transform t = go.transform.parent;
		Transform tRoot = rootGo.transform;
		while (t != null && t != tRoot)
		{
			path = t.gameObject.name + "/" + path;
			t = t.parent;
			if (t == tRoot)
				break;
		}
		if (includeRootGoName)
			return go.name + "/" + path;
		else
			return path;
	}
}
