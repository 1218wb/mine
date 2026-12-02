#pragma warning disable 0618 // obsolete feature
using UnityEngine;
using UnityEditor;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Text;
using System.Linq;
using System.Text.RegularExpressions;

public class ReosurceFindToolWindow : EditorWindow
{
	Vector2 _scroll = Vector2.zero;

	[MenuItem("Tools/Resource Find Tool")]
	static void StaticInit()
	{
		ReosurceFindToolWindow wnd = (ReosurceFindToolWindow)EditorWindow.GetWindow(typeof(ReosurceFindToolWindow));
		wnd.titleContent = new GUIContent("Resource Find");
		wnd.Init();
		wnd.Show();
	}

	void Init()
	{

	}

	public enum EntryType
	{
		Label,
		Sprite,
		GoName,
		//Script,
	}

	public struct Entry
	{
		public EntryType type;
		public string fileName;
		public string keyword;
		public string labelPath; //UILabel 씬 내 경로.

		public UISpriteData sprite; // 스프라이트 검색

		public Entry(EntryType type, string fileName, string keyword, string labelPath = null) { this.type = type; this.fileName = fileName; this.keyword = keyword; this.labelPath = labelPath; sprite = null;  }
	}
	List<Entry> _searchResult = new List<Entry>();

	EditorPrefInt _maxResultCnt = new EditorPrefInt("ResourceFindTool.maxResultCnt", 1000);
	PrefString _fileNameFilter = new PrefString("ResourceFindTool.fileNameFilter");
	int _selectedEntry = -1;
	static UIFont _normalFont;
	static NGUIAtlas _uiAtlas;
	PrefString _componentName = new PrefString("ResourceFindTool.componentName");

	class SpriteMapValue {
		public bool isValid = true;
		public List<Entry> entries = new List<Entry>();
		public bool expand = false; // 결과 조회창에서 entries를 펼칠 것인가
	}
	static Dictionary<string, SpriteMapValue> _spriteMap = new Dictionary<string, SpriteMapValue>();

	enum JobType
	{
		None,
		FindBoldLabel,
		FindSpriteUse,
		FindComponent, // Script의 경우는 'Resource Check Tool / 이 스크립트를 사용하는 에셋 찾기'를 사용할 수 있으나 내장 컴포넌트는 못찾으므로 여기서 직접 구현한다. 
	}
	JobType _jobType = JobType.None;

