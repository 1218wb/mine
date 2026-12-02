using UnityEditor;
using UnityEngine;
using System.Collections;
using System.IO;
using System.Text;
using System.Collections.Generic;

[InitializeOnLoad]
public class CustomProjectWindow
{
	#region Menu_ShowIconColor
	[MenuItem("Tools/Options/ProjectWindow/Hide Icon Color", false, 10)]
	static public void HideIconColor() { CustomProjectWindow.showIconColor = false; EditorApplication.RepaintProjectWindow(); }

	[MenuItem("Tools/Options/ProjectWindow/Hide Icon Color", true, 10)]
	static public bool HideIconColorCheck() { return CustomProjectWindow.showIconColor; }


	[MenuItem("Tools/Options/ProjectWindow/Show Icon Color", false, 10)]
	static public void ShowIconColor() { CustomProjectWindow.showIconColor = true; EditorApplication.RepaintProjectWindow(); }

	[MenuItem("Tools/Options/ProjectWindow/Show Icon Color", true, 10)]
	static public bool ShowIconColorCheck() { return !CustomProjectWindow.showIconColor; }

	static int _showIconColor = -1;

	public static bool showIconColor
	{
		get
		{
			if (_showIconColor == -1)
				_showIconColor = UnityEditor.EditorPrefs.GetInt("ProjectWindowUtil.showIconColor", 1);
			return (_showIconColor == 1);
		}
		set
		{
			int newVal = value ? 1 : 0;
			if (_showIconColor != newVal)
			{
				_showIconColor = newVal;
				UnityEditor.EditorPrefs.SetInt("ProjectWindowUtil.showIconColor", newVal);
			}
		}
	}
	#endregion


	static CustomProjectWindow()
	{
		EditorApplication.projectChanged += OnProjectWindowChanged;
		EditorApplication.projectWindowItemOnGUI += OnProjectWindowGUI;
	}

	static Color colorScriptFolder = new Color(0.5f, 1f, 0.5f, 1f);
	static Color colorFxFolder = new Color(1f, 0f, 1f, 0.8f);
	static Color colorUiFolder = new Color(0.0f, 0.6f, 1f, 1.0f);
	static Color colorImgFolder = new Color(1f, 1f, 0f, 1f);
	static Color colorSndFolder = new Color(1f, 1f, 1f, 1f);
	static Color colorModelFolder = new Color(1f, 0.5f, 0.25f, 1f);

	static Dictionary<string, bool> _frDescAccessCache = new Dictionary<string, bool>();
	static string _editingPath = null;
	static string _editText = "";

	static void OnProjectWindowChanged()
	{
		//FrDebug.Log("OnProjectWindowChanged");
		_frDescAccessCache.Clear();
	}

	static void OnProjectWindowGUI(string pGUID, Rect pDrawingRect)
	{
		if (!CustomProjectWindow.showIconColor)
			return;


		string assetPath = AssetDatabase.GUIDToAssetPath(pGUID);
		//--string fileName = Path.GetFileNameWithoutExtension(assetPath);
		string extension = Path.GetExtension(assetPath);

		// 혹시 렉현상이 이 기능인지 확인하기 위해 주석처리함
		//DrawFRDescTextInMetafile(pGUID, assetPath, fileName, extension, pDrawingRect);

		if (extension.Length != 0)
			return;

		Color color = Color.white;
		string text = "";
		bool isResourceFolder = false;

		if (assetPath.StartsWith("Assets/MyResources"))
		{
			isResourceFolder = true;

			if (assetPath.StartsWith("Assets/MyResources/Effects"))
			{
				color = colorFxFolder;
				text = "●";
			}
			else if (assetPath.StartsWith("Assets/SfxResources"))
			{
				color = colorFxFolder;
				text = "＊";
			}
			else if (assetPath.StartsWith("Assets/MyResources/GUI"))
			{
				color = colorUiFolder;
				text = "●";
			}
			else if (assetPath.StartsWith("Assets/MyResources/Models"))
			{
				color = colorModelFolder;
				text = "●";
			}
			else if (assetPath.StartsWith("Assets/MyResources/Images"))
			{
				color = colorImgFolder;
				text = "●";
			}
			else if (assetPath.StartsWith("Assets/MyResources/Sounds") || assetPath.StartsWith("Assets/Sound"))
			{
				color = colorSndFolder;
				text = "♩";
			}
			else if (assetPath.Equals("Assets/MyResources"))
			{
			}
			else
				return;
		}
		else
		{
			if (assetPath.StartsWith("Assets/Scripts"))
			{
				color = colorScriptFolder;
				text = "●";
			}
			else if (assetPath.StartsWith("Assets/Images"))
			{
				color = colorImgFolder;
				text = "●";
			}
			else if (assetPath.StartsWith("Assets/FBX"))
			{
				color = colorModelFolder;
				text = "●";
			}
			else
				return;
		}

		Color oldColor = GUI.color;
		Rect newRect = pDrawingRect;

		bool isResourceRootFolder = assetPath.Equals("Assets/MyResources");

		if (isResourceRootFolder)
		{
			newRect.y += 3;
			newRect.height = 14;
			for (int i = 0; i < 3; i++)
			{
				GUI.color = (i==0 ? colorFxFolder : (i==1 ? colorUiFolder : colorImgFolder));
				GUI.Label(newRect, "●");
				newRect.x += 3;
			}
		}
		else
		{
			newRect.y += 3;
			newRect.height = 14;
			GUI.color = color;
			int loop = isResourceFolder ? 2 : 1;

			for (int i = 0; i < loop; i++)
			{
				GUI.Label(newRect, text, leftAlignStyle);
				newRect.x += 5;
			}
		}

		

		GUI.color = oldColor;
	}

