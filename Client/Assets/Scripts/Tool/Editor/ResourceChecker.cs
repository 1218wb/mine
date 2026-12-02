using UnityEngine;
using UnityEditor;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Text;
using System.Linq;
using System.Text.RegularExpressions;

public class ResourceChecker
{
	class SpriteCheckData
	{
		public string _atlasName;
		public string _spriteName;
		public bool _used = false;

		public SpriteCheckData(string atlasName, string spriteName)
		{
			_atlasName = atlasName;
			_spriteName = spriteName;
		}
	}

	[MenuItem ( "ResourceChecker/Check Sprite")]
	public static void CheckSprite()
	{
		FrDebug.Log("@CheckSprite*********************************************************");
		string[] excludeSpNameArr = { ResourcesPath.CashIcon, ResourcesPath.IdolPointIcon, 
										ResourcesPath.MileageIcon, ResourcesPath.FriendPointIcon };
		string[] excludeSpNameArr1 = new string[4 + ResourcesPath.ColorLineSpriteNames.Length];
		excludeSpNameArr.CopyTo(excludeSpNameArr1, 0);
		ResourcesPath.ColorLineSpriteNames.CopyTo(excludeSpNameArr1, 4);
		CheckSpriteInternal(excludeSpNameArr1);
	}

	private static void CheckSpriteInternal(string[] excludeSpNameArr)
	{
		Dictionary<string, SpriteCheckData> dict = new Dictionary<string, SpriteCheckData>();

		// Atlas 폴더 내의 모든 파일을 검색(하위 폴더의 파일 포함)
		string path = Application.dataPath + "/Atlas";
		string[] filePaths = Directory.GetFiles(path, "*.prefab", SearchOption.AllDirectories);
		foreach (string filePath in filePaths)
		{
			// LoadAssetAtPath 에 인자로 넘겨줄 경로를 편집
			string assetPath = filePath.Substring(Application.dataPath.Length - "Assets".Length);

			GameObject go = AssetDatabase.LoadAssetAtPath(assetPath, typeof(GameObject)) as GameObject;
			if (go == null)
			{
				continue;
			}
			UIAtlas atlas = go.GetComponent<UIAtlas>();
			foreach (string spName in atlas.GetListOfSprites())
			{
				if (dict.ContainsKey(spName) == false)
				{
					SpriteCheckData data = new SpriteCheckData(atlas.name, spName);
					dict.Add(spName, data);
				}
				else
				{
					SpriteCheckData data = dict[spName];
					FrDebug.Log("Duplicated SpriteName [" + data._atlasName + "]:" + data._spriteName +
						", [" + atlas.name + "]:" + spName);
				}
			}
		}

		
		// 예외 이름 처리
		foreach (string spName in excludeSpNameArr)
		{
			SpriteCheckData data = dict[spName];
			data._used = true;
		}
		

		// Prefab 폴더 내의 모든 파일을 검색(하위 폴더의 파일 포함)
		path = Application.dataPath + "/Resources/Prefab";
		filePaths = Directory.GetFiles(path, "*.prefab", SearchOption.AllDirectories);
		foreach (string filePath in filePaths)
		{
			// LoadAssetAtPath 에 인자로 넘겨줄 경로를 편집
			string assetPath = filePath.Substring(Application.dataPath.Length - "Assets".Length);

			GameObject go = AssetDatabase.LoadAssetAtPath(assetPath, typeof(GameObject)) as GameObject;
			if (go == null)
			{
				continue;
			}

			// UISprite 에서 사용되었는지를 확인
			UISprite[] uiSpriteArr = go.GetComponentsInChildren<UISprite>(true);
			foreach (UISprite sprite in uiSpriteArr)
			{
				if (dict.ContainsKey(sprite.spriteName) == true)
				{
					SpriteCheckData data = dict[sprite.spriteName];
					data._used = true;
				}
			}
		}

		/**
		
		// Db 데이터 검색
		foreach (GirlTypeDbData dbData in GirlTypeDbMgr.Instance.GetDbDataDic().Values)
		{
			if (dict.ContainsKey(dbData.iconSpName) == true)
			{
				SpriteCheckData data = dict[dbData.iconSpName];
				data._used = true;
			}
			if (dict.ContainsKey(dbData.waitSpName) == true)
			{
				SpriteCheckData data = dict[dbData.waitSpName];
				data._used = true;
			}
			if (dict.ContainsKey(dbData.panelBgSpName) == true)
			{
				SpriteCheckData data = dict[dbData.panelBgSpName];
				data._used = true;
			}
			if (dict.ContainsKey(dbData.panelFgSpName) == true)
			{
				SpriteCheckData data = dict[dbData.panelFgSpName];
				data._used = true;
			}
		}
		
		foreach (JobTypeDbData dbData in JobTypeDbMgr.Instance.GetDbDataDic().Values)
		{
			if (dict.ContainsKey(dbData.iconSpName) == true)
			{
				SpriteCheckData data = dict[dbData.iconSpName];
				data._used = true;
			}
		}
		foreach (EmoticonDbData dbData in EmoticonDbMgr.Instance.GetDbDataDic().Values)
		{
			if (dict.ContainsKey(dbData.resName) == true)
			{
				SpriteCheckData data = dict[dbData.resName];
				data._used = true;
			}
		}
		**/
		// 출력
		foreach (SpriteCheckData data in dict.Values)
		{
			if (data._used == false)
			{
				FrDebug.Log("NotUsed SpriteName [" + data._atlasName + "]:" + data._spriteName);
			}
		}
	}

