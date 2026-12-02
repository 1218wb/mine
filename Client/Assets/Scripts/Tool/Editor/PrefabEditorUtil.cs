#pragma warning disable  612, 618 // EditorUtility.ReconnectToLastPrefab

using UnityEngine;
using System.Collections;
using System.Collections.Generic;
using System.Reflection;
using UnityEditor;
using System.Linq;
using System.IO;
using System;
using System.Text;

public class PrefabEditorUtil
{
	readonly static string UI_PREFAB_ROOT_DIRECTORY = FrameworkConst.RESOURCE_ROOT_DIR + "GUI";
	readonly static string SFX_PREFAB_ROOT_DIRECTORY = FrameworkConst.RESOURCE_ROOT_DIR + "Effects/Sfx";
	readonly static string SFX_TUTORIAL_ROOT_DIRECTORY = FrameworkConst.RESOURCE_ROOT_DIR + "Tutorials";

	static int _modifyCnt = 0;
	static GameObject _origPrefabGo = null;
	static GameObject _origNestedPrefabAsset = null;
	static StringBuilder _resultString;
	static PrefabTag _prefabTag; // 작업대상인 prefabTag
	//임시로 이곳에..
	[MenuItem("Tools/NestedPrefab/ReplaceAll", false, 10)]
	static public void DoReplaceNestedPrefab()
	{
		if (Selection.gameObjects.Length == 0)
		{
			FrEditorUtil.MsgBox("먼저 원본 NestedPrefab을 선택하세요");
			return;
		}

		DoReplaceNestedPrefab(Selection.gameObjects[0], false);
	}
	static public void DoReplaceNestedPrefab(GameObject origPrefabGo, bool onlyInScene = false)
	{
		_modifyCnt = 0;

		//string guid = _getPrefabGUID(Selection.gameObjects[0]);
		//FrDebug.Log(guid);

		PrefabTag tag = origPrefabGo.GetComponent<PrefabTag>();
		if (tag == null)
		{
			FrEditorUtil.MsgBox("대상에 PrefabTag 컴포넌트가 없습니다");
			return;
		}

		if (!FrEditorUtil.ConfirmMsgBox("Nested Prefab 교체작업을 시작합니다"))
			return;

		ReplaceNestedPrefab2(origPrefabGo, onlyInScene);

		// Clean
		_prefabTag = null;
		_origPrefabGo = null;
		_origNestedPrefabAsset = null;
	}
	static public void ReplaceNestedPrefab2(GameObject origPrefabGo, bool replaceInScene)
	{
		_PrepareReplacing(origPrefabGo);

		if (replaceInScene)
			_ReplaceInSene();
		else
			_ReplaceThoughAllAssets();

		EditorUtility.ClearProgressBar();

		if (_modifyCnt > 20)
			_resultString.AppendLine("...");

		if (!replaceInScene)
			_resultString.Insert(0, "" + _modifyCnt + "개의 UI Prefab이 수정되었습니다.\n\n");
		else
			_resultString.Insert(0, "" + _modifyCnt + "개를 완료했습니다.\n\n");

		string s = _resultString.ToString();
		FrDebug.Log(s);
		FrEditorUtil.MsgBox(s);

	}

	public static void FindNestedPrefabReferences(GameObject origPrefabGo)
	{
		_PrepareReplacing(origPrefabGo);
		_ReplaceThoughAllAssets(true);
		EditorUtility.ClearProgressBar();

		string s = _resultString.ToString();
		FrDebug.Log(s);
		FrEditorUtil.MsgBox(s);
	}

	static void _PrepareReplacing(GameObject origPrefabGo)
	{
		_origPrefabGo = origPrefabGo;
		string origNestedPrefabPath = FrEditorUtil.GetPrefabPath(origPrefabGo);
		if (string.IsNullOrEmpty(origNestedPrefabPath))
		{
			FrEditorUtil.MsgBox("PrefabPath를 얻을 수 없습니다: " + origPrefabGo.name);
			return;
		}

		_prefabTag = _origPrefabGo.GetComponent<PrefabTag>();
		if (_prefabTag == null)
		{
			FrEditorUtil.MsgBox("대상에 PrefabTag 컴포넌트가 없습니다");
			return;
		}

		_resultString = new StringBuilder();
		_origNestedPrefabAsset = AssetDatabase.LoadAssetAtPath(origNestedPrefabPath, typeof(GameObject)) as GameObject;

		if (_origNestedPrefabAsset == null)
		{
			FrEditorUtil.MsgBox("Nested Prefab 원본 에셋을 로드할 수 없습니다");
			return;
		}
	}

