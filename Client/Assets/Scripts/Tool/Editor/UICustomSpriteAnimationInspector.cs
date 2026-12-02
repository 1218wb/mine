
using UnityEngine;
using UnityEditor;

[CanEditMultipleObjects]
[CustomEditor(typeof(UICustomSpriteAnimation))]

public class UICustomSpriteAnimationInspector : Editor
{
	public override void OnInspectorGUI()
	{
		//if ((target as UICustomSpriteAnimation).Convert())
		//	FrUtil.SetDirty(target);

		serializedObject.Update();

		NGUIEditorTools.DrawProperty("InitialDelay", serializedObject, "mInitialDelay");
		NGUIEditorTools.DrawProperty("FrameRate", serializedObject, "mFPS");
		NGUIEditorTools.DrawProperty("FrameCnt", serializedObject, "_frameCnt");
		
		SerializedProperty prop = serializedObject.FindProperty("_frameNodes");
		//if (prop.isExpanded)
		{
			EditorGUI.indentLevel += 1;
			EditorGUILayout.HelpBox("FrameNo는 0부터 시작하되, 꼭 연속적이지 않아도 됩니다. 변화가 있는 프레임만 등록하세요.", MessageType.None);
			Rect rect = EditorGUILayout.GetControlRect();
			float contentWidth = rect.width;
			rect.width = contentWidth * 0.3f;
			EditorGUI.LabelField(rect, new GUIContent("FrameNo"));
			rect.x += contentWidth * 0.3f;
			EditorGUI.LabelField(rect, new GUIContent("SpriteName"));

			EditorList.Show(prop, EditorListOption.AddDelButtons);
			EditorGUI.indentLevel -= 1;
		}
		
		//EditorGUI.BeginChangeCheck();
		//SerializedProperty tps = serializedObject.FindProperty("customAniNames");
		//EditorGUILayout.PropertyField(tps, true);
		//if (EditorGUI.EndChangeCheck())
		//	serializedObject.ApplyModifiedProperties();

		serializedObject.ApplyModifiedProperties();
	}
}


[CustomPropertyDrawer(typeof(UICustomSpriteAnimation.FrameNode))]
public class UICustomSpriteAnimationFrameNodeDrawer : PropertyDrawer
{
	public override float GetPropertyHeight(SerializedProperty property, GUIContent label)
	{
		return label != GUIContent.none && Screen.width < 333 ? (16f + 18f) : 16f;
	}

	public override void OnGUI(Rect position, SerializedProperty property, GUIContent label)
	{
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

		contentPosition.width = contentWidth * 0.3f;
		EditorGUI.indentLevel = 0;
		EditorGUIUtility.labelWidth = 20f;

		EditorGUI.PropertyField(contentPosition, property.FindPropertyRelative("frameNo"), GUIContent.none/*, new GUIContent("No")*/);

		contentPosition.x += contentPosition.width;
		contentPosition.width = contentWidth * 0.7f;
		EditorGUIUtility.labelWidth = 20f;
		EditorGUI.PropertyField(contentPosition, property.FindPropertyRelative("spriteName"), GUIContent.none/*, new GUIContent("Sp")*/);
		EditorGUI.EndProperty();

		EditorGUI.indentLevel = oldIndentLevel;
	}
}