	void OnGUI()
	{
		GUILayout.BeginHorizontal();
		GUILayout.Label("결과 갯수 제한");
		_maxResultCnt.value = EditorGUILayout.IntField(_maxResultCnt.value, GUILayout.Width(100));
		GUILayout.FlexibleSpace();
		GUILayout.Label("파일필터");
		_fileNameFilter.value = EditorGUILayout.TextField(_fileNameFilter.value, GUILayout.Width(300));
		GUILayout.EndHorizontal();

		//////////////////////////////////////////////////////////////////////////////////////
		// Bold폰트 찾기

		if (GUILayout.Button("모든 Bold폰트 레이블 찾기", GUILayout.Width(200)))
		{
			if (FrEditorUtil.ConfirmMsgBox("실행할까요?"))
			{
				_jobType = JobType.FindBoldLabel;
				_searchResult = FindAllBoldLabels(_maxResultCnt.value, false);
				_SaveResult("모든 Bold폰트 레이블", _searchResult);
				_selectedEntry = -1;
			}
		}

        //////////////////////////////////////////////////////////////////////////////////////
        // UIAtlas -> NGUIAtlas로 컨버팅
        {
            GUILayout.BeginHorizontal();

            bool convert = GUILayout.Button("모든 Sprite의 UIAtlas를 NGUIAtlas로 교체", GUILayout.Width(200));
            if (convert)
            {
                try
                {
                    if (FrEditorUtil.ConfirmMsgBox("실행할까요?"))
                    {
                        _jobType = JobType.FindBoldLabel;
                        _searchResult = ReplaceAllSpriteAtlas();
                        FrEditorUtil.MsgBox("완료했습니다.");
                    }
                }
				finally
				{
				}
			}
            GUILayout.EndHorizontal();
        }
        //////////////////////////////////////////////////////////////////////////////////////
        // Bold찾아서 일반+커스텀Bold로 컨버팅
        {
            GUILayout.BeginHorizontal();

			bool convert = GUILayout.Button("모든 Bold레이블을 일반폰트로 변환하기", GUILayout.Width(200));
			GameObject go = EditorGUILayout.ObjectField("일반폰트", _normalFont == null ? null : _normalFont.gameObject, typeof(GameObject), false) as GameObject;
			_normalFont = (go == null) ? null : go.GetComponent<UIFont>();

			GUILayout.EndHorizontal();

			if (convert)
			{
				FrApplication.UseTranslatedMaker = false;
				try
				{
					if (FrEditorUtil.ConfirmMsgBox("실행할까요?"))
					{
						_jobType = JobType.FindBoldLabel;
						_searchResult = FindAllBoldLabels(-1, true);
						FrEditorUtil.MsgBox("완료했습니다.");
					}
				}
				finally
				{
				}
				FrApplication.UseTranslatedMaker = true;
			}
		}

		////////////////////////////////////////////////////////////////////////////////////////
		GUILayout.BeginHorizontal();
		{
			// Sprite 찾기
			if (GUILayout.Button("Atlas Sprite 찾기", GUILayout.Width(200)))
			{
				if (_uiAtlas == null)
					FrEditorUtil.MsgBox("UIAtlas를 지정하세요");
				else if (FrEditorUtil.ConfirmMsgBox("실행할까요?"))
				{
					_jobType = JobType.FindSpriteUse;
					_spriteMap = FindSprites(_maxResultCnt.value);
				}
			}
            _uiAtlas = EditorGUILayout.ObjectField("UIAtlas", _uiAtlas == null ? null : _uiAtlas, typeof(GameObject), false) as NGUIAtlas;
		}
		GUILayout.EndHorizontal();
		////////////////////////////////////////////////////////////////////////////////////////
		// 컴포넌트 찾기
		GUILayout.BeginHorizontal();
		{
			bool clicked = GUILayout.Button("컴포넌트 찾기", GUILayout.Width(200));
			_componentName.value = EditorGUILayout.TextField("이름 입력", _componentName.value, GUILayout.Width(EditorGUIUtility.labelWidth + 200));
			GUILayout.Label("또는 이곳에 해당 컴포넌트를 드랍");
			Object obj = EditorGUILayout.ObjectField(null, typeof(Component), true, GUILayout.Width(EditorGUIUtility.labelWidth + 10));
			if (obj != null)
				_componentName.value = obj.GetType().ToString();
			if (clicked)
			{
				if (FrEditorUtil.ConfirmMsgBox("실행할까요?"))
				{
					_jobType = JobType.FindComponent;
					_searchResult = FindComponent(_componentName.value, _maxResultCnt.value);
				}
			}
		}
		GUILayout.EndHorizontal();
		////////////////////////////////////////////////////////////////////////////////////////
		// 아무거나 테스트
		if (GUILayout.Button("Do Anything", GUILayout.Width(200)))
		{
			if (FrEditorUtil.ConfirmMsgBox("실행할까요?"))
				_searchResult = DoAnything(_maxResultCnt.value);
		}

		/////////////////////////////////////////////////////////////////////////////////////////

		GUILayout.Space(10);
		if (_jobType == JobType.FindBoldLabel || _jobType== JobType.FindComponent)
			_DrawResult(_searchResult);
		else if (_jobType == JobType.FindSpriteUse)
			_DrawSpriteMap(_spriteMap);


	}