	static void _ReplaceThoughAllAssets(bool onlyFindRef = false)
	{
		FileInfo[] allPrefabFiles = GetAllPrefabFiles(UI_PREFAB_ROOT_DIRECTORY, SFX_PREFAB_ROOT_DIRECTORY, SFX_TUTORIAL_ROOT_DIRECTORY);

		PrefabTag prefabTag = _origPrefabGo.GetComponent<PrefabTag>();

		string progTitle = onlyFindRef ? "NestedPrefab 참조 찾기" : "NestedPrefab 교체";
		// 모든 UI Prefab을 로드하여 검사한다
		//
		for (int i = 0; i < allPrefabFiles.Length; i++)
		{
			FileInfo f = allPrefabFiles[i];
			string assetPath = f.FullName.Substring(f.FullName.IndexOf("Assets"));

			EditorUtility.DisplayProgressBar(progTitle, "checking " + assetPath, (float)(i + 1) / (float)allPrefabFiles.Length);

			// 자기 자신이면 skip
			if (prefabTag.guid == AssetDatabase.AssetPathToGUID(assetPath))
				continue;

			GameObject workingPrefabAsset = AssetDatabase.LoadAssetAtPath(assetPath, typeof(GameObject)) as GameObject;
			GameObject workingPrefabInst = PrefabUtility.InstantiatePrefab(workingPrefabAsset) as GameObject;

			PrefabTag[] tags = workingPrefabInst.GetComponentsInChildren<PrefabTag>(true);
			
			// tag가 일치하는 prefab이 들어 있는가
			bool found = Array.Exists(tags, tag => (tag.gameObject != workingPrefabInst && prefabTag.guid == tag.guid));

			bool modified = false;

			if(found)
			{
				if (onlyFindRef)
				{
					_modifyCnt++;
					if (_modifyCnt < 20)
					{
						_resultString.AppendLine("[" + assetPath + "]");
						foreach (PrefabTag tag in tags)
						{
							if (tag.gameObject != workingPrefabAsset && prefabTag.guid == tag.guid)
								_resultString.AppendLine("       - " + tag.gameObject.name);
						}
					}
				}
				else
				{
					NestedPrefabReplaceHelper helper = new NestedPrefabReplaceHelper(prefabTag.guid, _origNestedPrefabAsset, workingPrefabInst);
					modified = helper.DoReplacePrefab();
					modified = true;
					if (modified)
					{
						_modifyCnt++;
						if (_modifyCnt < 20)
						{
							_resultString.AppendLine("[" + assetPath + "]");
							foreach (string goName in helper._replacedLogs)
								_resultString.AppendLine("       - " + goName);
						}
					}
				}
			}
			
			bool dontSaveForDebugging = false;

			if (dontSaveForDebugging)
			{
				// 디버깅을 위해, 교체작업된 working prefab을 장면에 남겨 놓는다.
				if (!modified)
					GameObject.DestroyImmediate(workingPrefabInst);
			}
			else
			{
				// 교체작업이 된 working prefab은 저장한다.
				if (modified)
					PrefabEditorUtil.SavePrefab(workingPrefabInst, true);

				// 장면에서 workingPrefab을 제거한다.
				GameObject.DestroyImmediate(workingPrefabInst);
			}

			// 메모리 정리
			Resources.UnloadUnusedAssets();
			//System.GC.Collect();
		}
	}
	static Transform _FindRoot(Transform t)
	{
		while (t.parent != null)
			t = t.parent;
		return t;
	}
	static void _ReplaceInSene()
	{
		List<PrefabTag> tags = new List<PrefabTag>();

#if USE_SCENEMANAGER_GETROOTGAMEOBJECTS // 5.3.1p1 이상에서만 동작
		GameObject[] sceneRootObjs = UnityEngine.SceneManagement.SceneManager.GetActiveScene().GetRootGameObjects();
		foreach (GameObject sceneRootObj in sceneRootObjs)
		{
			tags.AddRange(sceneRootObj.GetComponentsInChildren<PrefabTag>(true));
		}
#else
		PrefabTag[] tagsInResources = Resources.FindObjectsOfTypeAll(typeof(PrefabTag)) as PrefabTag[];
		foreach (PrefabTag tag in tagsInResources)
		{
			if (PrefabUtility.GetPrefabType(tag.gameObject) == PrefabType.PrefabInstance)
				tags.Add(tag);
		}
#endif
		// tag가 일치하는 prefab이 들어 있는가
		bool found = tags.Exists(tag => ( _prefabTag.guid == tag.guid));
		if (!found)
			return;

		HashSet<Transform> roots = new HashSet<Transform>();

		foreach (PrefabTag tag in tags)
		{
			// 자기 자신이면 skip
			//if (currentlySelectedObj == tag)
			//{
			//	FrDebug.Log("Skip");
			//	continue;
			//}
			Transform root = _FindRoot(tag.transform);
			if (!roots.Contains(root))
				roots.Add(root);
		}

		int totalReplaceCnt = 0;

		foreach (Transform root in roots)
		{
			NestedPrefabReplaceHelper helper = new NestedPrefabReplaceHelper(_prefabTag.guid, _origNestedPrefabAsset, root.gameObject);
			helper.DoReplacePrefab();
			totalReplaceCnt += helper._oldNestPrefabs.Count;
			
			_resultString.AppendLine("" + totalReplaceCnt + "개의 NestedPrefab을 교체했습니다");
		}
		//for (int i = 0; i < objects.Length; ++i)
		//{
		//	PrefabTag tag2 = objects[i];
		//	if(tag2 == tag)
		//		continue;

		//	GameObject go2 = tag2.gameObject;
		//	EditorUtility.DisplayProgressBar("장면 내 NestedPrefab 교체", "checking " + go2.name, (float)(i + 1) / (float)allPrefabFiles.Length);

		//	if (tag2.guid != tag.guid)
		//		continue;

		//	replaceHelper.ReplaceNestedPrefab(go2, prefabPath);
		//}

	}

