#pragma warning disable 0618 // obsolete feature
using UnityEngine;
using UnityEditor;
using System;
using System.Collections.Generic;
using System.IO;

/// <summary>
/// Texture Atlas들의 작업을 위한 편의성 기능.
/// 
/// 동작방식: '해당 Atlas 프리팹' 또는 '소스 이미지가 있는 폴더' 둘 중 하나를 선택하고 AtlasMaker창을 여는 경우, Maker창의 요소를 자동으로 채워 넣어준다.
/// </summary>
public class AtlasMakerSettingHelper
{
	static string _srcImgPath;
	static string _prefabDir;
	static string _prefabPath;
	static string _prefabName;

	static UIAtlas _atlas;
	//string _prefabPath;
	//string _prefabDir;

	//static Material _mat;
	static string _matPath;

	static public void DoCheck()
	{
		UIAtlas selectedAtlas = null;
		if (Selection.activeObject != null)
		{
			GameObject atlasGo = Selection.activeObject as GameObject;
			if (atlasGo != null)
				selectedAtlas = atlasGo.GetComponent<UIAtlas>();
		}
		string selectedFolder = NGUIEditorTools.GetSelectionFolder();
		_DoRuleCheck(selectedAtlas, selectedFolder);
	}

	static void _DoRuleCheck(UIAtlas selectedAtlas, string selectedDir)
	{
		FrDebug.Log("SelectedDir: " + selectedDir);

		/////////////////////////////////////////
		// atlas 에셋을 선택한 경우!!
		if (selectedAtlas != null)
		{
			// 표준 Atlas폴더 내의 Atlas선택한 경우
			if (new DirectoryInfo(selectedDir + "AtlasImages/").Exists)
			{
				_DoWork(selectedDir + "AtlasImages/", selectedDir, selectedAtlas.name);
				return;
			}

			// 캐릭터 Face작업인 경우
			//if (selectedDir.Contains("Illust/Character"))
			//{
			//	int pos0 = selectedDir.IndexOf("/Character/");
			//	pos0 += "/Character/".Length;
			//	int pos1 = selectedDir.IndexOf("/", pos0);

			//	int characterNo = int.Parse(selectedDir.Substring(pos0, pos1 - pos0));

			//	string srcImgPath = "Assets/Images/Character/" + characterNo + "/FaceAtlas/" + selectedAtlas.name + "/";
			//	_DoWork(srcImgPath, selectedDir, selectedAtlas.name);
			//	return;
			//}
		}

		/////////////////////////////////////////
		// 소스 이미지들이 있는 폴더를 선택한 경우
		else
		{
			// 표준 Atlas폴더 내의  'Images'폴더를 선택한 경우
			if (FrUtil.GetLastSegmentFromPath(selectedDir) == "AtlasImages")
			{
				string prefabDir = FrUtil.GetAssetPathFromFullPath(new DirectoryInfo(selectedDir).Parent.FullName);
				string prefabName = new DirectoryInfo(selectedDir).Parent.Name;
				_DoWork(selectedDir, prefabDir, prefabName);
				return;
			}

			// 캐릭터 Face작업인 경우
			//if (selectedDir.Contains("Assets/Images/Character/") &&  selectedDir.Contains("FaceAtlas/face_"))
			//{
			//	int pos0 = selectedDir.IndexOf("/Character/");
			//	pos0 += "/Character/".Length;
			//	int pos1 = selectedDir.IndexOf("/", pos0);
				
			//	int characterNo = int.Parse(selectedDir.Substring(pos0, pos1 - pos0));
				
			//	string prefabDir = "Assets/MyResources/Images/Illust/Character/" + characterNo + "/FaceAtlas/";
			//	string prefabName = FrUtil.GetLastSegmentFromPath(selectedDir);
			//	FrDebug.Log(prefabDir);
			//	FrDebug.Log(prefabName);
			//	_DoWork(selectedDir, prefabDir, prefabName);
			//	return;
			//}
		}
	}