	void _DrawSpriteMap(Dictionary<string, SpriteMapValue> map)
	{
		GUILayout.BeginHorizontal();
		GUILayout.Label("Sprite이름", EditorStyles.boldLabel);
		GUILayout.FlexibleSpace();
		GUILayout.Label("오류여부", EditorStyles.boldLabel, GUILayout.Width(100));
		GUILayout.Label("사용 갯수", EditorStyles.boldLabel, GUILayout.Width(50));
		GUILayout.Label("버튼", EditorStyles.boldLabel, GUILayout.Width(200));
		GUILayout.EndHorizontal();

		_scroll = GUILayout.BeginScrollView(_scroll);

		foreach(KeyValuePair<string, SpriteMapValue> item in map)
		{
			GUILayout.BeginHorizontal();
			//if (_selectedEntry == i)
			//	GUI.color = Color.yellow;

			GUILayout.Label(item.Key);//, GUILayout.Width(Screen.width - 50 - 25));
			GUILayout.FlexibleSpace();
			GUILayout.Label(item.Value.isValid ? string.Empty : "이름오류", GUILayout.Width(100));
			GUILayout.Label(item.Value.entries.Count.ToString(), GUILayout.Width(50));
			if (GUILayout.Button(item.Value.expand ? "접기" : "펼치기", GUILayout.Width(200)) && item.Value.entries.Count > 0)
				item.Value.expand = !item.Value.expand;
			
			GUI.color = Color.white;
			FrEditorUtil.FillRect(new Rect(0, 0, Screen.width, 1), new Color(1, 1, 1, 0.1f));
			GUILayout.EndHorizontal();

			if (item.Value.expand)
			{
				GUI.color = Color.cyan;
				for (int i = 0; i < item.Value.entries.Count; i++)
				{
					GUILayout.BeginHorizontal();
					Entry entry = item.Value.entries[i];
					GUILayout.Label(string.Format("       {0} ({1})", entry.fileName, entry.labelPath));
					GUILayout.FlexibleSpace();
					if (GUILayout.Button("열기", GUILayout.Width(100)))
					{
						_OpenScriptOrPrefab(entry);
					}
					GUILayout.EndHorizontal();
				}
				GUI.color = Color.white;
			}
		}
		GUILayout.EndScrollView();
	}

	void _DrawResult(List<Entry> entries)
	{
		_scroll = GUILayout.BeginScrollView(_scroll);
		
		
		for (int i = 0; i < entries.Count; i++)
		{
			string msg = string.Empty;

			Entry entry = entries[i];
			switch(entry.type)
			{
				case EntryType.Label:
				case EntryType.GoName:
				case EntryType.Sprite:
					msg = string.Format("{0}. {1}: {2}", i + 1, entry.fileName, entry.keyword);
					break;
			}
			if (entry.labelPath != null)
				msg += "(" + entry.labelPath + ")";

			GUILayout.BeginHorizontal();
			if (_selectedEntry == i)
				GUI.color = Color.yellow;

			GUILayout.Label(msg, GUILayout.Width(Screen.width - 50 - 25));
			
			if (GUILayout.Button("열기", GUILayout.Width(50)))
			{
				_selectedEntry = i;
				_OpenScriptOrPrefab(entry);
			}
			
			GUI.color = Color.white;
			FrEditorUtil.FillRect(new Rect(0, 0, Screen.width, 1), new Color(0.5f, 0.5f, 0.5f, 1f));
			GUILayout.EndHorizontal();
		}
		GUILayout.EndScrollView();
	}

	void _GotoKeyword(string fileName, string keyword)
	{
		string text = File.ReadAllText(fileName);
		int idx = text.IndexOf(keyword);
		int lineNum = 1;
		if (idx != -1)
		{
			text = text.Substring(0, idx);
			lineNum = text.Count(x => x == '\n') + 1;
		}
		//UnityEditorInternal.InternalEditorUtility.OpenFileAtLineExternal(fileName, lineNum);
		AssetDatabase.OpenAsset(AssetDatabase.LoadAssetAtPath(fileName, typeof(MonoScript)), lineNum);
	}

	class LocalizeDef2
	{
		//public int id;
		public string idString = null;
	}