	static public FileInfo[] GetAllPrefabFiles(params string[] rootDirs)
	{
		List<FileInfo> listAll = new List<FileInfo>();
		foreach (string rootDir in rootDirs)
		{
			DirectoryInfo dirInfo = new DirectoryInfo(rootDir);
			List<FileInfo> fileInfoList = new List<FileInfo>();
			FindAllPrefabFiles(fileInfoList, dirInfo);
			listAll.AddRange(fileInfoList);
			//foreach (FileInfo info in fileInfoList)
			//	FrDebug.Log(info.FullName);
		}
		return listAll.ToArray();
	}

	static public string GetPrefabPath(GameObject go)
	{
		PrefabType type = PrefabUtility.GetPrefabType(go);
		switch (type)
		{
			case PrefabType.Prefab:
				return AssetDatabase.GetAssetPath(go);
			case PrefabType.PrefabInstance:
				return AssetDatabase.GetAssetPath(PrefabUtility.GetPrefabParent(go));
			default:
				return AssetDatabase.GetAssetPath(PrefabUtility.GetPrefabParent(go));
		}
	}

	static public void SavePrefab(GameObject go, bool reconnect)
	{
		PrefabType selectedPrefabType = PrefabUtility.GetPrefabType(go);
		//FrDebug.Log("_savePrefab - prefabType:" + selectedPrefabType);
		UnityEngine.Object prefabObj = PrefabUtility.GetPrefabObject(go);
		GameObject parentGo = go;
		while (parentGo.transform.parent)
		{
			UnityEngine.Object prefabObj2 = PrefabUtility.GetPrefabObject(parentGo.transform.parent.gameObject);
			if (prefabObj2 == prefabObj)
				parentGo = parentGo.transform.parent.gameObject;
			else
				break;
		}

		UnityEngine.Object prefabParent = PrefabUtility.GetPrefabParent(parentGo);
		FrUtil.SetDirty(go);
		if (selectedPrefabType == PrefabType.PrefabInstance || selectedPrefabType == PrefabType.DisconnectedPrefabInstance)
		{
			//FrDebug.Log("_savePrefab - DoReplacePrefab");
			PrefabUtility.ReplacePrefab(parentGo, prefabParent,
									  ReplacePrefabOptions.ConnectToPrefab);
			if (reconnect)
				EditorUtility.ReconnectToLastPrefab(parentGo);
		}

	}

	static public void FindAllPrefabFiles(List<FileInfo> fileInfoes, DirectoryInfo dirInfo)
	{
		FileInfo[] info = dirInfo.GetFiles("*.prefab");
		fileInfoes.AddRange(info);

		DirectoryInfo[] subfolders = dirInfo.GetDirectories();
		foreach (DirectoryInfo subDirInfo in subfolders)
			FindAllPrefabFiles(fileInfoes, subDirInfo);
	}

	static public string GetPrefabGUID(GameObject go)
	{
		//PrefabType type = PrefabUtility.GetPrefabType(go);
		string path = GetPrefabPath(go);

		string guid = AssetDatabase.AssetPathToGUID(path);
		return guid;
	}

}
