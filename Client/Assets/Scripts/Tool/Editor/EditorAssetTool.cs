using UnityEngine;
using System.Collections;
using UnityEditor;
using System.Collections.Generic;
using System.IO;
using System.Text;

public class EditorAssetTool
{
	public static Material[] FindMaterialsUseTexture(Texture tex)
	{
		List<Material> materials = new List<Material>();

		//Material[] objs = UnityEngine.Object.FindObjectsOfTypeIncludingAssets(typeof(Material)) as Material[];
		Material[] objs = Resources.FindObjectsOfTypeAll(typeof(Material)) as Material[];

		//FrDebug.Log("All materials:" + objs.Length);
		foreach (var o in objs)
		{
			if (!o.HasProperty("_MainTex"))
				continue;
			//FrDebug.Log("mtrl: " + o.name);
			if (o.mainTexture == tex && AssetDatabase.Contains(o.GetInstanceID()))
				materials.Add(o);
		}

		return materials.ToArray();
	}

	// Project 윈도우에서 선택된 AudioClip 이 Sfxs 폴더 내 어떤 Sfx 의 AnimEvent_PlaySound 에서
	// 참조되었는지 찾아서 결과를 Console 윈도우에 출력함
	public static bool FindSfxUsingAudioClip(UnityEngine.Object selectedObject, ref StringBuilder str)
	{
		List<string> assetPathList;

		EditorAssetTool.GetAssetPathUsingAsset(selectedObject,
			"/Resources/SFXs",
			"*.anim",
			out assetPathList);

		bool isFound = false;

		if (assetPathList.Count > 0)
		{
			isFound = true;

			foreach (string assetPath in assetPathList)
			{
				str.AppendFormat("[Sfx] ({0})\n", assetPath);
			}
		}

		return isFound;
	}
	

	public static void FindSfxUsingSelectedAsset(string searchPattern)
	{
		UnityEngine.Object selectedObject = Selection.activeObject;
		if (selectedObject == null)
		{
			FrDebug.Warning("Object should be selected");
			return;
		}

		List<string> assetPathList;

		EditorAssetTool.GetAssetPathUsingAsset(selectedObject,
			"/Resources/SFXs",
			searchPattern,
			out assetPathList);

		int defaultStringLength = 512;
#if ClientCommonDefine
		defaultStringLength = ClientCommonDefine.DefaultStringLength;
#endif
		StringBuilder str = new StringBuilder(defaultStringLength);
		str.AppendFormat("[{0}]\n", selectedObject.name);

		if (assetPathList.Count == 0)
		{
			str.AppendFormat("No result\n");
		}
		else
		{
			foreach (string assetPath in assetPathList)
			{
				str.AppendFormat("{0}\n", assetPath);
			}
		}

		FrDebug.Log(str.ToString());
	}

	public static void GetAssetPathUsingAsset(Object asset,
		string path,
		string searchPattern,
		out List<string> assetPathList)
	{
		assetPathList = new List<string>();

		string assetPath = AssetDatabase.GetAssetPath(asset);

		// anim 파일에서 AudioClip 의 GUID 로 찾을 수 있으므로
		// 찾으려는 AudioClip 의 GUID 를 얻음
		string guid = AssetDatabase.AssetPathToGUID(assetPath);

		string sfxFolderPath = Application.dataPath + path;

		// SFXs 폴더 내의 모든 파일을 검색(하위 폴더의 파일 포함)
		string[] filePaths = Directory.GetFiles(sfxFolderPath, searchPattern, SearchOption.AllDirectories);

		foreach (string filePath in filePaths)
		{
			bool isFound = false;

			string line;
			using (StreamReader file = new StreamReader(filePath))
			{
				while ((line = file.ReadLine()) != null)
				{
					if (line.Contains(guid))
					{
						isFound = true;
						break;
					}
				}
			}

			if (isFound == true)
			{
				string foundPath = filePath.Substring(Application.dataPath.Length - "Assets".Length);
				assetPathList.Add(foundPath);
			}
		}
	}

