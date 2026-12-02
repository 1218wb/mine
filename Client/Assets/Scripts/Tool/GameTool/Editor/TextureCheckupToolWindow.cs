using UnityEngine;
using UnityEditor;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Text;
using System.Linq;
using System.Text.RegularExpressions;

public class TextureCheckupToolWindow : EditorWindow
{
	Vector2 _scroll = Vector2.zero;

	[MenuItem("Tools/Texture Resource Checkup Tool")]
	static void StaticInit()
	{
		TextureCheckupToolWindow wnd = (TextureCheckupToolWindow)EditorWindow.GetWindow(typeof(TextureCheckupToolWindow));
		wnd.titleContent = new GUIContent("Texture Checkup");
		wnd.Init();
		wnd.Show();
	}

	void Init()
	{
	}

	PrefString _fileNameFilter = new PrefString("TextureCheckupTool.fileNameFilter");
	enum ErrorType
	{
		None,
		ETC2,
		Mipmap,
		NPOT,
	}
	string[] errorStrings = {
		string.Empty,
		"ETC2타입을 사용함",
		"밉맵이 있음",
		"NPOT지정이 안된 직사각형",
	};
	struct Entry
	{
		public string fileName;
		public ErrorType errorType;
	}
	List<Entry> _searchResult = new List<Entry>();
	int _selectedEntry = -1;

	void OnGUI()
	{
		GUILayout.BeginHorizontal();
		GUILayout.FlexibleSpace();
		GUILayout.Label("파일필터");
		_fileNameFilter.value = EditorGUILayout.TextField(_fileNameFilter.value, GUILayout.Width(300));
		GUILayout.EndHorizontal();

		if (GUILayout.Button("검사 시작", GUILayout.Width(200)))
		{
			if (FrEditorUtil.ConfirmMsgBox("실행할까요?"))
			{
				_CleanResult();
				_searchResult = _DoCheckup();
			}
		}

		GUILayout.Space(10);
		_DrawResult(_searchResult);
	}

	List<Entry> _DoCheckup()
	{
		List<Entry> result = new List<Entry>();

		List<FileInfo> allFiles = FrUtil.FindAllFiles("*.png", "Assets/Effect", "Assets/MyResources");
		for (int i = 0; i < allFiles.Count; i++)
		{
			FileInfo fileInfo = allFiles[i];
			if (!string.IsNullOrEmpty(_fileNameFilter.value) && !fileInfo.FullName.ToLower().Contains(_fileNameFilter.value.ToLower()))
				continue;

			string assetPath = fileInfo.FullName.Substring(fileInfo.FullName.IndexOf("Assets"));
			EditorUtility.DisplayProgressBar("Texture 검색중", assetPath, (float)(i + 1) / (float)allFiles.Count);

			Texture2D tex = AssetDatabase.LoadAssetAtPath(assetPath, typeof(Texture2D)) as Texture2D;
			ErrorType errorType = ErrorType.None;

			// 밉맵있으면 에러
			TextureImporter importer = AssetImporter.GetAtPath(assetPath) as TextureImporter;
			if (importer.mipmapEnabled)
				errorType = ErrorType.Mipmap;

			// 직사각인데 NPOT이면 에러
			if (tex.width != tex.height && importer.npotScale == TextureImporterNPOTScale.None)
				errorType = ErrorType.NPOT;

			// ETC2를 사용하면 에러
			int maxTexSize = 0;
			TextureImporterFormat texFormat;
			importer.GetPlatformTextureSettings("Android", out maxTexSize, out texFormat);
			if (texFormat == TextureImporterFormat.ETC2_RGB4 || texFormat == TextureImporterFormat.ETC2_RGB4_PUNCHTHROUGH_ALPHA || texFormat == TextureImporterFormat.ETC2_RGBA8)
				errorType = ErrorType.ETC2;
			
			if(errorType != ErrorType.None)
				result.Add(new Entry() { fileName = assetPath, errorType = errorType});
		}
		EditorUtility.ClearProgressBar();
		return result;
	}

	void _CleanResult()
	{
		_selectedEntry = -1;
		_searchResult.Clear();
	}

	void _DrawResult(List<Entry> entries)
	{
		_scroll = GUILayout.BeginScrollView(_scroll);
		for (int i = 0; i < entries.Count; i++)
		{
			Entry entry = entries[i];
			string msg = string.Format("{0}. {1}: {2}", i + 1, entry.fileName, errorStrings[(int)entry.errorType]);

			GUILayout.BeginHorizontal();
			if (_selectedEntry == i)
				GUI.color = Color.yellow;

			GUILayout.Label(msg, GUILayout.Width(Screen.width - 50 - 25));

			if (GUILayout.Button("선택", GUILayout.Width(50)))
			{
				_selectedEntry = i;
				UnityEngine.Object obj = AssetDatabase.LoadAssetAtPath(entry.fileName, typeof(UnityEngine.Object));
				Selection.activeObject = obj;
			}

			GUI.color = Color.white;
			FrEditorUtil.FillRect(new Rect(0, 0, Screen.width, 1), new Color(1, 1, 1, 0.1f));
			GUILayout.EndHorizontal();
		}
		GUILayout.EndScrollView();
	}

}