    List<Entry> ReplaceAllSpriteAtlas()
    {
        List<Entry> entries = new List<Entry>();
        try
        {
			List<FileInfo> allPrefabFiles = FrUtil.FindAllFiles("*.prefab", "Assets/Resources/GUI", "Assets/Resources/Effects/Sfx");
			//List<FileInfo> allPrefabFiles = FrUtil.FindAllFiles("*.prefab", "Assets/Resources/GUI/AAA");

			Dictionary<string, NGUIAtlas> atlasDic = new Dictionary<string, NGUIAtlas>();

            for (int i = 0; i < allPrefabFiles.Count; i++)
            {
                FileInfo fileInfo = allPrefabFiles[i];
                if (!string.IsNullOrEmpty(_fileNameFilter.value) && !fileInfo.FullName.ToLower().Contains(_fileNameFilter.value.ToLower()))
                    continue;

                string assetPath = fileInfo.FullName.Substring(fileInfo.FullName.IndexOf("Assets"));
				string filePathForReport = fileInfo.FullName;
				int idx = filePathForReport.IndexOf("\\Assets\\");
				if (idx != -1)
					filePathForReport = filePathForReport.Substring(idx + 8);

				EditorUtility.DisplayProgressBar("UI Prefab 검색중", assetPath, (float)(i + 1) / (float)allPrefabFiles.Count);
                GameObject workingPrefabAsset = AssetDatabase.LoadAssetAtPath(assetPath, typeof(GameObject)) as GameObject;
                bool modified = false;
                UISprite[] sprites = workingPrefabAsset.GetComponentsInChildren<UISprite>(true);
                foreach (UISprite sp in sprites)
                {
                    if (sp.atlas is UIAtlas)
                    {
                        string path = PrefabEditorUtil.GetPrefabPath((sp.atlas as UIAtlas).gameObject);
                        NGUIAtlas nguiAtlas;
                        if (atlasDic.TryGetValue(path, out nguiAtlas))
                        {
                        }
                        else
                        {
                            string path2 = path.Substring(0, path.Length - 6) + "asset";
                            Object newAtlas = AssetDatabase.LoadAssetAtPath(path2, typeof(Object));
                            nguiAtlas = newAtlas as NGUIAtlas;
                            atlasDic.Add(path, nguiAtlas);
                        }
                        sp.atlas = nguiAtlas;
						modified = true;

						string pathInScene = FrUtil.GetPathInScene(sp.gameObject);
						if(pathInScene.Length > 2 + workingPrefabAsset.name.Length)
							pathInScene = pathInScene.Substring(2 + workingPrefabAsset.name.Length); // Prefab이름으로 시작하게 되는데 이를 떼어버린다.
						entries.Add(new Entry(EntryType.Sprite, filePathForReport, string.Empty, pathInScene));


					}
                }
				if (modified)
				{
					Debug.Log(assetPath);
					EditorUtility.SetDirty(workingPrefabAsset);
					PrefabUtility.SavePrefabAsset(workingPrefabAsset);
				}
				//GameObject.DestroyImmediate(workingPrefabAsset, );
					
			}
        }
        finally
        {
            EditorUtility.ClearProgressBar();
        }
        return entries;
    }

