using UnityEngine;
using UnityEditor;
using System.Collections;
using System.Collections.Generic;

//[CustomEditor(typeof(UISmartTab), true)]

//public class UISmartTabInspector : Editor
//{

//	public override void OnInspectorGUI()
//	{
//		NGUIEditorTools.SetLabelWidth(100f);

//		UISmartTab myTarget = target as UISmartTab;

//		GUI.changed = false;

//		myTarget._useColor = EditorGUILayout.Toggle("Use Color", myTarget._useColor);
//		if (myTarget._useColor)
//		{
//			myTarget._normalColor = EditorGUILayout.ColorField("Color Normal", myTarget._normalColor);
//			myTarget._selectedColor = EditorGUILayout.ColorField("Color Selected", myTarget._selectedColor);
//		}
//		myTarget._rightAlign = EditorGUILayout.Toggle("Right Align", myTarget._rightAlign);
//		GUILayout.Space(5);

//		myTarget._buttons = FrEditorUtil.DrawListField("Buttons", myTarget._buttons);

//		myTarget._splitters = FrEditorUtil.DrawListField("Splitters", myTarget._splitters);

//		if (GUI.changed)
//		{
//			FrUtil.SetDirty(myTarget);
//		}

//		NGUIEditorTools.DrawEvents("OnTabChanged", myTarget, myTarget.onTabChanged);
//	}
//}
