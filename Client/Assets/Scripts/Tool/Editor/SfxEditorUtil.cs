using UnityEngine;
using UnityEditor;
using System.Collections;

public class SfxEditorUtil
{
	
	static string m_sfxEditRootDir = "";

	static public void SetSfxEditRootDirectory(string dir)
	{
		m_sfxEditRootDir = dir;
		EditorPrefs.SetString("SfxEditRootDir", dir);
	}
	
	static public string GetSfxEditRootDirectory()
	{
		if (m_sfxEditRootDir == "")
			m_sfxEditRootDir = EditorPrefs.GetString("SfxEditRootDir");
		return m_sfxEditRootDir;
	}
	static public bool CheckSfxEditRootDirectoryExists()
	{
		string s = GetSfxEditRootDirectory();
		return CheckDirectoryExists(s);
	}
	static public bool CheckDirectoryExists(string dir)
	{
		Object obj = AssetDatabase.LoadAssetAtPath(dir, typeof(Object));
		if(obj != null)
			return true;
		return false;
	}
	static public void MsgBox(string msg)
	{
		EditorUtility.DisplayDialog("Notice", msg, "OK");
	}

	static public bool MsgBox_OkCancel(string msg)
	{
		return EditorUtility.DisplayDialog("Notice", msg, "OK", "Cancel");
	}

	//static public GameObject GetSfxRootObject()
	//{
	//	GameObject root = GameObject.Find("_SFX_ROOT_");
	//	if (root == null)
	//	{
	//		//Camera cam = GameObject.FindFirstObjectByType(typeof(Camera)) as Camera;
	//		SfxManager sfxMgr = GameObject.FindFirstObjectByType(typeof(SfxManager)) as SfxManager;
	//		if (sfxMgr == null)
	//		{
	//			SfxUtil.Log("GetSfxRootObject() - cannot find SfxManager");
	//			return null;
	//		}
	//		root = EditorUtility.CreateGameObjectWithHideFlags("_SFX_ROOT_", HideFlags.HideAndDontSave); 
	//		root.transform.parent = sfxMgr.transform;
	//	}
	//	return root;
	//}
	//[System.Obsolete]
	//static public Transform GetSfxEditRootTransform()
	//{
	//	GameObject root = GameObject.Find("_SFX_EDIT_");
		
	//	if (root == null)
	//	{
	//		//UIRoot root = GameObject.FindFirstObjectByType(typeof(UIRoot)) as UIRoot;
	//		//Camera parentObj = GameObject.FindFirstObjectByType(typeof(Camera)) as Camera;
	//		SfxManager parentObj = GameObject.FindFirstObjectByType(typeof(SfxManager)) as SfxManager;
	//		if (parentObj == null)
	//		{
	//			SfxUtil.Log("GetSfxEditRootObject() - Cannot Find SfxManager Object");
	//			return null;
	//		}
	//		root = new GameObject("_SFX_EDIT_", typeof(UIPanel));
	//		root.transform.parent = parentObj.transform;
	//	}
	//	return root.transform;
	//}

	//static public GameObject GetSfxEditTempRootObject()
	//{
	//    GameObject root = GetSfxEditRootObject();
	//    if(!root)
	//        return null;
	//    GameObject tempRoot = GameObject.Find("_TEMP_");
	//    if(!tempRoot || tempRoot.transform.parent != root.transform)
	//    {
	//        tempRoot = new GameObject("_TEMP_");
	//        tempRoot.transform.parent = root.transform;
	//        tempRoot.transform.position.Set(0,0, SfxUtil.Z_SFX_SPRITE_LAYER0);
	//    }
	//    return tempRoot;
	//}