    List<Entry> FindAllBoldLabels(int maxResultCnt = -1, bool convertToCustomBold = false)
	{
		List<Entry> entries = new List<Entry>();

		if (convertToCustomBold && _normalFont == null)
		{
			FrEditorUtil.MsgBox("먼저 일반폰트 프리팹을 지정해야 합니다.");
			return entries;
		}

		try
		{
			List<FileInfo> allPrefabFiles = FrUtil.FindAllFiles("*.prefab", "Assets/Resources/GUI", "Assets/Resources/Effects/Sfx");
			for (int i = 0; i < allPrefabFiles.Count; i++)
			{
				FileInfo fileInfo = allPrefabFiles[i];
				if (!string.IsNullOrEmpty(_fileNameFilter.value) && !fileInfo.FullName.ToLower().Contains(_fileNameFilter.value.ToLower()))
					continue;

				string assetPath = fileInfo.FullName.Substring(fileInfo.FullName.IndexOf("Assets"));
				EditorUtility.DisplayProgressBar("UI Prefab 검색중", assetPath, (float)(i + 1) / (float)allPrefabFiles.Count);
				GameObject workingPrefabAsset = AssetDatabase.LoadAssetAtPath(assetPath, typeof(GameObject)) as GameObject;
				bool modified = false;
				UILabel[] labels = workingPrefabAsset.GetComponentsInChildren<UILabel>(true);
				foreach (UILabel lb in labels)
				{
					//if(!convertToCustomBold)
					//{
					//	// Child에 들어있는 NestedPrefab이면 제외한다.
					//	PrefabTag nestedPrefab = NGUITools.FindInParents<PrefabTag>(lb.gameObject);
					//	if (nestedPrefab != null && nestedPrefab.transform.parent != null)
					//		continue;
					//}

					bool foundNoBBCode = (lb.bitmapFont != null && (lb.bitmapFont as Object).name == "MainFont");

					

					bool foundOldFont = (lb.bitmapFont != null && (lb.bitmapFont as Object).name == "MainFont_Bold");
					if (foundOldFont || foundNoBBCode)
					{
						if (foundNoBBCode)
						{
							if (lb.customBold && lb.supportEncoding == false)
							{
								lb.supportEncoding = true;
								modified = true;
							}
						}

						if (foundOldFont && convertToCustomBold)
						{
							lb.customBold = true;
							lb.bitmapFont = _normalFont;
							modified = true;
						}	

						string pathInScene = FrUtil.GetPathInScene(lb.gameObject);
						pathInScene = pathInScene.Substring(2 + workingPrefabAsset.name.Length); // Prefab이름으로 시작하게 되는데 이를 떼어버린다.
						//Debug.Log(string.Format("<color=white>{0} [{1}]</color>", f.Name, pathInScene));
						string filePath = fileInfo.FullName;
						int idx = filePath.IndexOf("\\Assets\\");
						if (idx != -1)
							filePath = filePath.Substring(idx + 8);
						entries.Add(new Entry(EntryType.Label, filePath, lb.text, pathInScene));
						if (maxResultCnt != -1 && entries.Count >= maxResultCnt)
							return entries;
					}
				}
				if(modified)
					EditorUtility.SetDirty(workingPrefabAsset);
			}
		}
		finally
		{
			EditorUtility.ClearProgressBar();
		}
		return entries;
	}

	void _OpenScriptOrPrefab(Entry entry)
	{
		if (entry.type == EntryType.Label || entry.type == EntryType.Sprite || entry.type == EntryType.GoName)
		{
			GameObject origPrefabGo = AssetDatabase.LoadAssetAtPath("Assets/" + entry.fileName, typeof(GameObject)) as GameObject;
			if (origPrefabGo == null)
			{
				FrEditorUtil.MsgBox("프리팹을 열수 없음: " + entry.fileName);
				return;
			}

			// 이미 열려 있나
			bool isInstantiatedAlready = false;
			GameObject instGo = null;

			GameObject[] objs = Resources.FindObjectsOfTypeAll<GameObject>();
			foreach (GameObject go in objs)
			{
				if (go.transform.root == null)
					continue;
				if (PrefabUtility.GetPrefabType(go) != PrefabType.PrefabInstance)
					continue;

				if (PrefabUtility.GetCorrespondingObjectFromSource(go) == origPrefabGo)
				{
					isInstantiatedAlready = true;
					instGo = go;
					break;
				}
			}
			if (!isInstantiatedAlready)
				instGo = PrefabUtility.InstantiatePrefab(origPrefabGo) as GameObject;

			Transform labelTrans = instGo.transform.Find(entry.labelPath);
			if (labelTrans != null)
			{
				Selection.activeObject = labelTrans.gameObject;
				FrEditorUtil.PingObjectDefered(labelTrans.gameObject);
			}
		}
		//else if (entry.type == EntryType.Script)
		//{
		//	_GotoKeyword("Assets/" + entry.fileName.Replace('\\', '/'), entry.keyword);
		//}
	}

