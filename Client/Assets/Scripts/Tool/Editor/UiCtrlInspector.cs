using UnityEngine;
using System.Collections;
using UnityEditor;

[CustomEditor(typeof(UiCtrl), true)]
public class UiCtrlInspector : Editor
{

	public override void OnInspectorGUI()
	{
		UiCtrl ui = target as UiCtrl;

		serializedObject.Update();
		EditorGUILayout.LabelField("UiId: " + ui.uiId);
		NGUIEditorTools.DrawProperty("APK Core UI", serializedObject, "_isAPKCoreUi");
		NGUIEditorTools.DrawProperty("Use Cache", serializedObject, "_useCache");
		
		SerializedProperty sp = NGUIEditorTools.DrawProperty("Popup Touch Type", serializedObject, "_touchCloseType", GUILayout.Width(EditorGUIUtility.labelWidth + 100));
		if ((UiCtrl.TouchCloseType)sp.intValue != UiCtrl.TouchCloseType.None)
		{
			NGUIEditorTools.DrawProperty("Can Touch Time", serializedObject, "_canTouchTime");
		}
		if ((UiCtrl.TouchCloseType)sp.intValue == UiCtrl.TouchCloseType.AutoClose)
		{
			NGUIEditorTools.DrawProperty("Auto Close Time", serializedObject, "_autoCloseTime");
		}
		serializedObject.ApplyModifiedProperties();

		GUILayout.Space(5);

		DrawDefaultInspector();
	}
}
