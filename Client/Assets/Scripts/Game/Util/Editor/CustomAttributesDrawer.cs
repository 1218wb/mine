using System;
using UnityEditor;
using UnityEngine;

[CustomPropertyDrawer(typeof(EnumFlagAttribute))]
public class EnumFlagsAttributeDrawer : PropertyDrawer
{
	public override void OnGUI(Rect _position, SerializedProperty _property, GUIContent _label)
	{
		_property.intValue = EditorGUI.MaskField(_position, _label, _property.intValue, _property.enumNames);
	}
}

[CustomPropertyDrawer(typeof(EnumFlagAttributeEx))]
public class EnumFlagsAttributeExDrawer : PropertyDrawer
{
	const float _labelHeight = 20f;
	public override float GetPropertyHeight(SerializedProperty property, GUIContent label)
	{
		return property.enumNames.Length * _labelHeight;
	}
	public override void OnGUI(Rect position, SerializedProperty property, GUIContent label)
	{
		int value = property.intValue;
		int enumLength = property.enumNames.Length;
		
		float buttonWidth = position.width - EditorGUIUtility.labelWidth;

		EditorGUI.LabelField(new Rect(position.x, position.y, EditorGUIUtility.labelWidth, position.height), label);

		for (int i = 0; i < enumLength; i++)
		{
			int flag = 1 << i;
			bool hasBit =  (value & flag) != 0;

			Rect rect = new Rect(position.x + EditorGUIUtility.labelWidth, position.y, buttonWidth, _labelHeight);

			hasBit = GUI.Toggle(rect, hasBit, property.enumNames[i]);
			if (hasBit)
				value |= flag;
			else
				value &= ~flag;
			
			position.y += _labelHeight;
		}

		if (property.intValue != value)
			property.intValue = value;
	}
}