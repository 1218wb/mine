using UnityEngine;
using UnityEditor;
using System.Collections;
using System.Collections.Generic;

[CustomEditor(typeof(UISmartButton), true)]

public class UISmartButtonInspector : Editor {

	public override void OnInspectorGUI()
	{
		FrEditorUtil.HelpButtonOnCurrLine("https://docs.google.com/document/d/1wgaf-5Zeb1r8uUrpboItMwrbRuTCayXQKi_-pCcMCjw");

		UISmartButton myTarget = target as UISmartButton;

		GUI.changed = false;

		if (myTarget.GetComponent<BoxCollider2D>() == null && myTarget.GetComponent<BoxCollider>() == null)
		{
			EditorGUILayout.HelpBox("BoxCollider2D 또는 BoxCollider컴포턴트가 필요합니다", MessageType.Error);
		}

		string newBtId = EditorGUILayout.TextField("Button Id", myTarget._btId);
		if (newBtId != myTarget._btId)
			myTarget._btId = newBtId;
		
		string newBtFilter = EditorGUILayout.TextField(new GUIContent("Button Filter", "쉼표로 구분된 필터 문자열 목록"), myTarget._btFilter);
		if (newBtFilter != myTarget._btFilter)
			myTarget._btFilter = newBtFilter;

		myTarget._soundType = (ButtonSoundType)EditorGUILayout.EnumPopup("Sound Type", myTarget._soundType);

		myTarget.buttonEnabled = EditorGUILayout.Toggle("Enabled", myTarget.buttonEnabled);

		UICustomSpriteAnimation spriteAnim = myTarget.GetComponent<UICustomSpriteAnimation>();
		if (myTarget._customAni != spriteAnim)
		{
			myTarget._customAni = spriteAnim;
			GUI.changed = true;
		}
		
		Transform redMarkT = FrUtil.FindChildRecursively(myTarget.transform, "RedMark");
		UISprite redMark = redMarkT == null ? null : redMarkT.GetComponent<UISprite>();
		if (redMark != null && myTarget._redMark == null)
		{
			myTarget._redMark = redMark;
			GUI.changed = true;
		}

		//Locker locker = myTarget.GetComponentInChildren<Locker>(true);
		//if (myTarget._locker != locker)
		//{
		//	myTarget._locker = locker;
		//	GUI.changed = true;
		//}

		myTarget._frame = EditorGUILayout.ObjectField("Frame", myTarget._frame, typeof(UISprite), true) as UISprite;
		myTarget._label = EditorGUILayout.ObjectField("Label", myTarget._label, typeof(UILabel), true) as UILabel;
		myTarget._redMark = EditorGUILayout.ObjectField("RedMark", myTarget._redMark, typeof(UISprite), true) as UISprite;
		myTarget._greenMark = EditorGUILayout.ObjectField("GreenMark", myTarget._greenMark, typeof(UISprite), true) as UISprite;
		//myTarget._locker = EditorGUILayout.ObjectField("Locker", myTarget._locker, typeof(Locker), true) as Locker;

		myTarget._darkenTween = (UISmartButton.DarkenTweenOp)EditorGUILayout.EnumPopup("Darken Tween", myTarget._darkenTween);

		GUIContent label = new GUIContent("Darken Tween Target", "지정하지 않으면 현재 GameObject가 타겟이 됩니다");
		myTarget._darkenTweenTarget = EditorGUILayout.ObjectField(label, myTarget._darkenTweenTarget, typeof(GameObject), true) as GameObject;
		myTarget._darkColor = EditorGUILayout.ColorField("Dark Color", myTarget._darkColor);


		GUILayout.Space(5);
		myTarget._unselectedGo = EditorGUILayout.ObjectField("Unselected Group", myTarget._unselectedGo, typeof(GameObject), true) as GameObject;
		myTarget._selectedGo = EditorGUILayout.ObjectField("Selected Group", myTarget._selectedGo, typeof(GameObject), true) as GameObject;
		myTarget._customAni = EditorGUILayout.ObjectField("Custom Ani", myTarget._customAni, typeof(UICustomSpriteAnimation), true) as UICustomSpriteAnimation;

		GUILayout.Space(5);
		NGUIEditorTools.DrawEvents("On Click", myTarget, myTarget.onClick);


		//bool oldUseLongTouch = myTarget._useLongTouch;
		myTarget._useLongTouch = EditorGUILayout.Toggle("Use Long Touch", myTarget._useLongTouch);

		if (myTarget._useLongTouch)
		{
			myTarget._longTouchTime = EditorGUILayout.FloatField("Long Touch Time", myTarget._longTouchTime);
			if (myTarget._longTouchTime < 0.2f)
			{
				GUI.changed = true;
				myTarget._longTouchTime = 0.2f;
			}
			if (myTarget.onLongTouch == null)
			{
				GUI.changed = true;
				myTarget.onLongTouch = new List<EventDelegate>();
			}
		}
		else
		{
			if (myTarget.onLongTouch != null)
			{
				GUI.changed = true;
				myTarget.onLongTouch = null;
			}
		}

		if(myTarget.onLongTouch != null)
			NGUIEditorTools.DrawEvents("On Long Touch", myTarget, myTarget.onLongTouch);

		GUILayout.Space(5);

		// press 기능 추가 
		//myTarget._usePress = EditorGUILayout.Toggle("Use press", myTarget._usePress);

		//if (myTarget._usePress)
		//{
		//	if (myTarget.onPress == null)
		//	{
		//		GUI.changed = true;
		//		myTarget.onPress = new List<EventDelegate>();
		//	}
		//}
		//else
		//{
		//	if (myTarget.onPress != null)
		//	{
		//		GUI.changed = true;
		//		myTarget.onPress = null;
		//	}
		//}

		//if (myTarget.onPress != null)
		//	NGUIEditorTools.DrawEvents("On Press", myTarget, myTarget.onPress);


		GUILayout.Space(5);

		if(target.GetType() != typeof(UISmartButton))
			DrawDefaultInspector();

		if (GUI.changed)
		{
			FrUtil.SetDirty(myTarget);
		}
	}
}