	// Project 윈도우에서 선택된 프리팹파일안에 존재하는 Sprite이름을 Console 윈도우에 출력함
	public static void PrintSpriteNamesAtlasPrefab()
	{
		UnityEngine.Object selectedImgFile = Selection.activeObject;
		if (selectedImgFile == null)
		{
			FrDebug.Warning("Object should be selected");
			return;
		}

		string path = AssetDatabase.GetAssetPath(selectedImgFile);

		int defaultStringLength = 512;
#if ClientCommonDefine
		defaultStringLength = ClientCommonDefine.DefaultStringLength;
#endif
		StringBuilder str = new StringBuilder(defaultStringLength);
		str.AppendFormat("[{0}]\n", selectedImgFile.name);

		string line;
		using (StreamReader file = new StreamReader(path))
		{
			while ((line = file.ReadLine()) != null)
			{
				if (line.Contains("name:"))
				{
					str.AppendFormat("{0}\n", line);
				}
			}
		}

		str.Append("-----------------------\n");

		FrDebug.Log(str.ToString());
	}

	// Project 윈도우에서 선택된 이미지파일이 Prefab에서 쓰이고 있는가를
	// 찾아서 결과를 Console 윈도우에 출력함
	// 개선이 필요한 부분 : 이미지를 클릭하였을 때만 기능이 보였으면 좋겠음
	//		우클릭을 할 때도 depth가 깊어져서 보였으면 좋겠음
	public static void FindAllPrefabsUsingSelectedImgAsset()
	{
		string jobTitle = "이미지를 사용하는 모든 에셋찾기";
		string[] folders = { 
							   "Assets/_Scenes", 
							   "Assets/Effect",
							   "Assets/Resources",
							   "Assets/SfxResources",
							   "Assets/Test",
						   };
		_FindReferencingAssets(jobTitle, folders, true);

//		UnityEngine.Object selectedImgFile = Selection.activeObject;
//		if (selectedImgFile == null)
//		{
//			FrDebug.Warning("Object should be selected");
//			return;
//		}

//		if (selectedImgFile.GetType() != typeof(Texture2D))
//		{
//			FrDebug.Warning("Selected Object should be Texture2D type");
//			return;
//		}

//		string selectedSpriteName = selectedImgFile.name;

//		string path = Application.dataPath + "/Resources";

//		bool isFoundInPrefab = false;

//		// Prefab 폴더 내의 모든 파일을 검색(하위 폴더의 파일 포함)
//		string[] filePaths = Directory.GetFiles(path, "*.prefab", SearchOption.AllDirectories);
//		foreach (string filePath in filePaths)
//		{
//			// LoadAssetAtPath 에 인자로 넘겨줄 경로를 편집
//			string assetPath = filePath.Substring(Application.dataPath.Length - "Assets".Length);

//			GameObject go = AssetDatabase.LoadAssetAtPath(assetPath, typeof(GameObject)) as GameObject;
//			if (go == null)
//			{
//				continue;
//			}

//			int defaultStringLength = 512;
//#if ClientCommonDefine
//			defaultStringLength = ClientCommonDefine.DefaultStringLength;
//#endif
//			StringBuilder str = new StringBuilder(defaultStringLength);
//			str.AppendFormat("[{0}]\n", selectedSpriteName);
//			str.AppendFormat("assetPath : {0}\n", assetPath);

//			bool isFound = false;

//			// UISprite 에서 사용되었는지를 확인
//			UISprite[] uiSpriteArr = go.GetComponentsInChildren<UISprite>(true);
//			foreach (UISprite sound in uiSpriteArr)
//			{
//				if (sound.spriteName == selectedSpriteName)
//				{
//					str.AppendFormat("[UISprite] {0}\n", sound.name);

//					if (isFound == false)
//					{
//						isFound = true;
//					}
//				}
//			}

//			// 사용된 적이 있다면 로그를 출력
//			if (isFound == true)
//			{
//				FrDebug.Log(str.ToString());

//				if (isFoundInPrefab == false)
//				{
//					isFoundInPrefab = true;
//				}
//			}
//		}

//		if (isFoundInPrefab == false)
//		{
//			FrDebug.Log("[" + selectedSpriteName + "] No result\n");
//		}
	}