	static GUIStyle leftAlignStyle
	{
		get
		{
			GUIStyle style = new GUIStyle(EditorStyles.label);
			style.alignment = TextAnchor.MiddleLeft;
			return style;
		}
	}

	static void DrawJobOwner(string assetPath, string owner, Rect rect)
	{
		rect.x += 30;
		GUIStyle style = new GUIStyle();
		string fileName = Path.GetFileNameWithoutExtension(assetPath);
        // fileName끝나는 위치에서부터 그리고 싶지만 위치를 알 수 없으므로 fileName을 투명하게 그리는 트릭을 쓰자
        bool isMyJob = false;// (owner == JobToolUtil._userName.value);
		string text = string.Format("<color=#ffffff00>{0}</color><color={1}>[{2}]</color>", fileName, (isMyJob ? "#ffff00ff" : "#ff88ffff"), owner);
		GUI.Label(rect,  text, style);
	}

	/// <summary>
	/// meta파일에 포함된 설명텍스트('fr_desc')를 파일명옆에 draw하거나 편집한다.
	/// </summary>
	static void DrawFRDescTextInMetafile(string pGUID, string assetPath, string fileName, string extension, Rect pDrawingRect)
	{
		Rect newRect = pDrawingRect;

		if (assetPath.StartsWith("Assets/MyResources/GUI") && extension == ".prefab")
		//if (extension.Length != 0 && extension != ".cs")
		{
			string path = AssetDatabase.GetTextMetaFilePathFromAssetPath(assetPath);
			//TextAsset textAsset = AssetDatabase.LoadAssetAtPath(ss, typeof(TextAsset)) as TextAsset;

			string metaAllText = null;
			string descText = null;
			
			// 캐쉬에 액세스여부가 저장되어 있으면 파일을 열 필요없다.
			bool hasFrDesc = false;
			if (_frDescAccessCache.TryGetValue(assetPath, out hasFrDesc) == false || hasFrDesc == true)
			{
				// 파일을 열어 frDesc값을 꺼내온다. 
				metaAllText = File.ReadAllText(path);
				descText = _FindMetaValue("fr_desc", metaAllText); // 없으면 null

				_frDescAccessCache[assetPath] = (descText == null) ? false : true;
			}

			if (descText != null)
			{
				newRect.x += 30;
				GUIStyle style = new GUIStyle();
				// fileName끝나는 위치에서부터 그리고 싶지만 위치를 알 수 없으므로 fileName을 투명하게 그리는 트릭을 쓰자
				GUI.Label(newRect, "<color=#ffffff00>" + fileName + "</color>" + "<color=#ffffff44>" + descText + "</color>", style);
			}

			// 효율상 현재 선택중인 아이템만 편집 버튼을 보여준다.
			if (Selection.assetGUIDs.Find(delegate(string guid) { return guid == pGUID; }) != null)
			{
				newRect.x = pDrawingRect.x + pDrawingRect.width - 15;
				newRect.width = 15;
				Color backupColor = GUI.color;
				GUI.color = new Color(1, 1, 1, 1);
				if (GUI.Button(newRect, "", EditorStyles.miniButton))
				{
					if (_editingPath == null)
					{
						_editingPath = assetPath;
						_editText = descText == null ? "" : descText;
					}
					else
					{
						// 에디팅 종료 및 메타파일 저장
						_editingPath = null;
						if (descText != _editText)
						{
							_WriteMetaValue(path, "fr_desc", metaAllText, _editText == null ? "" : _editText);
							_frDescAccessCache[assetPath] = true;
						}
						_editText = null;
					}
				}
				GUI.color = backupColor;
			}

			if (_editingPath == assetPath)
			{
				Rect rc = pDrawingRect;
				rc.x = pDrawingRect.x + pDrawingRect.width - 200;
				rc.width = 180;
				GUI.SetNextControlName("MyTextField");
				_editText = GUI.TextField(rc, _editText);
				GUI.FocusControl("MyTextField");
				if (Event.current.Equals(Event.KeyboardEvent("None")))
				{
					// 에디팅 종료 및 메타파일 저장
					_editingPath = null;
					if (descText != _editText)
					{
						_WriteMetaValue(path, "fr_desc", metaAllText, _editText == null ? "" : _editText);
						_frDescAccessCache[assetPath] = true;
					}
					_editText = null;
				}
			}
		}
	}
	static string _FindMetaValue(string key, string text)
	{
		int idx = text.IndexOf(key);
		if (idx == -1)
			return null;
		idx += key.Length;
		idx += 2;
		int idx2 = text.IndexOf('\n', idx);
		if(idx2 == -1)
			return null;
		return text.Substring(idx, idx2 - idx);
	}
	
	static void _WriteMetaValue(string path, string key, string metaAllText, string value)
	{
		if (metaAllText == null)
			metaAllText = File.ReadAllText(path);
		
		int keyPos = metaAllText.IndexOf(key);
		if (keyPos == -1)
		{
			bool hasLFAtEnd = (metaAllText[metaAllText.Length - 1] == '\n');
			if (!hasLFAtEnd)
				metaAllText += "\n";
			metaAllText += key + ": " + value + "\n";
			//FrDebug.Log(metaText);
			File.WriteAllText(path, metaAllText, Encoding.UTF8);
		}
		else
		{
			int endLinePos = metaAllText.IndexOf('\n', keyPos);
			string newMetaText = metaAllText.Substring(0, keyPos) + key + ": " + value + metaAllText.Substring(endLinePos);
			//FrDebug.Log(newMetaText);
			File.WriteAllText(path, newMetaText, Encoding.UTF8);
		}
	}
}