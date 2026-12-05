#pragma warning disable 0618 // obsolete feature
using UnityEngine;
using System.Collections;
using UnityEditor;
using System.Collections.Generic;
using System.IO;
using System.Text;
using UnityEditor.SceneManagement;
using UnityEngine.SceneManagement;
using System.Reflection;
using Basis.CDB;

[InitializeOnLoad]
public class FrEditorUtil
{
	class Defered
	{
		public float execTime;
		public CallbackType cb;
	}
	static List<Defered> _deferedJob = new List<Defered>();


	static FrEditorUtil()
	{
		LocalizeCDBs.ChangeLang(DeviceConfig.Instance.Lang);
		EditorApplication.update += OnEditorUpdate;
	}

	[MenuItem("Tools/Save Assets %&#s")]
	static public void SaveAssets()
	{
		//MsgBox("OK");

		EditorUtility.DisplayProgressBar("Notice", "에셋들을 디스크에 저장하고 있습니다..", 0.5f);

		AssetDatabase.SaveAssets();

		EditorUtility.DisplayProgressBar("Notice", "에셋들을 디스크에 저장하고 있습니다..", 1f);

		Defer(.5f, delegate()
		{
			EditorUtility.ClearProgressBar();
		});
	}
	static public void ShowSaveSceneProgress()
	{
		EditorUtility.DisplayProgressBar("Notice", "씬을 저장하고 있습니다..", 1f);

		Defer(.5f, delegate()
		{
			EditorUtility.ClearProgressBar();
		});
	}

	public static void Defer(float timeout, CallbackType cb)
	{
		Defered d = new Defered();
		d.execTime = (float)EditorApplication.timeSinceStartup + timeout;
		d.cb = cb;
		_deferedJob.Add(d);
	}

	static void _ExecDeferedJobs()
	{
		for (int i = _deferedJob.Count - 1; i >= 0; --i)
		{
			Defered d = _deferedJob[i];
			if (d.execTime < EditorApplication.timeSinceStartup)
			{
				d.cb();
				_deferedJob.RemoveAt(i);
			}
		}
	}

	static void OnEditorUpdate()
	{
		_ExecDeferedJobs();

		// 에디터라면 예외에 의해 pause되지 않게 해본다 - ExceptionMsgBox로 오류를 띄울 것이므로.
		if (ExceptionUtil._frameCntExceptionOccur == Time.frameCount)
		{
			EditorApplication.isPaused = false;
		}
	}

	static public void MsgBox(string msg)
	{
		EditorUtility.DisplayDialog("Notice", msg, "OK");
	}

	static public bool MsgBox_OkCancel(string msg)
	{
		return EditorUtility.DisplayDialog("Notice", msg, "OK", "Cancel");
	}

	static public bool ConfirmMsgBox(string msg)
	{
		return EditorUtility.DisplayDialog("Notice", msg, "OK", "Cancel");
	}

	static public void MsgBox(string title, string msg)
	{
		EditorUtility.DisplayDialog(title, msg, "OK");
	}

	static public bool MsgBox_OkCancel(string title, string msg)
	{
		return EditorUtility.DisplayDialog(title, msg, "OK", "Cancel");
	}

	static public bool ConfirmMsgBox(string title, string msg)
	{
		return EditorUtility.DisplayDialog(title, msg, "OK", "Cancel");
	}



	static public string GetPrefabPath(GameObject go)
	{
		PrefabType prefabType = PrefabUtility.GetPrefabType(go);
		if (prefabType == PrefabType.None)
			return null;

		if (prefabType == PrefabType.Prefab)
			return AssetDatabase.GetAssetPath(go);
		else
		{
			Object parentObject = PrefabUtility.GetCorrespondingObjectFromSource(go);
			return AssetDatabase.GetAssetPath(parentObject);
		}
	}
	static public string GetPrefabGUID(GameObject go)
	{
		string path = GetPrefabPath(go);
		string guid = AssetDatabase.AssetPathToGUID(path);
		return guid;
	}


	public static string GetPrefabResourcePath(GameObject go)
	{
		string path = GetPrefabPath(go);
		return PathUtil.ConvertToResourcesPath(path);
	}
	static public GameObject LoadAssetByGUID(string guid)
	{
		string assetPath = AssetDatabase.GUIDToAssetPath(guid);
		if (assetPath == null)
			return null;
		return AssetDatabase.LoadAssetAtPath(assetPath, typeof(GameObject)) as GameObject;
	}