	public static void FindDuplicatedObject()
	{
		FrEditorUtil.MsgBox("아직 테스트되지 않은 기능임 /ukyang");
#if NOT_USE
		HashSet<string> _nameSet = new HashSet<string>();

		bool isFound = false;

		int defaultStringLength = 512;
#if ClientCommonDefine
		defaultStringLength = ClientCommonDefine.DefaultStringLength;
#endif
		StringBuilder str = new StringBuilder(defaultStringLength);

		if (Selection.activeObject == null)
		{
			EditorUtility.DisplayDialog("Error", "Select Folder", "Ok");
			return;
		}

		UnityEngine.Object objSelected = Selection.activeObject;

		string sAssetFolderPath = AssetDatabase.GetAssetPath(objSelected);

		// Construct the system path of the asset folder
		string sDataPath = Application.dataPath;
		string sFolderPath = sDataPath.Substring(0, sDataPath.Length - 6) + sAssetFolderPath;

		// get the system file paths of all the files in the asset folder
		string[] aFilePaths = Directory.GetFiles(sFolderPath, "*.*", SearchOption.AllDirectories);

		// enumerate through the list of files loading the assets they represent and getting their type

		//foreach (string sFilePath in aFilePaths)
		int count = aFilePaths.Length;
		for (int i = 0; i < count; i++)
		{
			string sFilePath = aFilePaths[i];

			string sAssetPath = sFilePath.Substring(sDataPath.Length - 6);

			string objAssetName = String.Empty;

			UnityEngine.Object objAsset = AssetDatabase.LoadAssetAtPath(sAssetPath, typeof(UnityEngine.Object));
			if (objAsset != null)
			{
				objAssetName = objAsset.name;
				if (_nameSet.Contains(objAssetName) == true)
				{
					str.AppendFormat("{0}\n", objAssetName);

					if (isFound == false)
					{
						isFound = true;
					}
				}
				else
				{
					_nameSet.Add(objAssetName);
				}
			}

			EditorUtility.DisplayProgressBar("Check Duplicated Object Name", objAssetName, (float)i / (float)count);
		}

		EditorUtility.ClearProgressBar();

		if (isFound == false)
		{
			str.AppendFormat("No Duplicated Object\n");
		}

		FrDebug.Log(str.ToString());
#endif
	}

	public static void FindAllUiAssetsUsingThePrefab()
	{
		string jobTitle = "프리팹을 참조하는 UI, Effect찾기";
		string[] folders = { 
							   "Assets/Resources/GUI",
							   "Assets/Resources/Effects",
						   };
		_FindReferencingAssets(jobTitle, folders, false);
	}

	public static void FindAllAssetsUsingTheScript()
	{
		string jobTitle = "스크립트에 종속된 에셋찾기";
		string[] folders = { 
							   "Assets/_Scenes", 
							   "Assets/Effect",
							   "Assets/Resources",
							   "Assets/SfxResources",
							   "Assets/Test",
							   "Assets/ThirdParty",
						   };
		_FindReferencingAssets(jobTitle, folders, true);
	}