	[MenuItem("ResourceChecker/Check Caption")]
	public static void CheckCaption()
	{
		FrDebug.Log("@CheckCaption*********************************************************");
		CheckCaptionInternal();
	}

	//[MenuItem("CONTEXT/Component/Find Component In Assets")]
	//public static void FindComponentInAssets(MenuCommand menuCmd)
	//{
	//		System.Type targetType = menuCmd.context.GetType();
	//}

	

	private static void OnSearchForReferences(Object obj)
	{
		string final = "";
		List<Object> matches = new List<Object>();

		int iid = Selection.activeInstanceID;
		if (AssetDatabase.IsMainAsset(iid))
		{
			// only main assets have unique paths
			string path = AssetDatabase.GetAssetPath(iid);
			// strip down the name
			final = System.IO.Path.GetFileNameWithoutExtension(path);
		}
		else
		{
			FrDebug.Log("Error Asset not found");
			return;
		}

		// get everything
		Object[] _Objects = Resources.FindObjectsOfTypeAll(typeof(Object));

		//loop through everything
		foreach (Object go in _Objects)
		{
			// needs to be an array
			Object[] g = new Object[1];
			g[0] = go;

			// All objects
			Object[] depndencies = EditorUtility.CollectDependencies(g);
			foreach (Object o in depndencies)
				if (string.Compare(o.name.ToString(), final) == 0)
					matches.Add(go);// add it to our list to highlight
		}
		Selection.objects = matches.ToArray();
		matches.Clear(); // clear the list 
	}