	static public void SaveString(string key, string value)
	{
		string value2 = System.Convert.ToBase64String(System.Text.Encoding.UTF8.GetBytes(value));
		PlayerPrefs.SetString(key, value2);
	}
	static public string LoadString(string key, string defaultValue)
	{
		return System.Text.Encoding.UTF8.GetString(System.Convert.FromBase64String(PlayerPrefs.GetString(key, defaultValue)));

	}
	public static void SelectObject(Object obj, bool ensureVisible = false)
	{
		Object[] selections = new Object[1];
		selections[0] = obj;
		Selection.objects = selections;

		if (ensureVisible)
		{
			PingObjectDefered(obj);
			PingObjectDefered(obj);// 두번호출하여 Ping을 바로 없앤다.
		}
	}

	public static void PingObjectDefered(Object obj, float deferTime = 0.2f)
	{
		Defer(deferTime, delegate()
		{
			EditorGUIUtility.PingObject(obj);
		});
	}

	public static void CopyToClipboard(string s)
	{
		TextEditor te = new TextEditor();
		te.text = s;
		te.SelectAll();
		te.Copy();
	}

	public static void ShowListProperty(SerializedProperty list)
	{
		EditorGUILayout.PropertyField(list, true);
		//EditorGUI.indentLevel += 1;
		//if (list.isExpanded)
		//{
		//	EditorGUILayout.PropertyField(list.FindPropertyRelative("Array.size"));
		//	for (int i = 0; i < list.arraySize; i++)
		//	{
		//		EditorGUILayout.PropertyField(list.GetArrayElementAtIndex(i));
		//	}
		//}
		//EditorGUI.indentLevel -= 1;
	}
	public static SerializedProperty DrawListProperty(SerializedObject so, string name)
	{
		SerializedProperty sp = so.FindProperty(name);
		if (sp == null)
			return null;
		ShowListProperty(sp);
		return sp;
	}

	public static T[] DrawListField<T>(string label, T[] source, int width = 200)
	{
		bool changed;
		return DrawListField(label, source, out changed, width);
	}

	public static T[] DrawListField<T>(string label, T[] source, out bool changed, int width = 200)
	{
		changed = false;
		T[] result = source;

		GUILayout.BeginVertical(GUILayout.Width(width));

		if (!string.IsNullOrEmpty(label))
			EditorGUILayout.LabelField(label);
		int oldCnt = (source == null) ? 0 : source.Length;

		GUILayout.BeginHorizontal();
		EditorGUILayout.LabelField("Cnt", GUILayout.Width(70));
		int newCnt = EditorGUILayout.IntField(oldCnt);
		GUILayout.FlexibleSpace();
		GUILayout.EndHorizontal();

		if (newCnt != oldCnt)
		{
			changed = true;
			if (newCnt == 0)
				return null;
			else
				result = source.Resize(newCnt);
		}

		System.Type type = typeof(T);

		bool isUnityObj = type.IsSubclassOf(typeof(Object));
		bool isFloat = type == typeof(float);
		bool isInt = type == typeof(int);
		bool isString = type == typeof(string);

		for (int i = 0; i < newCnt; i++)
		{
			EditorGUILayout.BeginHorizontal();
			GUILayout.Label("Element " + i, GUILayout.Width(70));
			if (isUnityObj)
			{
				object obj = EditorGUILayout.ObjectField(result[i] as Object, type, true);
				result[i] = (T)obj;// System.Convert.ChangeType(obj, typeof(T));
			}
			else if (isInt)
			{
				int ret = EditorGUILayout.IntField(System.Convert.ToInt32(result[i]));
				result[i] = (T)System.Convert.ChangeType(ret, typeof(T));
			}
			else if (isFloat)
			{
				float ret = EditorGUILayout.FloatField(System.Convert.ToSingle(result[i]));
				result[i] = (T)System.Convert.ChangeType(ret, typeof(T));
			}
			else if (isString)
			{
				string ret = EditorGUILayout.TextField(System.Convert.ToString(result[i]));
				result[i] = (T)System.Convert.ChangeType(ret, typeof(T));
			}
			GUILayout.FlexibleSpace();
			EditorGUILayout.EndHorizontal();
		}

		GUILayout.EndVertical();

		return result;
	}

	public static T[] DrawListField2<T>(string label, T[] source, out bool changed)
	{
		changed = false;
		EditorGUILayout.ObjectField(source[0] as Object, typeof(T), true);
		return null;
	}

	static public List<GameObject> GetAllGameObjectsInChilden(Transform t)
	{
		List<GameObject> objects = new List<GameObject>();
		GetAllGameObjectsInChildenRecursive(objects, t);
		return objects;
	}

