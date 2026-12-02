using UnityEditor;
using UnityEngine;
using System;

[Flags]
public enum EditorListOption
{
	None = 0,
	ListSize = 1,
	ListLabel = 2,
	ElementLabels = 4,
	AddDelButtons = 8,
	MoveButtons = 16,
	Buttons = AddDelButtons | MoveButtons,
	Default = ListSize | ListLabel | ElementLabels,
	NoElementLabels = ListSize | ListLabel
}

public static class EditorList
{
	
	public static void Show(SerializedProperty list, EditorListOption options = EditorListOption.Default)
	{
		bool showListLabel = (options & EditorListOption.ListLabel) != 0;
		bool showListSize = (options & EditorListOption.ListSize) != 0;
		
		if (showListLabel)
		{
			EditorGUILayout.PropertyField(list);
			EditorGUI.indentLevel += 1;
		}
		if (!showListLabel || list.isExpanded)
		{
			SerializedProperty size = list.FindPropertyRelative("Array.size");
			if (showListSize)
			{
				EditorGUILayout.PropertyField(size);
			}
			if (size.hasMultipleDifferentValues)
			{
				EditorGUILayout.HelpBox("Not showing lists with different sizes.", MessageType.Info);
			}
			else
			{
				ShowElements(list, options);
			}
		}
		if (showListLabel)
		{
			EditorGUI.indentLevel -= 1;
		}
	}


	private static void ShowElements(SerializedProperty list, EditorListOption options)
	{
		if (!list.isArray)
		{
			EditorGUILayout.HelpBox(list.name + " is not a list!", MessageType.Error);
			return;
		}

		bool showElementLabels = (options & EditorListOption.ElementLabels) != 0;
		bool showButtons = (options & EditorListOption.Buttons) != 0;

		for (int i = 0; i < list.arraySize; i++)
		{
			if (showButtons)
				EditorGUILayout.BeginHorizontal();

			if (showElementLabels)
				EditorGUILayout.PropertyField(list.GetArrayElementAtIndex(i));
			else
				EditorGUILayout.PropertyField(list.GetArrayElementAtIndex(i), GUIContent.none);

			if (showButtons)
			{
				ShowButtons(list, i, options);
				EditorGUILayout.EndHorizontal();
			}
		}

		if (showButtons && list.arraySize == 0 && GUILayout.Button("+", EditorStyles.miniButton))
			list.arraySize += 1;
		
	}

	static GUILayoutOption miniButtonWidth = GUILayout.Width(20f);

	static void ShowButtons(SerializedProperty list, int index, EditorListOption options)
	{
		//if(GUILayout.Button("▼", EditorStyles.miniButtonLeft, miniButtonWidth))
		//	list.MoveArrayElement(index, index + 1);

		bool moveButtons = (options & EditorListOption.MoveButtons) != 0;
		bool addDelButtons = (options & EditorListOption.AddDelButtons) != 0;

		if (moveButtons)
		{
			if (GUILayout.Button("▲", EditorStyles.miniButtonLeft, miniButtonWidth))
			{
				GUI.FocusControl(""); // Label에 포커스가 있는 경우 화면갱신이 안되므로 focus를 없애준다.
				list.MoveArrayElement(index, index - 1);
			}
			if (GUILayout.Button("▼", addDelButtons ? EditorStyles.miniButtonMid : EditorStyles.miniButtonRight, miniButtonWidth))
			{
				GUI.FocusControl(""); // Label에 포커스가 있는 경우 화면갱신이 안되므로 focus를 없애준다.
				list.MoveArrayElement(index, index + 1);
			}
		}
		if(addDelButtons)
		{
			if (GUILayout.Button("+", moveButtons ? EditorStyles.miniButtonMid : EditorStyles.miniButtonLeft, miniButtonWidth))
				list.InsertArrayElementAtIndex(index);
			if (GUILayout.Button("-", EditorStyles.miniButtonRight, miniButtonWidth))
			{
				int oldSize = list.arraySize;
				list.DeleteArrayElementAtIndex(index);
				if (list.arraySize == oldSize)
					list.DeleteArrayElementAtIndex(index);
			}
		}

	}
}