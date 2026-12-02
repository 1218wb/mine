using UnityEngine;
using System.Collections;
using UnityEditor;

[CustomEditor(typeof(ClientSettings), true)]
public class ClientSettingsInspector : Editor
{

	public override void OnInspectorGUI()
	{
		serializedObject.Update();

		GUILayout.Label("프론트 서버 주소 목록");
		NGUIEditorTools.DrawProperty(" DevMode", serializedObject, "_devFrontServerUrl");
		NGUIEditorTools.DrawProperty(" QAMode", serializedObject, "_qaFrontServerUrl");
		NGUIEditorTools.DrawProperty(" LiveMode", serializedObject, "_liveFrontServerUrl");
		
		GUILayout.Space(10);
		GUILayout.Label("개발자 게임 서버 주소 목록");
		SerializedProperty spGameServers = serializedObject.FindProperty("_developerGameServerUrls");
		_DrawServerEntries(spGameServers);

		//GUILayout.Space(10);
		//GUILayout.Label("서버 로케이션 목록");
		//SerializedProperty spLocations = serializedObject.FindProperty("_serverLocations");
		//_DrawServerLocations(spLocations);

		serializedObject.ApplyModifiedProperties();
	}

	void _DrawServerEntries(SerializedProperty sp)
	{
		EditorGUI.indentLevel += 1;
		Rect rect = EditorGUILayout.GetControlRect();
		float contentWidth = rect.width;
		rect.width = contentWidth * 0.25f;
		EditorGUI.LabelField(rect, new GUIContent("타입"));
		rect.x += contentWidth * 0.25f;
		EditorGUI.LabelField(rect, new GUIContent("이름"));
		rect.x += contentWidth * 0.5f;
		EditorGUI.LabelField(rect, new GUIContent("주소"));

		EditorList.Show(sp, EditorListOption.Buttons);
		EditorGUI.indentLevel -= 1;
	}

	void _DrawServerLocations(SerializedProperty sp)
	{
		EditorGUI.indentLevel += 1;
		Rect rect = EditorGUILayout.GetControlRect();
		float contentWidth = rect.width;
		rect.width = contentWidth * 0.25f;
		EditorGUI.LabelField(rect, new GUIContent("LocId"));
		rect.x += contentWidth * 0.5f;
		EditorGUI.LabelField(rect, new GUIContent("이름"));
		rect.x += contentWidth * 0.1f;
		EditorGUI.LabelField(rect, new GUIContent("라이브 여부"));

		EditorList.Show(sp, EditorListOption.Buttons);
		EditorGUI.indentLevel -= 1;
	}
}

public class SimpleListPropertyDrawer : PropertyDrawer
{
	SerializedProperty _property;
	public override float GetPropertyHeight(SerializedProperty property, GUIContent label)
	{
		return label != GUIContent.none && Screen.width < 333 ? (16f + 18f) : 16f;
	}

	public override void OnGUI(Rect position, SerializedProperty property, GUIContent label)
	{
		_property = property;

		int oldIndentLevel = EditorGUI.indentLevel;

		label = EditorGUI.BeginProperty(position, label, property);
		Rect contentPosition = EditorGUI.PrefixLabel(position, label);
		if (position.height > 16f)
		{
			position.height = 16f;
			EditorGUI.indentLevel += 1;
			contentPosition = EditorGUI.IndentedRect(position);
			contentPosition.y += 18f;
		}

		float contentWidth = contentPosition.width;

		EditorGUI.indentLevel = 0;

		OnDrawProperties(contentPosition, property, label);
		
		EditorGUI.EndProperty();

		EditorGUI.indentLevel = oldIndentLevel;
	}

	protected virtual void OnDrawProperties(Rect position, SerializedProperty property, GUIContent label)
	{
	}

	protected void DrawPropertyWithNoCaption(Rect pos, string propertyName)
	{
		//EditorGUIUtility.labelWidth = 20f;
		EditorGUI.PropertyField(pos, _property.FindPropertyRelative(propertyName), GUIContent.none);
	}
}


[CustomPropertyDrawer(typeof(ServerUrlEntry))]
public class ClientSettingsFrontServerEntryPropertyDrawer : SimpleListPropertyDrawer
{
	protected override void OnDrawProperties(Rect rect, SerializedProperty property, GUIContent label)
	{
		float contentWidth = rect.width;

		rect.width = contentWidth * 0.25f;
		DrawPropertyWithNoCaption(rect, "type");

		rect.x += rect.width;
		rect.width = contentWidth * 0.25f;
		DrawPropertyWithNoCaption(rect, "name");

		rect.x += rect.width;
		rect.width = contentWidth * 0.5f;
		DrawPropertyWithNoCaption(rect, "url");
	}
}

[CustomPropertyDrawer(typeof(ServerLocationEntry))]
public class ClientSettingsServerLocationEntryPropertyDrawer : SimpleListPropertyDrawer
{
	protected override void OnDrawProperties(Rect rect, SerializedProperty property, GUIContent label)
	{
		float contentWidth = rect.width;

		rect.width = contentWidth * 0.25f;
		DrawPropertyWithNoCaption(rect, "locId");

		rect.x += rect.width;
		rect.width = contentWidth * 0.5f;
		DrawPropertyWithNoCaption(rect, "name");

		rect.x += rect.width;
		rect.width = contentWidth * 0.25f;
		DrawPropertyWithNoCaption(rect, "isLive");
	}
}