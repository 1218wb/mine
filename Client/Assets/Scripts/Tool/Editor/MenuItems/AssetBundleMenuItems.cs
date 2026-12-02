using UnityEngine;
using System.Collections;
using UnityEditor;
using System.Collections.Generic;
using System.IO;
using System.Text;
using System;

public static class AssetBundleMenuItems
{

	//[MenuItem("Assets/AssetBundleBuilder/Add Resource/Normal")]
	//[MenuItem("AssetBundle/Add Resource - Normal")]
	//public static void AddResourceNormal()
	//{
	//	UnityEngine.Object[] objList = Selection.GetFiltered(typeof(UnityEngine.Object), SelectionMode.DeepAssets);

	//	AssetBundleBuilder.AddResource(objList, 0); // 0 이면 일반 모드
	//}

	
	//[MenuItem("Assets/AssetBundleBuilder/Add Resource/Individual")]
	//[MenuItem("AssetBundle/Add Resource - Individual")]
	//public static void AddResourceIndividual()
	//{
	//	UnityEngine.Object[] objList = Selection.GetFiltered(typeof(UnityEngine.Object), SelectionMode.DeepAssets);

	//	AssetBundleBuilder.AddResource(objList, 1); // 1 이면 선택 모드 
	//}

	//[MenuItem("Assets/AssetBundleBuilder/Remove Resource")]
	//[MenuItem("AssetBundle/Remove Resource")]
	//public static void RemoveResource()
	//{
	//	AssetBundleBuilder.RemoveResource();
	//}

	//[MenuItem("Assets/AssetBundleBuilder/Copy Resources")]
	//[MenuItem("AssetBundle/Copy Resources")]
	//public static void CopyResources()
	//{
	//	AssetBundleBuilder.CopyResources();
	//}

	//[MenuItem("Assets/AssetBundleBuilder/Delete")]
	//[MenuItem("AssetBundle/Delete")]
	//public static void Delete()
	//{
	//	AssetBundleBuilder.Delete();
	//}

	//[MenuItem("Assets/AssetBundleBuilder/CurrentRefresh")]
	//[MenuItem("AssetBundle/CurrentRefresh")]
	//public static void CurrentRefresh()
	//{
	//	AssetBundleBuilder.CurrentRefresh();
	//}

	//[MenuItem("Assets/AssetBundleBuilder/Load Resource List")]
	//[MenuItem("AssetBundle/Load Resource List")]
	//public static void LoadPatchList()
	//{
	//	AssetBundleBuilder.LoadPatchList();
	//}

	struct SpriteFindNode
	{
		public string uiName;
		public string spriteName;
	}

	[MenuItem("AssetBundle/현재 씬의 모든 UI 스프라이트 찾기")]
	public static void FindAllUISpritesAndSaveToFile()
	{
		if (UIRoot.list.Count == 0 || UIRoot.list[0] == null)
		{
			FrEditorUtil.MsgBox("UIRoot가 없습니다");
		}
		List<SpriteFindNode> nodes = new List<SpriteFindNode>();
		UISprite[] sprites = UIRoot.list[0].GetComponentsInChildren<UISprite>(true);
		foreach (UISprite sprite in sprites)
		{
			if (sprite.atlas != null)
			{
				UiCtrl ownerUi = NGUITools.FindInParents<UiCtrl>(sprite.transform.parent);
				while (ownerUi != null && !ownerUi._isRootUi && PrefabUtility.GetCorrespondingObjectFromSource(ownerUi.gameObject) == null)
					ownerUi = NGUITools.FindInParents<UiCtrl>(ownerUi.transform.parent);
				string ownerUiName = ownerUi == null ? "none" : ownerUi.name;

				SpriteFindNode node = new SpriteFindNode();
				node.uiName = ownerUiName;
				node.spriteName = (sprite.atlas as UnityEngine.Object).name + ": " + sprite.spriteName;
				nodes.Add(node);
			}
		}
		// 중복제거
		List<SpriteFindNode> uniques = new List<SpriteFindNode>();
		foreach (SpriteFindNode node in nodes)
		{
			if (uniques.FindIndex(i => i.spriteName == node.spriteName) == -1)
				uniques.Add(node);
		}
		nodes = uniques;
		// 소트
		nodes.Sort(delegate(SpriteFindNode a, SpriteFindNode b) { int n = a.uiName.CompareTo(b.uiName); if (n == 0) return a.spriteName.CompareTo(b.spriteName); else return n; });
		// 출력
		StringBuilder sb = new StringBuilder();
		foreach (var node in nodes)
			sb.Append(node.uiName + ":" + node.spriteName + "\r\n");
		string filePath = Application.dataPath + "/현재씬의 모든 스프라이트 목록.txt";
		FileManager.SaveText(filePath, sb.ToString());
		FrEditorUtil.MsgBox("저장했습니다: " + filePath);
		AssetDatabase.Refresh();
	}