	void _SaveResult(string fileTitle, List<Entry> searchResult)
	{
		string filePath = Application.dataPath + "/" + fileTitle + ".csv";
		StringBuilder sb = new StringBuilder();
		sb.Append("Seq.\tFileName\tKeyword\tLabelPath\tType");
		for (int i = 0; i < searchResult.Count; i++)
		{
			Entry entry = searchResult[i];
			sb.Append("\r\n");
			entry.keyword = entry.keyword.Replace("\r", "");
			entry.keyword = entry.keyword.Replace("\n", "\\n");
			sb.Append(string.Format("{0}\t{1}\t{2}\t{3}\t{4}", i + 1, entry.fileName, entry.keyword, entry.labelPath, entry.type.ToString()));
		}

		using (var streamWriter = new StreamWriter(filePath, false, Encoding.Unicode))
		{
			streamWriter.Write(sb.ToString());
			streamWriter.Flush();
			streamWriter.Close();
		}
		AssetDatabase.Refresh();
	}

	Dictionary<string, SpriteMapValue> FindSprites(int maxResultCnt = -1)
	{
		Dictionary<string, SpriteMapValue> spriteMap = new Dictionary<string, SpriteMapValue>();
		
		try
		{
			// atlas에서 sprite목록을 꺼낸다.
			for(int i=0; i<_uiAtlas.spriteList.Count; i++)
			{
				var node = _uiAtlas.spriteList[i];
				Entry entry = new Entry(EntryType.Sprite, node.name, string.Empty);
				entry.sprite = node;
				spriteMap.Add(node.name, new SpriteMapValue());
			}
			
			int totalSpriteCnt = 0;
			
			List<FileInfo> allPrefabFiles = FrUtil.FindAllFiles("*.prefab", "Assets/Resources/GUI", "Assets/Resources/Effects/Sfx");
			for (int i = 0; i < allPrefabFiles.Count; i++)
			{
				FileInfo fileInfo = allPrefabFiles[i];
				if (!string.IsNullOrEmpty(_fileNameFilter.value) && !fileInfo.FullName.ToLower().Contains(_fileNameFilter.value.ToLower()))
					continue;

				string assetPath = fileInfo.FullName.Substring(fileInfo.FullName.IndexOf("Assets"));
				EditorUtility.DisplayProgressBar("UI Sprite 검색중", assetPath, (float)(i + 1) / (float)allPrefabFiles.Count);
				GameObject workingPrefabAsset = AssetDatabase.LoadAssetAtPath(assetPath, typeof(GameObject)) as GameObject;
				UISprite[] widgets = workingPrefabAsset.GetComponentsInChildren<UISprite>(true);
				foreach (UISprite widget in widgets)
				{
					if ((widget.atlas as NGUIAtlas) != _uiAtlas)
						continue;

					SpriteMapValue value;
					// UIAtlas에 없는 스프라이트면 isValid=false로 맵 아이템을 등록.
					if(!spriteMap.TryGetValue(widget.spriteName, out value))
					{
						value = new SpriteMapValue() { isValid = false };
						spriteMap.Add(widget.spriteName, value);
					}

					string pathInScene = FrUtil.GetPathInScene(widget.gameObject);
					
					//	pathInScene = pathInScene.Substring(2 + workingPrefabAsset.name.Length); // Prefab이름으로 시작하게 되는데 이를 떼어버린다.
					//Debug.Log(string.Format("<color=white>{0} [{1}]</color>", f.Name, pathInScene));
					string filePath = fileInfo.FullName;
					int idx = filePath.IndexOf("\\Assets\\");
					if (idx != -1)
						filePath = filePath.Substring(idx + 8);
					value.entries.Add(new Entry(EntryType.Sprite, filePath, widget.name, pathInScene));
					totalSpriteCnt++;
					//if (maxResultCnt != -1 && totalSpriteCnt >= maxResultCnt)
					//	break;
				}
			}
		}
		finally
		{
			EditorUtility.ClearProgressBar();
		}
		return spriteMap;
	}