	static public void GetAllGameObjectsInChildenRecursive(List<GameObject> source, Transform tParent)
	{
		foreach (Transform t in tParent)
		{
			source.Add(t.gameObject);
			GetAllGameObjectsInChildenRecursive(source, t);
		}
	}

	static public IEnumerable<T> Distinct<T>(IEnumerable<T> source)
	{
		List<T> uniques = new List<T>();
		foreach (T item in source)
		{
			if (!uniques.Contains(item)) uniques.Add(item);
		}
		return uniques;
	}

	static public GameObject[] ExtendSelectionToChildren(GameObject[] selection)
	{
		List<GameObject> gameObjects = new List<GameObject>();
		gameObjects.AddRange(selection);

		foreach (GameObject go in Selection.gameObjects)
		{
			GameObject[] children = FrEditorUtil.GetAllGameObjectsInChilden(go.transform).ToArray();
			gameObjects.AddRange(children);
		}
		gameObjects = (List<GameObject>)FrEditorUtil.Distinct<GameObject>(gameObjects);
		return gameObjects.ToArray();
	}

	static public void CreateDefault2DScene()
	{
		// UIRoot 생성
		GameObject goRoot;
		UIRoot uiRoot = GameObject.FindFirstObjectByType(typeof(UIRoot)) as UIRoot;
		if (uiRoot == null)
		{
			goRoot = new GameObject("UI Root", typeof(UIRoot), typeof(UIPanel));
			uiRoot = goRoot.GetComponent<UIRoot>();

			uiRoot.scalingStyle = UIRoot.Scaling.ConstrainedOnMobiles;
			uiRoot.manualHeight = 800;
		}
		else
		{
			goRoot = uiRoot.gameObject;
		}

		// 카메라 생성
		Camera[] cams = GameObject.FindObjectsByType(typeof(Camera), UnityEngine.FindObjectsSortMode.InstanceID) as Camera[];
		foreach (var cam in cams)
		{
			if (cam.GetComponent<UICamera>() == null)
				GameObject.DestroyImmediate(cam.gameObject);
		}

		UICamera uiCamera = GameObject.FindFirstObjectByType(typeof(UICamera)) as UICamera;
		if (uiCamera == null)
		{
			Camera cam = new GameObject("Camera", typeof(Camera)).GetComponent<Camera>();// NGUITools.AddChild<Camera>(root);
			cam.backgroundColor = Color.grey;
			cam.clearFlags = CameraClearFlags.SolidColor;
			cam.cullingMask = 1;
			cam.orthographicSize = 480f;
			cam.orthographic = true;
			cam.nearClipPlane = -500f;
			cam.farClipPlane = 10f;
			uiCamera = cam.gameObject.AddComponent<UICamera>();
		}

		UIAnchor uiAnchor = goRoot.GetComponent<UIAnchor>();
		if (uiAnchor == null)
			uiAnchor = goRoot.AddComponent<UIAnchor>();

		UIPanel uiPanel = goRoot.GetComponent<UIPanel>();
		if (!uiPanel)
			uiPanel = goRoot.AddComponent<UIPanel>();

	}

	public static void FillRect(Rect rc, Color color, bool space = false)
	{
		GUILayout.Space(0);
		if (Event.current.type == EventType.Repaint)
		{
			Texture2D tex = NGUIEditorTools.blankTexture;
			Rect rect = GUILayoutUtility.GetLastRect();
			GUI.color = color;
			GUI.DrawTexture(new Rect(rc.xMin, rect.yMax + rc.yMin, rc.width, rc.height), tex);
			GUI.color = Color.white;
		}
		if (space)
			GUILayout.Space(rc.yMax);
	}

	public static void FillRectBelow(float horzMargin, float vertMargin, Color color)
	{
		if (Event.current.type == EventType.Repaint)
		{
			Texture2D tex = NGUIEditorTools.blankTexture;
			Rect rect = GUILayoutUtility.GetLastRect();
			GUI.color = color;
			GUI.DrawTexture(new Rect(horzMargin, rect.yMax + vertMargin, Mathf.Max(0, Screen.width - horzMargin * 2), 2048), tex);
			GUI.color = Color.white;
		}
	}

	static Texture2D _helpIcon;

	// GUI Layout상에 도움말 아이콘 버튼을 출력한다.
	public static void HelpButton(string helpURL, params GUILayoutOption[] options)
	{
		if(_helpIcon == null)
			_helpIcon = AssetDatabase.LoadAssetAtPath("Assets/Scripts/Tool/EditorAssets/icon_dev_help.png", typeof(Texture2D)) as Texture2D;

		//if (GUI.Button(rc, _helpIcon, EditorStyles.label))
		bool clicked = options.Length == 0
							? GUILayout.Button(_helpIcon, EditorStyles.label, GUILayout.Width(20), GUILayout.Height(20))
							: GUILayout.Button(_helpIcon, EditorStyles.label, options);

		if (clicked)
			Application.OpenURL(helpURL);
	}

