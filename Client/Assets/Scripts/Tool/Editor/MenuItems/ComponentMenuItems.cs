using UnityEditor;
using UnityEngine;
using System.Collections;

static public class ComponentMenuItems  {

	[MenuItem("CONTEXT/Component/Move Up To Top")]
	public static void MoveUpToTop(MenuCommand menuCmd)
	{
		// 가장 위로 올린다.
		Component comp = menuCmd.context as Component;
		for(int i=0; i<20; i++)
			UnityEditorInternal.ComponentUtility.MoveComponentUp(comp);
	}

	[MenuItem("CONTEXT/Component/Move Down To Bottom")]
	public static void MoveDownToBottom(MenuCommand menuCmd)
	{
		// 가장 아래로 올린다.
		Component comp = menuCmd.context as Component;
		for (int i = 0; i < 20; i++)
			UnityEditorInternal.ComponentUtility.MoveComponentDown(comp);
	}

	[MenuItem("CONTEXT/Component/Find the Resource path(번들 디버깅용)")]
	public static void PickThisGameObject(MenuCommand menuCmd)
	{
		Component comp = menuCmd.context as Component;
		string path = FrEditorUtil.GetPrefabPath(comp.gameObject);
		Debug.Log("Path: " + path);
	}
}