	List<Entry> FindComponent(string componentName, int maxResultCnt = -1, bool convertToCustomBold = false)
	{
		List<Entry> entries = new List<Entry>();

		if (string.IsNullOrEmpty(componentName))
		{
			FrEditorUtil.MsgBox("먼저 프리팹 이름을 지정해야 합니다.");
			return entries;
		}
		System.Type wantType = FrEditorUtil.GetType(componentName);
		if (wantType == null)
		{
			FrEditorUtil.MsgBox("잘못된 타입 이름입니다.");
			return entries;
		}
		try
		{
			List<FileInfo> allPrefabFiles = FrUtil.FindAllFiles("*.prefab", "Assets/Resources/GUI", "Assets/Resources/Effects/Sfx");
			for (int i = 0; i < allPrefabFiles.Count; i++)
			{
				FileInfo fileInfo = allPrefabFiles[i];
				if (!string.IsNullOrEmpty(_fileNameFilter.value) && !fileInfo.FullName.ToLower().Contains(_fileNameFilter.value.ToLower()))
					continue;

				string assetPath = fileInfo.FullName.Substring(fileInfo.FullName.IndexOf("Assets"));
				EditorUtility.DisplayProgressBar("UI Prefab 검색중", assetPath, (float)(i + 1) / (float)allPrefabFiles.Count);
				GameObject workingPrefabAsset = AssetDatabase.LoadAssetAtPath(assetPath, typeof(GameObject)) as GameObject;
				
				Component[] components = workingPrefabAsset.GetComponentsInChildren(wantType, true);
				foreach (Component lb in components)
				{
					string pathInScene = FrUtil.GetPathInScene(lb.gameObject);
					string filePath = fileInfo.FullName;
					int idx = filePath.IndexOf("\\Assets\\");
					if (idx != -1)
						filePath = filePath.Substring(idx + 8);
					entries.Add(new Entry(EntryType.GoName, filePath, lb.name, pathInScene));
					if (maxResultCnt != -1 && entries.Count >= maxResultCnt)
						return entries;
				}
			}
		}
		finally
		{
			EditorUtility.ClearProgressBar();
		}
		return entries;
	}

	List<Entry> DoAnything(int maxResultCnt = -1)
	{
		List<Entry> entries = new List<Entry>();
		
		try
		{
			List<FileInfo> allPrefabFiles = FrUtil.FindAllFiles("*.prefab", "Assets/Resources/GUI");
			for (int i = 0; i < allPrefabFiles.Count; i++)
			{
				FileInfo fileInfo = allPrefabFiles[i];
				if (!string.IsNullOrEmpty(_fileNameFilter.value) && !fileInfo.FullName.ToLower().Contains(_fileNameFilter.value.ToLower()))
					continue;

				string assetPath = fileInfo.FullName.Substring(fileInfo.FullName.IndexOf("Assets"));
				EditorUtility.DisplayProgressBar("UI Prefab 검색중", assetPath, (float)(i + 1) / (float)allPrefabFiles.Count);
				GameObject workingPrefabAsset = AssetDatabase.LoadAssetAtPath(assetPath, typeof(GameObject)) as GameObject;
				bool modified = false;

				UICustomSpriteAnimation[] widgets = workingPrefabAsset.GetComponentsInChildren<UICustomSpriteAnimation>(true);
				foreach (UICustomSpriteAnimation widget in widgets)
				{
					if (true)
					{
						if(widget.Convert())
							modified = true;

						string pathInScene = FrUtil.GetPathInScene(widget.gameObject);
						pathInScene = pathInScene.Substring(2 + workingPrefabAsset.name.Length); // Prefab이름으로 시작하게 되는데 이를 떼어버린다.
						//Debug.Log(string.Format("<color=white>{0} [{1}]</color>", f.Name, pathInScene));
						string filePath = fileInfo.FullName;
						int idx = filePath.IndexOf("\\Assets\\");
						if (idx != -1)
							filePath = filePath.Substring(idx + 8);
						entries.Add(new Entry(EntryType.Label, filePath, widget.name, pathInScene));
						if (maxResultCnt != -1 && entries.Count >= maxResultCnt)
							return entries;
					}
				}
				if (modified)
					EditorUtility.SetDirty(workingPrefabAsset);
			}
		}
		finally
		{
			EditorUtility.ClearProgressBar();
		}
		return entries;
	}

}