	// GUI Layout상에 레이블이 있는 도움말 아이콘 버튼을 출력한다.
	public static void HelpButtonWithLabel(string label, string helpURL, params GUILayoutOption[] options)
	{
		if (_helpIcon == null)
			_helpIcon = AssetDatabase.LoadAssetAtPath("Assets/Scripts/Tool/EditorAssets/icon_dev_help.png", typeof(Texture2D)) as Texture2D;

		bool clicked = GUILayout.Button(label, options);
		if (Event.current.type == EventType.Repaint)
		{
			Rect rect = GUILayoutUtility.GetLastRect();
			GUI.Label(new Rect(rect.xMin+2, rect.yMin+2, 16, 16), _helpIcon);
		}
		if (clicked)
		Application.OpenURL(helpURL);
	}

	// GUI Layout상에 도움말 아이콘 버튼을 출력하되, 한줄을 소모한다.
	public static void HelpButtonOnCurrLine(string helpURL)
	{
		GUILayout.BeginHorizontal();
		GUILayout.FlexibleSpace();
		HelpButton(helpURL);
		GUILayout.EndHorizontal();
	}


	public static bool CheckIfLastestRevisionOrMsgBox(string assetPath)
	{
		EditorUtility.DisplayProgressBar("Checking Revision..", assetPath, 0);
		string filePath = Path.GetFullPath(assetPath);
		string local, head;
		bool ok = FrEditorUtil.GetSvnRevision(filePath, out local, out head);
		if (!ok)
		{
			if (FrEditorUtil.ConfirmMsgBox("svn명령어를 실행할 수 없습니다. svn tool을 설치하거나 tortoiseSVN 설치시 'cmd line tool'을 포함하여 설치하세요.\n\n tortoiseSVN 다운로드 사이트로 이동하시겠습니까?"))
				Application.OpenURL("https://tortoisesvn.net/downloads.html");
			return false;
		}
		if (ok && local != head)
		{
			FrEditorUtil.MsgBox("최신 리비전이 아닙니다. 먼저 업데이트를 받으십시오: " + assetPath);
			ok = false;
		}
		EditorUtility.ClearProgressBar();
		return ok;
	}
	public static bool GetSvnRevision(string filePath, out string localRevision, out string headRevisioin)
	{
		localRevision = string.Empty;
		headRevisioin = string.Empty;
		string svnRevisionLine = BuildUtil.ExecuteCommand("svn info -r HEAD \"" + filePath + "\" | find \"Last Changed Rev\"");
		if (svnRevisionLine == string.Empty) // svn을 실행할 수 없음.
			return false;

		headRevisioin = svnRevisionLine.Split(new char[] { ' ', '\r', '\n' })[3]; //"문자열 "Last Changed Rev: 1234\r\n"에서 1234만 취함.

		svnRevisionLine = BuildUtil.ExecuteCommand("svn info -r BASE \"" + filePath + "\" | find \"Last Changed Rev\"");
		localRevision = svnRevisionLine.Split(new char[] { ' ', '\r', '\n' })[3];
		return true;
	}

	public static System.Type GetType(string TypeName)
	{
		var type = System.Type.GetType(TypeName);

		if (type != null)
			return type;

		// If the TypeName is a full name, then we can try loading the defining assembly directly
		if (TypeName.Contains("."))
		{

			// Get the name of the assembly (Assumption is that we are using 
			// fully-qualified type names)
			var assemblyName = TypeName.Substring(0, TypeName.IndexOf('.'));

			// Attempt to load the indicated Assembly
			var assembly = Assembly.Load(assemblyName);
			if (assembly == null)
				return null;

			// Ask that assembly to return the proper Type
			type = assembly.GetType(TypeName);
			if (type != null)
				return type;

		}

		// If we still haven't found the proper type, we can enumerate all of the 
		// loaded assemblies and see if any of them define the type
		var currentAssembly = Assembly.GetExecutingAssembly();
		var referencedAssemblies = currentAssembly.GetReferencedAssemblies();
		foreach (var assemblyName in referencedAssemblies)
		{

			// Load the referenced assembly
			var assembly = Assembly.Load(assemblyName);
			if (assembly != null)
			{
				// See if that assembly defines the named type
				type = assembly.GetType(TypeName);
				if (type != null)
					return type;
			}
		}

		return null;

	}
}
