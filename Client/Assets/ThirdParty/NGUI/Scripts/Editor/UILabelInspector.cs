#define NGUI_CUSTOM_021
//#define NGUI_CUSTOM_014
#define NGUI_CUSTOM_032 // 로컬라이즈 기능
#define NGUI_CUSTOM_037 // 커스텀 Bold
#define NGUI_CUSTOM_039 // FRWordBreak기능
//-------------------------------------------------
//            NGUI: Next-Gen UI kit
// Copyright © 2011-2019 Tasharen Entertainment Inc
//-------------------------------------------------

#if !UNITY_FLASH
#define DYNAMIC_FONT
#endif

using UnityEngine;
using UnityEditor;
using System.Collections.Generic;

/// <summary>
/// Inspector class used to edit UILabels.
/// </summary>

[CanEditMultipleObjects]
[CustomEditor(typeof(UILabel), true)]
public class UILabelInspector : UIWidgetInspector
{
	[DoNotObfuscateNGUI] public enum FontType
	{
		NGUI,
		Unity,
	}

	UILabel mLabel;
	FontType mFontType;
#if NGUI_CUSTOM_032
	// PlayMode에서 localizeOp값을 변경하면 가능한한 오리지날 Prefab도 변경되게 한다.
	EditorPrefBool _modifyLocalizeOpInPlayMode = new EditorPrefBool("UILabel.modifyLocalizeOpInPlayMode");
#endif
	protected override void OnEnable ()
	{
		base.OnEnable();
		var bit = serializedObject.FindProperty("mFont");
		mFontType = (bit != null && bit.objectReferenceValue != null) ? FontType.NGUI : FontType.Unity;
	}

	void OnNGUIFont (Object obj)
	{
		// Legacy font support
		if (obj != null && obj is GameObject) obj = (obj as GameObject).GetComponent<UIFont>();

		serializedObject.Update();

		var sp = serializedObject.FindProperty("mFont");
		sp.objectReferenceValue = obj;

		sp = serializedObject.FindProperty("mTrueTypeFont");
		sp.objectReferenceValue = null;

		serializedObject.ApplyModifiedProperties();
		NGUISettings.ambigiousFont = obj;
	}

	void OnUnityFont (Object obj)
	{
		serializedObject.Update();

		SerializedProperty sp = serializedObject.FindProperty("mTrueTypeFont");
		sp.objectReferenceValue = obj;

		sp = serializedObject.FindProperty("mFont");
		sp.objectReferenceValue = null;

		serializedObject.ApplyModifiedProperties();
		NGUISettings.ambigiousFont = obj;
	}
#if NGUI_CUSTOM_032
	static List<UILabel.LocalizationOp> _oldLocalOpList = new List<UILabel.LocalizationOp>();
	static List<string> _oldLocalKeyList = new List<string>();
#endif
	/// <summary>
	/// Draw the label's properties.
	/// </summary>