	[MenuItem("AssetBundle/현재 씬의 모든 UISprite의 UIAtlas를 CoreUiAtlas로 변경")]
	public static void ChangeAllSpriteUiAtlasToCoreUiAtlas()
	{
		if (UIRoot.list.Count == 0 || UIRoot.list[0] == null)
		{
			FrEditorUtil.MsgBox("UIRoot가 없습니다");
			return;
		}

		GameObject coreUiAtlasGo = AssetDatabase.LoadAssetAtPath("Assets/GUI/Atlas/CoreUiAtlas/CoreUiAtlas.prefab", typeof(GameObject)) as GameObject;
		if (coreUiAtlasGo == null)
		{
			FrEditorUtil.MsgBox("CoreUiAtlas prefab이 없습니다");
			return;
		}
		UIAtlas coreUiAtlas = coreUiAtlasGo.GetComponent<UIAtlas>();

		UISprite[] sprites = UIRoot.list[0].GetComponentsInChildren<UISprite>(true);
		foreach (UISprite sprite in sprites)
		{
			if(sprite.atlas != null && (sprite.atlas as UnityEngine.Object).name == "UiAtlas")
				sprite.atlas = coreUiAtlas;
		}
		FrEditorUtil.MsgBox("모두 바꿨어요~");
	}

	[MenuItem("AssetBundle/'Resources'폴더에서 UiAtlas참조가 없는지 체크하기")]
	public static void CheckIfExistUiAtlasInResourcesFolder()
	{
		List<FileInfo> fileInfoes = new List<FileInfo>();
		FindAllPrefabFiles(fileInfoes, new DirectoryInfo("Assets/Resources"));

		string firstFound = null;
		int count = 0;

		for (int i = 0; i < fileInfoes.Count; i++)
		{
			FileInfo f = fileInfoes[i];
			string assetPath = f.FullName.Substring(f.FullName.IndexOf("Assets"));
			GameObject assetGo = AssetDatabase.LoadAssetAtPath(assetPath, typeof(GameObject)) as GameObject;

			UISprite[] sprites = assetGo.GetComponentsInChildren<UISprite>(true);
			foreach (UISprite sprite in sprites)
			{
				if (sprite.atlas != null && (sprite.atlas as UnityEngine.Object).name == "UiAtlas")
				{
					if (firstFound == null)
						firstFound = "Path:" + assetPath.Substring("Assets/Resources".Length + 1) + " ObjectName:" + sprite.name;
					count++;
				}
			}
		}
		if (count == 0)
			FrEditorUtil.MsgBox("발견되지 않았습니다");
		else
			FrEditorUtil.MsgBox(firstFound + "\n\n를 포함하여 " + count + "개가 발견되었습니다.");
	}

	static void FindAllPrefabFiles(List<FileInfo> fileInfoes, DirectoryInfo dirInfo)
	{
		FileInfo[] info = dirInfo.GetFiles("*.prefab");
		fileInfoes.AddRange(info);

		DirectoryInfo[] subfolders = dirInfo.GetDirectories();
		foreach (DirectoryInfo subDirInfo in subfolders)
			FindAllPrefabFiles(fileInfoes, subDirInfo);
	}

}