	static public void DrawCaptionSeparator(string text)
	{
		GUILayout.Space(4f);
		GUILayout.Space(14f);
		Rect rect = GUILayoutUtility.GetLastRect();
		rect.width = Screen.width - 20;

		GUIStyle style = new GUIStyle(EditorStyles.label);
		style.alignment = TextAnchor.MiddleCenter;

		if (Event.current.type == EventType.Repaint)
		{
			Texture2D tex = NGUIEditorTools.blankTexture;
			GUI.color = new Color(0f, 0f, 0f, 0.05f);
			
			GUI.DrawTexture(new Rect(rect.xMin, rect.yMin, rect.width, rect.height), tex);
			GUI.DrawTexture(new Rect(rect.xMin+10, rect.yMin, rect.width-20, rect.height), tex);
			GUI.DrawTexture(new Rect(rect.xMin+20, rect.yMin, rect.width-40, rect.height), tex);
			GUI.color = Color.white;

			GUI.Label(new Rect(rect.x, rect.y-1, rect.width, rect.height), text, style);
		}
		GUILayout.Space(4f);
	}

	

	static public Sfx FindOwnerContainer(GameObject go)
	{
		// �ڽ��� �Ҽӵ� SfxCotnainer�� ����
		Transform t = go.transform;
		while (t != null)
		{
			Sfx cont = t.GetComponent<Sfx>();
			if (cont)
				return cont;
			t = t.parent;
		}
		return null;
	}

	static public void ApplyPrefab(GameObject target)
	{
		// Sfx���� �� ������ ��ȯ�� prefab instance��� ��� �����ߴ� property���� ���� �Ҿ������ p
		// refab ������ property�� ��ü�Ǳ� ������ prefab apply�� ���� �� �� �ʿ䰡 �ִ�

		return; // Prefab Apply��ư�� �ش��ϴ� ������ ���� ã�� ���ߴ�

		//if(PrefabUtility.GetPrefabType(target) != PrefabType.PrefabInstance)
		//    return;
		//SfxContainer cont = FindOwnerContainer(target);

		//if(cont)
		//    FrDebug.Log("ApplyPrefab -1 ");

		//if (!cont || PrefabUtility.GetPrefabType(cont.gameObject) != PrefabType.PrefabInstance)
		//    return;
		
		//Object obj = PrefabUtility.GetPrefabParent(cont.gameObject);
		//FrDebug.Log("ApplyPrefab - " + obj.name + " " + PrefabUtility.GetPrefabType(obj));

		//PrefabUtility.ReplacePrefab(cont.gameObject, obj);
		//PrefabUtility.MergeAllPrefabInstances(target);
	}


	static public void RemoveRange<T>(ref T[] array, int index, int count)
	{
		if (array == null)
			return;
		for (int i = index; i < Mathf.Min(array.Length, index + count); ++i)
		{
			ArrayUtility.RemoveAt(ref array, index);
		}
	}


	static public int DrawParamSlotSelectionBox(string title, SfxParamSlot[] slots, int curSel, params GUILayoutOption[] options)
	{
		string[] slotNames = new string[slots.Length + 1];
		slotNames[0] = "none";
		for (int i = 0; i < slots.Length; ++i)
		{
			string name = slots[i].name;
			slotNames[i + 1] = string.IsNullOrEmpty(name) ? string.Format("no name{0}", i) : name;
		}
		int curSelTrick = (0 <= curSel && curSel < slots.Length) ? curSel + 1 : 0;
		int newSel = (title == null) ? EditorGUILayout.Popup(curSelTrick, slotNames, options)
											: EditorGUILayout.Popup(title, curSelTrick, slotNames, options);
		if (newSel != curSelTrick)
		{
			if (newSel == 0)
				return -1;
			else
				return newSel - 1;
		}
		return curSel;
	}

	static public Sfx GetOwnerContainerOfSelectedGameObject()
	{
		if (!Selection.activeGameObject)
		{
			SfxEditorUtil.MsgBox("Select your SFX Object first!");
			return null;
		}
		Sfx container = SfxUtil.GetOwnerSfx(Selection.activeGameObject);
		if (!container)
		{
			SfxEditorUtil.MsgBox("Select your SFX Object first!");
			return null;
		}
		return container;
	}
}
