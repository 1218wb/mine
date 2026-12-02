using UnityEngine;
#if UNITY_EDITOR
using UnityEditor;
#endif
using System.Collections;

/// <summary>
/// [DontReplace] Attribute
/// Nested Prefab이 교체되더라도 값이 유지되게 한다.
/// </summary>
public class DontReplaceAttribute : System.Attribute
{
	//private string description;

	//public string Description { get { return description; } }

	//public KeepLinkAttribute(string description)
	//{
	//	this.description = description;
	//}
}

public class EnumFlagAttribute : PropertyAttribute
{
	public EnumFlagAttribute() { }
}

public class EnumFlagAttributeEx : PropertyAttribute
{
	public EnumFlagAttributeEx() { }
}

//public class TooltipAttribute : PropertyAttribute
//{
//	public readonly string text;

//	public TooltipAttribute(string text)
//	{
//		this.text = text;
//	}
//}

//#if UNITY_EDITOR
//[CustomPropertyDrawer(typeof(TooltipAttribute))]
//public class TooltipDrawer : PropertyDrawer
//{
//	// 사용방법 [Tooltip("text")]
//	public override void OnGUI(Rect position, SerializedProperty prop, GUIContent label)
//	{
//		var atr = (TooltipAttribute)attribute;
//		var content = new GUIContent(label.text, atr.text);
//		EditorGUI.PropertyField(position, prop, content);
//	}
//}
//#endif