	public static Object[] GetAssetsOfType(System.Type type, string fileExtension)
	{
		List<Object> tempObjects = new List<Object>();
		DirectoryInfo directory = new DirectoryInfo(Application.dataPath);
		FileInfo[] goFileInfo = directory.GetFiles("*" + fileExtension, SearchOption.AllDirectories);

		int i = 0; int goFileInfoLength = goFileInfo.Length;
		FileInfo tempGoFileInfo; string tempFilePath;
		Object tempGO;
		for (; i < goFileInfoLength; i++)
		{
			tempGoFileInfo = goFileInfo[i];
			if (tempGoFileInfo == null)
				continue;

			
			tempFilePath = tempGoFileInfo.FullName;
			tempFilePath = tempFilePath.Replace(@"\", "/").Replace(Application.dataPath, "Assets");

			EditorUtility.DisplayProgressBar("진행상태", "checking " + tempFilePath, (float)(i + 1) / (float)goFileInfo.Length);
		
			//FrDebug.Log(tempFilePath + "\n" + Application.dataPath);

			tempGO = AssetDatabase.LoadAssetAtPath(tempFilePath, typeof(Object)) as Object;
			if (tempGO == null)
			{
				FrDebug.Warning("Skipping Null");
				continue;
			}
			else if (tempGO.GetType() != type)
			{
				FrDebug.Warning("Skipping " + tempGO.GetType().ToString());
				continue;
			}

			tempObjects.Add(tempGO);
		}

		EditorUtility.ClearProgressBar();

		return tempObjects.ToArray();
	}

	private static void CheckCaptionInternal()
	{
		/*--
		Dictionary<string, bool> dict = new Dictionary<string, bool>();

		foreach (CapDataDb dbData in CapDbMgr.Instance.GetDbDataDic().Values)
		{
			if (dict.ContainsKey(dbData.id) == false)
			{
				dict.Add(dbData.id, false);
			}
		}

		// Atlas 폴더 내의 모든 파일을 검색(하위 폴더의 파일 포함)
		string path = Application.dataPath + "/Resources/Prefab";
		string[] filePaths = Directory.GetFiles(path, "*.prefab", SearchOption.AllDirectories);

		foreach (string filePath in filePaths)
		{
			// LoadAssetAtPath 에 인자로 넘겨줄 경로를 편집
			string assetPath = filePath.Substring(Application.dataPath.Length - "Assets".Length);

			GameObject go = AssetDatabase.LoadAssetAtPath(assetPath, typeof(GameObject)) as GameObject;
			if (go == null)
			{
				continue;
			}

			// UISprite 에서 사용되었는지를 확인
			FrUILocalize[] uiLocalizeArr = go.GetComponentsInChildren<FrUILocalize>(true);
			foreach (FrUILocalize localize in uiLocalizeArr)
			{
				if (dict.ContainsKey(localize.key) == true)
				{
					dict[localize.key] = true;
				}
			}
		}

		path = Application.dataPath + "/RbScripts";
		filePaths = Directory.GetFiles(path, "*.cs", SearchOption.AllDirectories);

		foreach (string filePath in filePaths)
		{
			// LoadAssetAtPath 에 인자로 넘겨줄 경로를 편집
			string assetPath = filePath.Substring(Application.dataPath.Length - "Assets".Length);

			GameObject go = AssetDatabase.LoadAssetAtPath(assetPath, typeof(GameObject)) as GameObject;
			if (go == null)
			{
				continue;
			}

			// RbUILocalize 에서 사용되었는지를 확인
			FrUILocalize[] uiLocalizeArr = go.GetComponentsInChildren<FrUILocalize>(true);
			foreach (FrUILocalize localize in uiLocalizeArr)
			{
				if (dict.ContainsKey(localize.key) == true)
				{
					dict[localize.key] = true;
				}
			}
		}
		
		// Db 데이터 검색
		foreach (ActiveSkillDbData dbData in ActiveSkillDbMgr.Instance.GetDbDataDic().Values)
		{
			if (dict.ContainsKey(dbData.nameCapId) == true)
			{
				dict[dbData.nameCapId] = true;
			}
			if (dict.ContainsKey(dbData.descCapId) == true)
			{
				dict[dbData.descCapId] = true;
			}
		}
		foreach (AreaDbData dbData in AreaDbMgr.Instance.GetDbDataDic().Values)
		{
			if (dict.ContainsKey(dbData.nameCapId) == true)
			{
				dict[dbData.nameCapId] = true;
			}
		} 
		foreach (CharacterActionDbData dbData in CharacterActionDbMgr.Instance.GetDbDataDic().Values)
		{
			if (dict.ContainsKey(dbData.dmgCapId) == true)
			{
				dict[dbData.dmgCapId] = true;
			}
		}
		foreach (StageDbData dbData in StageDbMgr.Instance.GetDbDataDic().Values)
		{
			if (dict.ContainsKey(dbData.nameCapId) == true)
			{
				dict[dbData.nameCapId] = true;
			}
		}
		
		// 출력
		foreach (string capId in dict.Keys)
		{
			if (dict[capId] == false)
			{
				//FrDebug.Log("NotUsed SpriteName [" + capId + "]:");
			}
		}
		--*/
	}

	[MenuItem("ResourceChecker/Check Sfx")]
	public static void CheckSfx()
	{
		FrDebug.Log("@CheckSfxDb*********************************************************");
		CheckSfxInternal();
	}

	private static void CheckSfxInternal()
	{
		FrDebug.Error("SfxDB가 바뀌어서 수정해야 함");

		//Dictionary<string, bool> dict = new Dictionary<string, bool>();

//#pragma warning disable 0219 // unused variable
//		List<string> notUseFileList = new List<string>();
//#pragma warning restore 0219

		//foreach (SfxDef dbData in SfxDB.Instance.GetDbDataDic().Values)
		//{
		//	if (dict.ContainsKey(dbData.id) == false)
		//	{
		//		dict.Add(dbData.id, false);
		//	}
		//}

		//// Atlas 폴더 내의 모든 파일을 검색(하위 폴더의 파일 포함)
		//string path = Application.dataPath + "/Resources/Effects";
		//string[] filePaths = Directory.GetFiles(path, "*.prefab", SearchOption.AllDirectories);

		//FrDebug.Log("NotUse Sfx *********************************************************");

		//foreach (string filePath in filePaths)
		//{
		//	// LoadAssetAtPath 에 인자로 넘겨줄 경로를 편집
		//	string assetPath = filePath.Substring(Application.dataPath.Length - "Assets".Length);

		//	GameObject go = AssetDatabase.LoadAssetAtPath(assetPath, typeof(GameObject)) as GameObject;
		//	if (go == null)
		//	{
		//		continue;
		//	}

		//	bool isGameObjDb = false;

		//	foreach (string id in dict.Keys)
		//	{
		//		SfxDef dbData = SfxDB.Instance.GetDef(id);

		//		if (dbData.prefabNameKor == go.name)
		//		{
		//			dict[id] = true;
		//			isGameObjDb = true;
		//			break;
		//		}

		//		if (dbData.prefabNameEng == go.name)
		//		{
		//			dict[id] = true;
		//			isGameObjDb = true;
		//			break;
		//		}

		//		if (dbData.prefabNameJpn == go.name)
		//		{
		//			dict[id] = true;
		//			isGameObjDb = true;
		//			break;
		//		}
		//	}

		//	if(!isGameObjDb)
		//	{
		//		FrDebug.Log("NotUse Sfx [" + go.name + "]:");
		//	}
		//}

		//FrDebug.Log("NotFile Sfx *********************************************************");

		//// 출력
		//foreach (string Id in dict.Keys)
		//{
		//	if (dict[Id] == false)
		//	{
		//		FrDebug.Log("NotFile Sfx [" + Id + "]:");
		//	}
		//}
	}

	[MenuItem("ResourceChecker/Find All 'Unlocalized' Texts")]
	public static void FindAllUnlocalizedTexts()
	{
		if (!FrEditorUtil.ConfirmMsgBox("로컬라이즈 하지 않은 모든 텍스트를 Scripts폴더와 UILabel을 검색합니다. 시작할까요?"))
			return;

		// I18N.Translate( "haha");
		try
		{
			EditorUtility.DisplayProgressBar("스크립트 검색중", "Wait..", 0);
			//이 cs파일만을 테스트 대상으로 할때 사용//
			List<FileInfo> allScriptFiles = FrUtil.FindAllFiles("ResourceChecker.cs", "Assets/Scripts/Tool/Editor");
			//List<FileInfo> allScriptFiles = FrUtil.FindAllFiles("*.cs", "Assets/Scripts");
			//Regex commentRemover = new Regex("/\\*(?:.|[\\n\\r])*?\\*/"); // http://blog.ostermiller.org/find-comment
			Regex commentRemover = new Regex("(?:/\\*(?:[^*]|(?:\\*+[^*/]))*\\*+/)|(?://.*)");
			string exceptFunctions = "\\.Translate";
			exceptFunctions += "|MenuItem";
			exceptFunctions += "|Log";
			Regex functionRemover = new Regex(string.Format("({0}) *\\( *\\\"(.*?)\\\"", exceptFunctions));

			string pattern = "\\\"(.*?)\\\"";
			

			for (int i = 0; i < allScriptFiles.Count; i++)
			{
				FileInfo fileInfo = allScriptFiles[i];
				if (fileInfo.FullName.Contains("/Editor/"))
					continue;
				EditorUtility.DisplayProgressBar("스크립트 검색중", fileInfo.Name, (float)(i + 1) / allScriptFiles.Count);

				string text = File.ReadAllText(fileInfo.FullName);
				text = commentRemover.Replace(text, "");
				text = functionRemover.Replace(text, "");

				foreach (Match match in Regex.Matches(text, pattern))
				{
					Debug.Log(string.Format("{0}: {1}", fileInfo.Name, match.Value));
				}
			}

			EditorUtility.DisplayProgressBar("UI Prefab 검색중", "Wait..", 0);

			List<FileInfo> allPrefabFiles = FrUtil.FindAllFiles("*.prefab", "Assets/MyResources/GUI");
			for (int i = 0; i < allPrefabFiles.Count; i++)
			{
				FileInfo f = allPrefabFiles[i];
				string assetPath = f.FullName.Substring(f.FullName.IndexOf("Assets"));
				EditorUtility.DisplayProgressBar("UI Prefab 검색중", assetPath, (float)(i + 1) / (float)allPrefabFiles.Count);
				GameObject workingPrefabAsset = AssetDatabase.LoadAssetAtPath(assetPath, typeof(GameObject)) as GameObject;
				UILabel[] labels = workingPrefabAsset.GetComponentsInChildren<UILabel>(true);
				foreach (UILabel lb in labels)
				{
					if (lb.localizeOp == UILabel.LocalizationOp.Undefined || lb.localizeOp == UILabel.LocalizationOp.Never)
					{
						if (string.IsNullOrEmpty(lb.localizeKey))
							continue;
						Debug.Log(string.Format("<color=white>{0} [{1}]</color>", f.Name, FrUtil.GetPathInScene(lb.gameObject)));
					}
				}
			}

		}
		finally
		{
			EditorUtility.ClearProgressBar();
		}
	}

	class LocalizeDef2
	{
		//public int id;
		public string idString = null;
	}


	
	public class ScenarioReport1
	{
		public string fileName;
		public HashSet<int> charList = new HashSet<int>();
		public HashSet<int> skillList = new HashSet<int>();
	}

	
	[MenuItem("ResourceChecker/Show Dependencies")]
	public static void SelectDependencies()
	{
		Debug.Log("SelectDependencies:");
		Debug.Log("---------------------------");
		Object sel = Selection.activeObject;
		Object[] g = new Object[1];
		g[0] = sel;
		Object[] depndencies = EditorUtility.CollectDependencies(g);
		Selection.objects = depndencies;
		for(int i=0; i<depndencies.Length; i++)
		{
			Object o = depndencies[i];
			string assetPath = AssetDatabase.GetAssetPath(o.GetInstanceID());

			Debug.Log((i + 1).ToString() + " " + o.name + AssetDatabase.AssetPathToGUID(assetPath));
		}
		Debug.Log("---------------------------");
		Debug.Log("End of SelectDependencies");
	}

	public class MissingReferencesFinder : MonoBehaviour
	{
		[MenuItem("ResourceChecker/Show Missing Object References in scene", false, 50)]
		public static void FindMissingReferencesInCurrentScene()
		{
			var objects = GetSceneObjects();
			FindMissingReferences(ObsoleteUtil.EditorApplication_GetCurrentScene(), objects);
		}

		[MenuItem("ResourceChecker/Show Missing Object References in all scenes", false, 51)]
		public static void MissingSpritesInAllScenes()
		{
			foreach (var scene in EditorBuildSettings.scenes)
			{
				ObsoleteUtil.EditorApplication_OpenScene(scene.path);
				FindMissingReferences(scene.path, Resources.FindObjectsOfTypeAll<GameObject>());
			}
		}

		[MenuItem("ResourceChecker/Show Missing Object References in assets", false, 52)]
		public static void MissingSpritesInAssets()
		{
			var allAssets = AssetDatabase.GetAllAssetPaths();
			var objs = allAssets.Select(a => AssetDatabase.LoadAssetAtPath(a, typeof(GameObject)) as GameObject).Where(a => a != null).ToArray();

			FindMissingReferences("Project", objs);
		}


		private static void FindMissingReferences(string context, GameObject[] objects)
		{
			foreach (var go in objects)
			{
				var components = go.GetComponents<Component>();

				foreach (var c in components)
				{
					if (!c)
					{
						Debug.LogError("Missing Component in GO: " + FullPath(go), go);
						continue;
					}

					SerializedObject so = new SerializedObject(c);
					var sp = so.GetIterator();

					while (sp.NextVisible(true))
					{
						if (sp.propertyType == SerializedPropertyType.ObjectReference)
						{
							if (sp.objectReferenceValue == null
								&& sp.objectReferenceInstanceIDValue != 0)
							{
								ShowError(context, go, c.GetType().Name, ObjectNames.NicifyVariableName(sp.name));
							}
						}
					}
				}
			}
		}

		private static GameObject[] GetSceneObjects()
		{
			return Resources.FindObjectsOfTypeAll<GameObject>()
				.Where(go => string.IsNullOrEmpty(AssetDatabase.GetAssetPath(go))
					   && go.hideFlags == HideFlags.None).ToArray();
		}

		private const string err = "Missing Ref in: [{3}]{0}. Component: {1}, Property: {2}";

		private static void ShowError(string context, GameObject go, string c, string property)
		{
			Debug.LogError(string.Format(err, FullPath(go), c, property, context), go);
		}

		private static string FullPath(GameObject go)
		{
			return go.transform.parent == null
				? go.name
					: FullPath(go.transform.parent.gameObject) + "/" + go.name;
		}
	}
}