	static void _FindReferencingAssets(string jobTitle, string[] targetFolders, bool showConfirmMsgForMoreSearch)
	{
		EditorUtility.DisplayProgressBar(jobTitle, "준비중...", 0);

		StringBuilder resultString = new StringBuilder();

		Object assetObj = Selection.objects[0];
		string target = AssetDatabase.GetAssetPath(assetObj.GetInstanceID());
		FrDebug.Log("<color=yellow>스크립트에 종속된 에셋찾기(" + target + ")..</color>");

		string progressTitle = jobTitle + ": " + target;


		string[] guids = AssetDatabase.FindAssets(null, targetFolders);
		guids = guids.Distinct(); // AssetDatabase.FindAssets()결과는 중복값이 들어 있어 이를 제거.

		string[] paths = new string[guids.Length];
		for (int i = 0; i < guids.Length; i++)
			paths[i] = AssetDatabase.GUIDToAssetPath(guids[i]);

		int cntFound = 0;
		int MAX_CNT_FOR_RESULTMSGBOX = 20;

		for (int i = 0; i < paths.Length; ++i)
		{
			string path = paths[i];

			if (!path.EndsWith("unity", System.StringComparison.OrdinalIgnoreCase)
				&& !path.EndsWith("prefab", System.StringComparison.OrdinalIgnoreCase))
				continue;

			if (target == path)
				continue;

			string foundNotice = (cntFound == 0) ? string.Empty : string.Format("({0}개를 찾음) ", cntFound);
			EditorUtility.DisplayProgressBar(progressTitle, string.Format("{0}Search({1}／{2}): {3}", foundNotice, i, paths.Length, path), (float)i / paths.Length);

			bool justFound = false;
			string[] ss = AssetDatabase.GetDependencies(new string[] { path });
			foreach (var s in ss)
			{
				if (s == target)
				{
					cntFound++;
					justFound = true;
					FrDebug.Log("[" + cntFound + "] " + path);
					if (cntFound <= MAX_CNT_FOR_RESULTMSGBOX)
					{
						resultString.Append(path);
						resultString.Append("\n");
					}
					Debug.Log("<color=cyan>" + path + "</color>");
					break;
				}
			}
			
			if (showConfirmMsgForMoreSearch && justFound && cntFound == 1)
			{
				EditorUtility.ClearProgressBar();
				if (!FrEditorUtil.ConfirmMsgBox("1개의 에셋을 발견했습니다. 계속 검색하시겠습니까?"))
					break;
			}
			
			//Object[] obj = AssetDatabase.LoadAllAssetsAtPath(path);
			//if (obj == null)
			//	continue;

			//foreach (Object o in obj)
			//	FrDebug.Log(obj.ToString());
		}

		if (cntFound > MAX_CNT_FOR_RESULTMSGBOX)
		{
			resultString.Append("외 " + (cntFound-MAX_CNT_FOR_RESULTMSGBOX) + " 개 발견.");
			resultString.Append("\n");
		}

		string foundMsg = "총 " + cntFound + "개의 에셋을 찾았습니다.";
		FrDebug.Log("<color=yellow>" + foundMsg + "</color>");

		EditorUtility.ClearProgressBar();

		FrEditorUtil.MsgBox(foundMsg + "\n\n" + resultString);
		Debug.Log(foundMsg + "\n\n" + resultString);
		//FrDebug.Log("총 " + foundObjs.Length + "개의 오브젝트를 찾았습니다");
		//if (foundObjs.Length > 0)
		//	Selection.objects = new Object[] { foundObjs[0] };

		//foreach (Object o in objects)
		//{
		//	FrDebug.Log(o.ToString());
		//}
	}

	//// 여러 텍스쳐들의 텍스쳐 임포트 설정을 인스펙터로 일괄적으로 변경하기 위해
	//// 폴더를 선택하고 "Select All Texture Assets" 를 클릭하면
	//// 선택한 폴더 이하의 모든 텍스쳐가 선택됨. 이후 인스펙터로 임포트 설정을 바꾸면 됨.
	//public static void SelectSameTypeObjectsInFolder()
	//{
	//	// 선택한 폴더 이하의 모든 오브젝트를 검색함
	//	UnityEngine.Object[] objs = Selection.GetFiltered(typeof(UnityEngine.Object), SelectionMode.DeepAssets);

	//	List<UnityEngine.Object> newSelections = new List<UnityEngine.Object>();

	//	foreach (UnityEngine.Object obj in objs)
	//	{
	//		System.Type refType = obj.GetType();

	//		// 텍스쳐만 새로운 셀렉션으로 만듬
	//		if (refType == typeof(UnityEngine.Texture2D))
	//		{
	//			newSelections.Add(obj);
	//		}
	//	}

	//	Selection.objects = newSelections.ToArray();
	//}

	public static void SelectAllCoreUis()
	{
		UnityEngine.Object[] objs = Selection.GetFiltered(typeof(UnityEngine.Object), SelectionMode.DeepAssets);
		List<UnityEngine.Object> newSelections = new List<UnityEngine.Object>();
		foreach (UnityEngine.Object obj in objs)
		{
			GameObject go = obj as GameObject;
			if (go == null)
				continue;
			UiCtrl uiCtrl = go.GetComponent<UiCtrl>();
			if (uiCtrl != null && uiCtrl._isAPKCoreUi)
			{
				newSelections.Add(obj);
			}
		}
		Selection.objects = newSelections.ToArray();
	}

