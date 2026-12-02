using UnityEngine;
using UnityEditor;

[CustomEditor(typeof(DialogLabel), true)]
public class DialogLabelInspector : UILabelInspector
{
	DialogLabel _dialogLabel;

	public override void OnInspectorGUI()
	{
		//NGUIEditorTools.SetLabelWidth(120f);

		serializedObject.Update();

		_dialogLabel = target as DialogLabel;
		
		//EditorGUILayout.PropertyField(serializedObject.FindProperty("_nextPageSignalGo"), new GUIContent("NextPageSinalGo", "'NextPage'표시용 Object를 연결"));//, GUILayout.MinWidth(40f));
		//EditorGUILayout.PropertyField(serializedObject.FindProperty("_playTimeFactor"), new GUIContent("PlayTimeFactor", "문자출력 애니메이션 시간펙터"));

		serializedObject.ApplyModifiedProperties();

		//EditorGUIUtility.labelWidth = 300f;
		//EditorGUIUtility.fieldWidth = 300f;
		int newTextLength = EditorGUILayout.IntField("VisibleChars(For Test)", _dialogLabel._currTextLength);
		if (_dialogLabel._currTextLength != newTextLength)
			_dialogLabel._currTextLength = newTextLength;

		base.OnInspectorGUI();
	}

	protected override bool ShouldDrawProperties()
	{
		

		return base.ShouldDrawProperties();
	}
}
