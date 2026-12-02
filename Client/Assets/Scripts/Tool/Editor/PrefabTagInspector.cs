using UnityEngine;
using UnityEditor;
using System.Collections;
using System.Linq;

[CustomEditor(typeof(PrefabTag))]
public class PrefabTagInspector : Editor {

	public override void OnInspectorGUI()
	{
		EditorGUIUtility.labelWidth = 80f;
		PrefabTag prefabTag = target as PrefabTag;

		string newGuid = EditorGUILayout.TextField("GUID", prefabTag.guid);
		if (newGuid != prefabTag.guid)
		{
			prefabTag.guid = newGuid;
			FrUtil.SetDirty(prefabTag, false);
		}

		EditorGUILayout.BeginHorizontal();

		if (GUILayout.Button("Fill GUID"))
		{
			GUI.FocusControl("");

			//string path = _getPrefabPath(prefabTag.gameObject);
			//if (string.IsNullOrEmpty(path))
			//{
			//	EngineEditorUtil.MsgBox("Prefab 경로를 얻을 수 없습니다");
			//	return;
			//}
			prefabTag.guid = PrefabEditorUtil.GetPrefabGUID(prefabTag.gameObject);// AssetDatabase.AssetPathToGUID(path);
			FrUtil.SetDirty(prefabTag, false);
		}

		
		if (GUILayout.Button("Select"))
		{
			string assetPath = AssetDatabase.GUIDToAssetPath(prefabTag.guid);
			Object asset = AssetDatabase.LoadAssetAtPath(assetPath, typeof(GameObject));
			Selection.objects = new Object[] { asset };
			EditorGUIUtility.PingObject(asset);
			//GameObject origPrefabAsset = AssetDatabase.LoadAssetAtPath(assetPath, typeof(GameObject)) as GameObject;
			//CopyNestedPrefab(prefabTag.gameObject, origPrefabAsset); 
		}
		if (GUILayout.Button("ReplaceInScene"))
		{
			string assetPath = AssetDatabase.GUIDToAssetPath(prefabTag.guid);
			GameObject asset = AssetDatabase.LoadAssetAtPath(assetPath, typeof(GameObject)) as GameObject;
			//Selection.objects = new Object[] { asset };

			PrefabEditorUtil.DoReplaceNestedPrefab(asset, true);
		}
		if (GUILayout.Button("ReplaceAll"))
		{
			string assetPath = AssetDatabase.GUIDToAssetPath(prefabTag.guid);
			GameObject asset = AssetDatabase.LoadAssetAtPath(assetPath, typeof(GameObject)) as GameObject;
			//Selection.objects = new Object[] { asset };

			PrefabEditorUtil.DoReplaceNestedPrefab(asset, false);

			//Test(prefabTag.gameObject);
		}

		EditorGUILayout.EndHorizontal();

		EditorGUILayout.BeginHorizontal();
		if (GUILayout.Button("참조찾기", GUILayout.Width(100)))
		{
			if (!FrEditorUtil.ConfirmMsgBox("이 NestedPrefab을 포함하는 모든 Prefab을 찾으시겠습니까?"))
				return;
			string assetPath = AssetDatabase.GUIDToAssetPath(prefabTag.guid);
			GameObject asset = AssetDatabase.LoadAssetAtPath(assetPath, typeof(GameObject)) as GameObject;
			PrefabEditorUtil.FindNestedPrefabReferences(asset);
		}
		EditorGUILayout.EndHorizontal();
	}

	void Test(GameObject go)
	{
		//bool found1;
		
		//Transform[] trs = Selection.GetTransforms(SelectionMode.Deep | SelectionMode.DeepAssets);
		//Transform[] trs = go.GetComponentsInChildren<Transform>(true);
		Transform[] trs = go.GetComponents<Transform>();

		//found1 = false;
		foreach (Transform tr in trs)
		{
			Component[] components = tr.GetComponents<Component>();
			for (int i = 0; i < components.Length; i++)
			{
				FrDebug.Log("-----------------------------------------------------");
				Component c = components[i];
				if (c == null)
				{
					FrDebug.Log(tr.name + " has an empty script attached in position: " + i);
					//found1 = true;
				}
				else
				{
					System.Type t = c.GetType();
					FrDebug.Log("Type: " + t + ", TypeFullName=" + t.FullName + ", BaseClass=" + t.BaseType.FullName + ", IsClass=" + t.IsClass + ",IsEnum=" + t.IsEnum + ", attributes=" + t.Attributes);

					FrDebug.Log("InstanceID: " + c.GetInstanceID());

					System.Reflection.FieldInfo[] fieldInfo = t.GetFields();
					foreach (System.Reflection.FieldInfo info in fieldInfo)
					{
						object value = info.GetValue(c);
						FrDebug.Log("Field:" + info.Name + " Value:" + (value == null ? "null" : value.ToString()));
					}

					System.Reflection.PropertyInfo[] propertyInfo = t.GetProperties();
					foreach (System.Reflection.PropertyInfo info in propertyInfo)
					{
						object value = info.GetValue(c, null);
						FrDebug.Log("Prop:" + info.Name + " Value:" + (value==null ? "null" : value.ToString()));
						
					}
					FrDebug.Log("Found component " + c);
				}
			}
		}
	}

	private void CopyNestedPrefab(GameObject destGo, GameObject srcGo)
	{
		// srcGo를 로드 후, destGo의 property들을 복사한 뒤, destGo를 대체시킨다.
		//

		// srcGo의 instance
		GameObject srcInstObj = PrefabUtility.InstantiatePrefab(srcGo) as GameObject;

		// destGo의 property들을 복사
		Component[] components = srcInstObj.GetComponents<Component>();

		foreach (Component compo in components)
		{
			if (compo.GetType() == typeof(Transform))
				continue;
			FrDebug.Log(compo.GetType().ToString()) ;


		}

	}

	//string _getPrefabPath(GameObject go)
	//{
	//	Object parentObject = PrefabUtility.GetPrefabParent(go);
	//	return AssetDatabase.GetAssetPath(parentObject);
	//}
	//string _getPrefabGUID(GameObject go)
	//{
	//	//PrefabType type = PrefabUtility.GetPrefabType(go);
	//	string path = _getPrefabPath(go);

	//	string guid = AssetDatabase.AssetPathToGUID(path);
	//	return guid;
	//}


}