	public static void SelectFBXsInFolder(bool onlyAnimFBX)
	{
		UnityEngine.Object[] objs = Selection.GetFiltered(typeof(UnityEngine.Object), SelectionMode.DeepAssets);
		List<UnityEngine.Object> newSelections = new List<UnityEngine.Object>();
		foreach (UnityEngine.Object obj in objs)
		{
			ModelImporter importer = AssetImporter.GetAtPath(AssetDatabase.GetAssetPath(obj.GetInstanceID())) as ModelImporter;
			if(importer != null)
			{
				if (onlyAnimFBX && importer.defaultClipAnimations.IsNullOrEmpty() && importer.clipAnimations.IsNullOrEmpty())
					continue;
				newSelections.Add(obj);
			}
		}
		Selection.objects = newSelections.ToArray();
	}

	//public static void SelectCharacterModelsInFolder()
	//{
	//	UnityEngine.Object[] objs = Selection.GetFiltered(typeof(UnityEngine.Object), SelectionMode.DeepAssets);
	//	List<UnityEngine.Object> newSelections = new List<UnityEngine.Object>();
	//	foreach (UnityEngine.Object obj in objs)
	//	{
	//		GameObject go = obj as GameObject;
	//		if (go == null)
	//			continue;
	//		if (go.GetComponent<CharacterModel>() != null)
	//		{
	//			newSelections.Add(obj);
	//		}
	//	}
	//	Selection.objects = newSelections.ToArray();
	//}

	//public static void SelectMaterialObjectsInFolder(System.Type type)
	//{
	//	EditorUtility.DisplayProgressBar("Selection Tool", "Searching..", 0);
	//	// 선택한 폴더 이하의 모든 오브젝트를 검색함
	//	UnityEngine.Object[] objs = Selection.GetFiltered(typeof(UnityEngine.Object), SelectionMode.DeepAssets);

	//	List<UnityEngine.Object> newSelections = new List<UnityEngine.Object>();

	//	foreach (UnityEngine.Object obj in objs)
	//	{
	//		System.Type refType = obj.GetType();

	//		// 텍스쳐만 새로운 셀렉션으로 만듬
	//		if (refType == type)
	//		{
	//			newSelections.Add(obj);
	//		}
	//	}

	//	Selection.objects = newSelections.ToArray();
	//	EditorUtility.ClearProgressBar();
	//}

	public enum MaterialType
	{
		Opaque,
		AlphaBlend,
		AdditiveColor,
	}

	public static void CreateMaterialsForSelection(MaterialType type)
	{
		bool created = false;
		foreach (UnityEngine.Object o in Selection.objects)
		{
			Texture tex = o as Texture;
			if (tex == null)
				continue;
			CreateMaterialAssetForTexture(tex, type);
			created = true;
		}
		if (!created)
			SfxEditorUtil.MsgBox("The selected asset is not a valid texture!");
	}

	public static Material CreateMaterialAssetForTexture(Texture tex, MaterialType type)
	{
		string texPath = AssetDatabase.GetAssetPath(tex);
		int pos = texPath.LastIndexOf('.');
		string mtrlPath = (pos == -1) ? texPath : texPath.Substring(0, pos);
		mtrlPath += type == MaterialType.AdditiveColor ? "_mat(add).mat" : "_mat.mat";
		Material mtrl = AssetDatabase.LoadAssetAtPath(mtrlPath, typeof(Material)) as Material;
		if (mtrl)
		{
			//SfxEditorUtil.MsgBox("The material asset already exists : " + mtrlPath);
			//created = true;
			return mtrl;
		}
		string shaderName = "";
		switch (type)
		{
			case MaterialType.AlphaBlend:
				shaderName = "Unlit/Transparent Colored";
				break;
			case MaterialType.AdditiveColor:
				shaderName = "Unlit/Additive Colored";
				break;
		}
		mtrl = new Material(Shader.Find(shaderName));
		mtrl.mainTexture = tex;
		AssetDatabase.CreateAsset(mtrl, mtrlPath);
		AssetDatabase.SaveAssets();
		return mtrl;
	}

}