	static void _DoWork(string srcImgPath, string prefabDir, string prefabName)
	{
		FrDebug.Assert(srcImgPath.EndsWith("/"));
		FrDebug.Assert(prefabDir.EndsWith("/"));
		FrDebug.Assert(new DirectoryInfo(srcImgPath).Exists, "Directory Not Exists: " + srcImgPath);
		FrDebug.Assert(new DirectoryInfo(prefabDir).Exists, "Directory Not Exists: " + prefabDir);

		_srcImgPath = srcImgPath;
		_prefabDir = prefabDir;
		_prefabName = prefabName;
		
		// atlas config
		NGUISettings.allow4096 = false;
		NGUISettings.atlasTrimming = true;
		NGUISettings.atlasPadding = 2;
		NGUISettings.atlasPMA = false;
		NGUISettings.unityPacking = true; // 현재 스프라이트가 거의 가득 찬 상태에서 NGUI패킹을 하면 아틀라스 사이즈가 더 커져버려서 유니티 패킹으로 전환함.
		NGUISettings.forceSquareAtlas = true;

		// 캐릭터 Face아틀라스는 alpha Trim을 하지 않는다. (UISprite처럼 'padding'값에 의해 vertex에 padding을 줄 수 없기 때문)
		if(prefabDir.Contains("Illust/Character"))
			NGUISettings.atlasTrimming = false;

		// AtlasMaker창에서 쓰일  atlas및 소스 image들을 미리 선택해 놓는다.
		//_prefabDir = prefabPath;
		_prefabPath = _prefabDir + prefabName + ".prefab";

		_atlas = _CreateOrGetAtlas();
		NGUISettings.atlas = _atlas;

		DirectoryInfo dirInfo = new DirectoryInfo(_srcImgPath);
		FileInfo[] fileInfoes = dirInfo.GetFiles();
		List<UnityEngine.Object> objList = new List<UnityEngine.Object>();
		for (int i = 0; i < fileInfoes.Length; i++)
		{
			string assetPath = FrUtil.GetAssetPathFromFullPath(fileInfoes[i].FullName);
			UnityEngine.Object obj = AssetDatabase.LoadAssetAtPath(assetPath, typeof(Texture));
			objList.Add(obj);
		}
		Selection.objects = objList.ToArray();
	}

	static UIAtlas _CreateOrGetAtlas()
	{
		int dot = _prefabPath.LastIndexOf('.');
		_matPath = _prefabPath.Substring(0, dot) + ".mat";

		UIAtlas atlas = null;
		GameObject go = AssetDatabase.LoadAssetAtPath(_prefabPath, typeof(GameObject)) as GameObject;
		if (go != null)
			atlas = go.GetComponent<UIAtlas>();
		if (atlas != null)
			return atlas;

		// create material
		Material mat = AssetDatabase.LoadAssetAtPath(_matPath, typeof(Material)) as Material;
		if (mat == null)
		{
			Shader shader = Shader.Find("Unlit/Transparent Colored");
			mat = new Material(shader);
			// Save the material
			AssetDatabase.CreateAsset(mat, _matPath);
			AssetDatabase.Refresh();
			// Reload
			mat = AssetDatabase.LoadAssetAtPath(_matPath, typeof(Material)) as Material;
		}
		// create prefab
		UnityEngine.Object prefab = (go != null) ? go : PrefabUtility.CreateEmptyPrefab(_prefabPath);

		// Create a new game object for the atlas
		go = new GameObject(_prefabName);
		go.AddComponent<UIAtlas>().spriteMaterial = mat;

		// Update the prefab
		PrefabUtility.ReplacePrefab(go, prefab);
		UnityEngine.Object.DestroyImmediate(go);
		AssetDatabase.SaveAssets();
		AssetDatabase.Refresh();
		// Reload
		go = AssetDatabase.LoadAssetAtPath(_prefabPath, typeof(GameObject)) as GameObject;
		atlas = go.GetComponent<UIAtlas>();
		return atlas;
	}

	static UIAtlas _FindFirstAtlasOnPath(string path)
	{
		DirectoryInfo dirInfo = new DirectoryInfo(path);
		FileInfo[] fileInfoes = dirInfo.GetFiles();
		//List<UnityEngine.Object> objList = new List<UnityEngine.Object>();
		for (int i = 0; i < fileInfoes.Length; i++)
		{
			string assetPath = FrUtil.GetAssetPathFromFullPath(fileInfoes[i].FullName);
			GameObject obj = AssetDatabase.LoadAssetAtPath(assetPath, typeof(GameObject)) as GameObject;
			if (obj != null)
			{
				return obj.GetComponent<UIAtlas>();
			}
		}
		return null;
	}
}