	protected override bool ShouldDrawProperties ()
	{
		mLabel = mWidget as UILabel;

		GUILayout.BeginHorizontal();
#if NGUI_CUSTOM_014
		int newLen = EditorGUILayout.IntField("VisibleChars", mLabel.mVisibleChars);
		if (newLen != mLabel.mVisibleChars)
		{
			mLabel.mVisibleChars = newLen;
			mLabel.MarkAsChanged();
		}
#endif

#if DYNAMIC_FONT
		mFontType = (FontType)EditorGUILayout.EnumPopup(mFontType, "DropDown", GUILayout.Width(74f));
		if (NGUIEditorTools.DrawPrefixButton("Font", GUILayout.Width(64f)))
#else
		mFontType = FontType.NGUI;
		if (NGUIEditorTools.DrawPrefixButton("Font", GUILayout.Width(74f)))
#endif
		{
			if (mFontType == FontType.NGUI)
			{
				var bmf = mLabel.bitmapFont;
				if (bmf != null && bmf is UIFont) ComponentSelector.Show<UIFont>(OnNGUIFont);
				else ComponentSelector.Show<NGUIFont>(OnNGUIFont);
			}
			else ComponentSelector.Show<Font>(OnUnityFont, new string[] { ".ttf", ".otf" });
		}

		bool isValid = false;
		SerializedProperty fnt = null;
		SerializedProperty ttf = null;
		GUI.changed = false;

		if (mFontType == FontType.NGUI)
		{
			fnt = NGUIEditorTools.DrawProperty("", serializedObject, "mFont", GUILayout.MinWidth(40f));

			// Legacy font support
			if (fnt.objectReferenceValue != null && fnt.objectReferenceValue is GameObject)
				fnt.objectReferenceValue = (fnt.objectReferenceValue as GameObject).GetComponent<UIFont>();

			if (fnt.objectReferenceValue != null)
			{
				if (GUI.changed) serializedObject.FindProperty("mTrueTypeFont").objectReferenceValue = null;
				NGUISettings.ambigiousFont = fnt.objectReferenceValue;
				isValid = true;
			}
		}
		else
		{
			ttf = NGUIEditorTools.DrawProperty("", serializedObject, "mTrueTypeFont", GUILayout.MinWidth(40f));

			if (ttf.objectReferenceValue != null)
			{
				if (GUI.changed) serializedObject.FindProperty("mFont").objectReferenceValue = null;
				NGUISettings.ambigiousFont = ttf.objectReferenceValue;
				isValid = true;
			}
		}

		GUILayout.EndHorizontal();

		if (mFontType == FontType.Unity)
		{
			EditorGUILayout.HelpBox("Dynamic fonts suffer from issues in Unity itself where your characters may disappear, get garbled, or just not show at times. Use this feature at your own risk.\n\n" +
				"When you do run into such issues, please submit a Bug Report to Unity via Help -> Report a Bug (as this is will be a Unity bug, not an NGUI one).", MessageType.Warning);
		}

		NGUIEditorTools.DrawProperty("Material", serializedObject, "mMat");

		EditorGUI.BeginDisabledGroup(!isValid);
		{
#if NGUI_CUSTOM_021
			GUILayout.BeginHorizontal();
			FontSizeType newFontSizeType = (FontSizeType)EditorGUILayout.EnumPopup("Size Type", mLabel.fontSizeType);
			if (newFontSizeType != mLabel.fontSizeType)
			{
				mLabel.fontSizeType = newFontSizeType;
				FrUtil.SetDirty(mLabel);
			}
			NGUIEditorTools.DrawPadding();
			GUILayout.EndHorizontal();
#endif

			var dynFont = (ttf != null) ? ttf.objectReferenceValue as Font : null;
			var bmFont = (fnt != null) ? fnt.objectReferenceValue : null;
			var bm = bmFont as INGUIFont;

			if (bm != null && bm.isDynamic)
			{
				dynFont = bm.dynamicFont;
				bm = null;
			}

			if (dynFont != null)
			{
				GUILayout.BeginHorizontal();
				{
					EditorGUI.BeginDisabledGroup((ttf != null) ? ttf.hasMultipleDifferentValues : fnt.hasMultipleDifferentValues);

					var prop = NGUIEditorTools.DrawProperty("Font Size", serializedObject, "mFontSize", GUILayout.Width(142f));
					NGUISettings.fontSize = prop.intValue;

					prop = NGUIEditorTools.DrawProperty("", serializedObject, "mFontStyle", GUILayout.MinWidth(40f));
					NGUISettings.fontStyle = (FontStyle)prop.intValue;

					NGUIEditorTools.DrawPadding();
					EditorGUI.EndDisabledGroup();
				}
				GUILayout.EndHorizontal();

#if NGUI_CUSTOM_037
				NGUIEditorTools.DrawProperty("커스텀 Bold", serializedObject, "mCustomBold", GUILayout.Width(142f));
#endif
			}
			else if (bmFont != null)
			{
				GUILayout.BeginHorizontal();
				var prop = NGUIEditorTools.DrawProperty("Font Size", serializedObject, "mFontSize", GUILayout.Width(142f));

				EditorGUI.BeginDisabledGroup(true);

				if (!serializedObject.isEditingMultipleObjects)
				{
					var printed = mLabel.finalFontSize;
					var def = mLabel.defaultFontSize;

					if (mLabel.overflowMethod == UILabel.Overflow.ShrinkContent && printed != mLabel.fontSize)
					{
						GUILayout.Label(" Printed: " + printed);
					}
					else if (printed != def) GUILayout.Label(" Default: " + def);
				}
				EditorGUI.EndDisabledGroup();

				NGUISettings.fontSize = prop.intValue;
				GUILayout.EndHorizontal();
			}

			bool ww = GUI.skin.textField.wordWrap;
			GUI.skin.textField.wordWrap = true;
			SerializedProperty sp = serializedObject.FindProperty("mText");

			if (sp.hasMultipleDifferentValues)
			{
				NGUIEditorTools.DrawProperty("", sp, GUILayout.Height(128f));
			}
			else
			{
				GUIStyle style = new GUIStyle(EditorStyles.textField);
				style.wordWrap = true;

				float height = style.CalcHeight(new GUIContent(sp.stringValue), Screen.width - 100f);
				bool offset = true;

				if (height > 90f)
				{
					offset = false;
					height = style.CalcHeight(new GUIContent(sp.stringValue), Screen.width - 20f);
				}
				else
				{
					GUILayout.BeginHorizontal();
					GUILayout.BeginVertical(GUILayout.Width(76f));
					GUILayout.Space(3f);
					GUILayout.Label("Text");
					GUILayout.EndVertical();
					GUILayout.BeginVertical();
				}
				Rect rect = EditorGUILayout.GetControlRect(GUILayout.Height(height));

				GUI.changed = false;
				string text = EditorGUI.TextArea(rect, sp.stringValue, style);
				if (GUI.changed) sp.stringValue = text;

				if (offset)
				{
					GUILayout.EndVertical();
					GUILayout.EndHorizontal();
				}
			}

			GUI.skin.textField.wordWrap = ww;
#if NGUI_CUSTOM_032
			

			SerializedProperty spLocalOp = serializedObject.FindProperty("mLocalizeOp");
			SerializedProperty spLocalKey = serializedObject.FindProperty("mLocalizeKey");

			// 이전값들 저장
			_oldLocalOpList.Resize(targets.Length);
			_oldLocalKeyList.Resize(targets.Length);
			for (int i = 0; i < targets.Length; i++)
			{
				_oldLocalOpList[i] = ((UILabel)targets[i]).localizeOp;
				_oldLocalKeyList[i] = ((UILabel)targets[i]).localizeKey;
				if (_oldLocalKeyList[i] == null)
					_oldLocalKeyList[i] = string.Empty;
			}
			
			UILabel.LocalizationOp oldLocalOp = ((UILabel)target).localizeOp;
			string oldLocalKey = ((UILabel)target).localizeKey;
			if (oldLocalKey == null)
				oldLocalKey = string.Empty;

			// Localize옵션을 켜면 눈에 잘 띄게 컬러링
			switch ((UILabel.LocalizationOp)spLocalOp.intValue)
			{
				case UILabel.LocalizationOp.Undefined:
					GUI.color = new Color(1, 0, 0); break;
				case UILabel.LocalizationOp.Never:
					GUI.color = new Color(0.5f, 0.5f, 0.5f); break;
				case UILabel.LocalizationOp.FromScript:
					GUI.color = new Color(1.0f, 1.0f, 0.0f); break;
				case UILabel.LocalizationOp.ByLocalizationKey:
					GUI.color = new Color(0.0f, 1f, 0.0f); break;
			}
			// Localize Op와 Localize Key 메뉴
			
			spLocalOp = NGUIEditorTools.DrawPaddedProperty("Localize Op", serializedObject, "mLocalizeOp");
			EditorGUILayout.HelpBox("순수 숫자, 유저이름 등은 번역되지 않으므로 'Never'로 지정", MessageType.Info);
			if ((UILabel.LocalizationOp)spLocalOp.intValue == UILabel.LocalizationOp.ByLocalizationKey)
			{
				NGUIEditorTools.DrawProperty("Localize Key", serializedObject, "mLocalizeKey");
			}
			else
			{
				SerializedProperty spLocalizationKey = serializedObject.FindProperty("mLocalizeKey");
				spLocalizationKey.stringValue = null;
			}
			GUI.color = Color.white;

			EditorGUILayout.PropertyField(serializedObject.FindProperty("mLocalDBType"), new GUIContent("Local DB Type"));
			EditorGUILayout.PropertyField(serializedObject.FindProperty("mLocalFlip"), new GUIContent("Localize Flip"));
			NGUIEditorTools.DrawProperty("FR Symbol", serializedObject, "mFRSymbolEncoding", GUILayout.Width(100f));

			_modifyLocalizeOpInPlayMode.value = EditorGUILayout.Toggle("실시간저장(Localize옵션들)", _modifyLocalizeOpInPlayMode.value);
			GUILayout.Space(5);

			// 새 로컬라이즈 값
			UILabel.LocalizationOp newLocalOp = (UILabel.LocalizationOp)spLocalOp.intValue;
			string newLocalKey = spLocalKey.stringValue;

			if ((oldLocalOp != newLocalOp || oldLocalKey != newLocalKey) && Application.isPlaying && _modifyLocalizeOpInPlayMode.value)
			{
				for (int i = 0; i < targets.Length; i++)
				{
					if (_oldLocalOpList[i] != newLocalOp
						|| _oldLocalKeyList[i] != newLocalKey)
					{
						_SaveLocalOpAndKeyOnParentPrefab(targets[i] as UILabel, newLocalOp, newLocalKey);
					}
				}
				AssetDatabase.SaveAssets();
			}
#endif
#if NGUI_CUSTOM_039
			NGUIEditorTools.DrawPaddedProperty("FR Word break", serializedObject, "mFrWordBreak", GUILayout.Width(200));
			GUILayout.Space(5);
#endif


			NGUIEditorTools.DrawPaddedProperty("Modifier", serializedObject, "mModifier");

			SerializedProperty ov = NGUIEditorTools.DrawPaddedProperty("Overflow", serializedObject, "mOverflow");
			NGUISettings.overflowStyle = (UILabel.Overflow)ov.intValue;
			if (NGUISettings.overflowStyle == UILabel.Overflow.ClampContent)
				NGUIEditorTools.DrawProperty("Use Ellipsis", serializedObject, "mOverflowEllipsis", GUILayout.Width(110f));

			if (NGUISettings.overflowStyle == UILabel.Overflow.ResizeFreely)
			{
				GUILayout.BeginHorizontal();
				SerializedProperty s = NGUIEditorTools.DrawPaddedProperty("Max Width", serializedObject, "mOverflowWidth");

				if (s != null)
				{
					if (s.intValue < 0) s.intValue = 0;
					if (s.intValue == 0) GUILayout.Label("unlimited");
				}

				GUILayout.EndHorizontal();

				GUILayout.BeginHorizontal();
				s = NGUIEditorTools.DrawPaddedProperty("Max Height", serializedObject, "mOverflowHeight");

				if (s != null)
				{
					if (s.intValue < 0) s.intValue = 0;
					if (s.intValue == 0) GUILayout.Label("unlimited");
				}

				GUILayout.EndHorizontal();
			}

			NGUIEditorTools.DrawPaddedProperty("Alignment", serializedObject, "mAlignment");

			if (dynFont != null)
				NGUIEditorTools.DrawPaddedProperty("Keep crisp", serializedObject, "keepCrispWhenShrunk");

			if (bm != null) EditorGUI.BeginDisabledGroup(bm.packedFontShader);
			else EditorGUI.BeginDisabledGroup(false);

			GUILayout.BeginHorizontal();
			SerializedProperty gr = NGUIEditorTools.DrawProperty("Gradient", serializedObject, "mApplyGradient",
			GUILayout.Width(95f));

			EditorGUI.BeginDisabledGroup(!gr.hasMultipleDifferentValues && !gr.boolValue);
			{
				NGUIEditorTools.SetLabelWidth(30f);
				NGUIEditorTools.DrawProperty("Top", serializedObject, "mGradientTop", GUILayout.MinWidth(40f));
				GUILayout.EndHorizontal();
				GUILayout.BeginHorizontal();
				NGUIEditorTools.SetLabelWidth(50f);
				GUILayout.Space(79f);

				NGUIEditorTools.DrawProperty("Bottom", serializedObject, "mGradientBottom", GUILayout.MinWidth(40f));
				NGUIEditorTools.SetLabelWidth(80f);
			}
			EditorGUI.EndDisabledGroup();
			GUILayout.EndHorizontal();

			GUILayout.BeginHorizontal();
			GUILayout.Label("Effect", GUILayout.Width(76f));
			sp = NGUIEditorTools.DrawProperty("", serializedObject, "mEffectStyle", GUILayout.MinWidth(16f));

			EditorGUI.BeginDisabledGroup(!sp.hasMultipleDifferentValues && !sp.boolValue);
			{
				NGUIEditorTools.DrawProperty("", serializedObject, "mEffectColor", GUILayout.MinWidth(10f));
				GUILayout.EndHorizontal();

				GUILayout.BeginHorizontal();
				{
					GUILayout.Label(" ", GUILayout.Width(56f));
					NGUIEditorTools.SetLabelWidth(20f);
					NGUIEditorTools.DrawProperty("X", serializedObject, "mEffectDistance.x", GUILayout.MinWidth(40f));
					NGUIEditorTools.DrawProperty("Y", serializedObject, "mEffectDistance.y", GUILayout.MinWidth(40f));
					NGUIEditorTools.DrawPadding();
					NGUIEditorTools.SetLabelWidth(80f);
				}
			}
			EditorGUI.EndDisabledGroup();
			GUILayout.EndHorizontal();
			EditorGUI.EndDisabledGroup();

			sp = NGUIEditorTools.DrawProperty("Float spacing", serializedObject, "mUseFloatSpacing", GUILayout.Width(100f));

			if (!sp.boolValue)
			{
				GUILayout.BeginHorizontal();
				GUILayout.Label("Spacing", GUILayout.Width(56f));
				NGUIEditorTools.SetLabelWidth(20f);
				NGUIEditorTools.DrawProperty("X", serializedObject, "mSpacingX", GUILayout.MinWidth(40f));
				NGUIEditorTools.DrawProperty("Y", serializedObject, "mSpacingY", GUILayout.MinWidth(40f));
				NGUIEditorTools.DrawPadding();
				NGUIEditorTools.SetLabelWidth(80f);
				GUILayout.EndHorizontal();
			}
			else
			{
				GUILayout.BeginHorizontal();
				GUILayout.Label("Spacing", GUILayout.Width(56f));
				NGUIEditorTools.SetLabelWidth(20f);
				NGUIEditorTools.DrawProperty("X", serializedObject, "mFloatSpacingX", GUILayout.MinWidth(40f));
				NGUIEditorTools.DrawProperty("Y", serializedObject, "mFloatSpacingY", GUILayout.MinWidth(40f));
				NGUIEditorTools.DrawPadding();
				NGUIEditorTools.SetLabelWidth(80f);
				GUILayout.EndHorizontal();
			}

			NGUIEditorTools.DrawProperty("Max Lines", serializedObject, "mMaxLineCount", GUILayout.Width(110f));

			GUILayout.BeginHorizontal();
			sp = NGUIEditorTools.DrawProperty("BBCode", serializedObject, "mEncoding", GUILayout.Width(100f));

			if (bm != null) EditorGUI.BeginDisabledGroup(!sp.boolValue || !bm.hasSymbols);
			else EditorGUI.BeginDisabledGroup(true);

			NGUIEditorTools.SetLabelWidth(60f);
			NGUIEditorTools.DrawPaddedProperty("Symbols", serializedObject, "mSymbols");
			NGUIEditorTools.SetLabelWidth(80f);
			EditorGUI.EndDisabledGroup();
			GUILayout.EndHorizontal();
		}
		EditorGUI.EndDisabledGroup();
		return isValid;
	}

#if NGUI_CUSTOM_032
	void _SaveLocalOpAndKeyOnParentPrefab(UILabel targetLabel, UILabel.LocalizationOp localOp, string localKey)
	{
		Debug.Log("_SaveLocalOpAndKeyOnParentPrefab: " + FrUtil.GetPathInScene(targetLabel.gameObject));

		GameObject prefabRoot = null;
		GameObject origPrefabGo = null;

		if (!Application.isPlaying)
			return;

		prefabRoot = ResolutionAnchorInspector.FindPrefabRootAtRuntime(targetLabel.gameObject) as GameObject;

		if (prefabRoot == null)
		{
			FrDebug.Log("Prefab Root not exists.: " + target.name);
			return;
		}
		UiCtrl prefabRootUi = prefabRoot.GetComponent<UiCtrl>();
		if (prefabRootUi != null)
			origPrefabGo = AssetDatabase.LoadAssetAtPath(AssetDatabase.GUIDToAssetPath(prefabRootUi._guid), typeof(GameObject)) as GameObject;

        //--TutorialTask tut = prefabRoot.GetComponent<TutorialTask>();
        //--if (tut != null)
        //--	origPrefabGo = AssetDatabase.LoadAssetAtPath(AssetDatabase.GUIDToAssetPath(tut._guid), typeof(GameObject)) as GameObject;

        if (origPrefabGo == null)
		{
			FrDebug.Log("OrigPrefab(ParentPrefab) not exists.: " + target.name);
			return;
		}

		string childPath = ResolutionAnchorInspector.GetRelPathInScene(prefabRoot, targetLabel.gameObject, false);

		Transform trans = origPrefabGo.transform.Find(childPath);
		if (trans == null)
		{
			FrDebug.Error("Prefab 원본에서 '" + targetLabel.name + "'을 찾을 수 없습니다.");
			return;
		}

		UILabel lbInOrigPrefab = trans.GetComponent<UILabel>();
		if(lbInOrigPrefab == null)
		{
			FrDebug.Error("Prefab 원본의 같은 경로에서 UILabel 컴포넌트를  찾을 수 없습니다.");
			return;
		}
		lbInOrigPrefab.localizeOp = localOp;
		lbInOrigPrefab.localizeKey = localKey;

		EditorUtility.SetDirty(lbInOrigPrefab);

		// NestedPrefab내부 Label인가?
		PrefabTag nestedPrefabRoot = NGUITools.FindInParents<PrefabTag>(targetLabel.gameObject);
		bool isInNestedPrefab = (nestedPrefabRoot != null);

		// NestedPrefab내부라면 편의상 같은 UI내의 다른 Nested친구들도 모두 바꿔준다.
		if (isInNestedPrefab)
		{
			// prefabGo가 UI라면 내부의 같은 NestedPrefab들에 대해 모두 변경
			if (origPrefabGo.GetComponent<UiCtrl>() != null)
			{
				UILabel[] destLabels = _FindAllLabelsInSiblingNestedPrefabs(prefabRoot.gameObject, null, childPath);
				foreach (UILabel lb in destLabels)
				{
					lb.localizeOp = localOp;
					lb.localizeKey = localKey;
				}
			}

			// prefabGo가 UI라면 그 prefab내부의 같은 NestedPrefab들에 대해 모두 변경
			if (origPrefabGo.GetComponent<UiCtrl>() != null)
			{
				UILabel[] destLabels = _FindAllLabelsInSiblingNestedPrefabs(origPrefabGo, nestedPrefabRoot, childPath);
				foreach (UILabel lb in destLabels)
				{
					lb.localizeOp = localOp;
					lb.localizeKey = localKey;
				}
			}
		}

		// NestedPrefab내부라면  NestedPrefab원본도 수정한다. prefabRoot하위에 있는 다른 NestedPrefab들도 같이 수정해준다.
		if (isInNestedPrefab)
		{
			// prefabGo가 UI라면 그 prefab내부의 같은 NestedPrefab들에 대해 모두 변경
			if (origPrefabGo.GetComponent<UiCtrl>() != null)
			{
				UILabel[] destLabels = _FindAllLabelsInSiblingNestedPrefabs(origPrefabGo, null, childPath);
				foreach (UILabel lb in destLabels)
				{
					lb.localizeOp = localOp;
					lb.localizeKey = localKey;
				}
			}

			childPath = ResolutionAnchorInspector.GetRelPathInScene(nestedPrefabRoot.gameObject, targetLabel.gameObject, false);
		
			// NestedPrefab원본에서 'childPath'에 있는 UILabel 속성변경
			GameObject npOriginAssetGo = AssetDatabase.LoadAssetAtPath(AssetDatabase.GUIDToAssetPath(nestedPrefabRoot.guid), typeof(GameObject)) as GameObject;
			if (npOriginAssetGo != null)
			{
				trans = npOriginAssetGo.transform.Find(childPath);
				if (trans != null)
				{
					UILabel labelInOrigNp = trans.GetComponent<UILabel>();
					if(labelInOrigNp != null)
					{
						labelInOrigNp.localizeOp = localOp;
						labelInOrigNp.localizeKey = localKey;
					}	
				}
			}
		}
		
	}

	UILabel[] _FindAllLabelsInSiblingNestedPrefabs(GameObject rootGo, PrefabTag exceptTag, string childPath)
	{
		List<UILabel> ret = new List<UILabel>();
		PrefabTag[] tags = rootGo.GetComponentsInChildren<PrefabTag>(true);
		foreach (PrefabTag tag in tags)
		{
			if (tag == exceptTag)
				continue;
			Transform trans = tag.transform.Find(childPath);
			if (trans != null)
			{
				UILabel destLabel = trans.GetComponent<UILabel>();
				if (destLabel != null)
					ret.Add(destLabel);
			}
		}
		return ret.ToArray();
	}
#endif

}
