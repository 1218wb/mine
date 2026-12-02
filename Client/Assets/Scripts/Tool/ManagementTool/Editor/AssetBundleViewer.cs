#pragma warning disable 0618 // obsolete feature
using System.IO;
using UnityEngine;
using UnityEditor;
using System.Collections.Generic;

[InitializeOnLoad]
public class AssetBundleViewer : EditorWindow
{
	private struct StatData
	{
		public string typeName;
		public string objName;
	}
	
	private Vector2 scrollPosition = Vector2.zero;
	//--private bool compressed = false;
	//--private string outputPath = "";
	//--private string selectedPath = "";
	private Object analyzedObject = null;
	private List<StatData> statistics = new List<StatData>();
	

	public static void ShowWindow()
	{
		EditorWindow.GetWindow(typeof(AssetBundleViewer));
	}

	void OnGUI()
    {
        Object currentObject = null;
        string assetPath = "";
       
        if (Selection.activeObject != null) 
		{
            assetPath = Path.GetFullPath(AssetDatabase.GetAssetPath(Selection.activeObject));
			
			if (assetPath.ToLower().Contains(".frab")) 
			{
                currentObject = Selection.activeObject;
            }
        }
       
        GUILayout.Label ("Asset bundle View", EditorStyles.boldLabel);

		    
		if (currentObject != null)
		{
            FileInfo file = new FileInfo(assetPath);

			EditorGUILayout.BeginHorizontal();
			GUILayout.Label("   file: " + file.Name);
			EditorGUILayout.EndHorizontal();
			
			EditorGUILayout.BeginHorizontal();
			GUILayout.Label("   size: " + file.Length/1024 + " Kb");
			EditorGUILayout.EndHorizontal();
        }
		else
		{
            GUILayout.Label("   file: None (select in project)");
            GUILayout.Label("   size: 0 Kb");
        }
		
		EditorGUILayout.Space();
		EditorGUILayout.Space();

		if (GUILayout.Button ("view", GUILayout.Width (100)) && currentObject != null) 
		{
             // detect platform
            BuildTarget buildTarget = BuildTarget.Android;
            if (assetPath.Contains("_Ios")) 
			{
                buildTarget = BuildTarget.iOS;
            }
			else if (assetPath.Contains("_Android")) 
			{
                buildTarget = BuildTarget.Android;
            } 
			else 
			{
                //FrDebug.Warning("Original asset bundle platform not detected. Android selected as default");
				buildTarget = BuildTarget.StandaloneWindows;
            }
                       
            analyzeAssetBundle(currentObject, buildTarget);        
        }
       
        if (analyzedObject != currentObject) 
		{
            statistics.Clear();
            analyzedObject = null;         
        }
               
        if (analyzedObject != null) 
		{
            scrollPosition = EditorGUILayout.BeginScrollView(scrollPosition);
            {
                foreach(StatData data in statistics) 
				{
					EditorGUILayout.BeginHorizontal();

					GUI.skin.label.alignment = TextAnchor.MiddleRight;
					GUI.skin.label.fontStyle = FontStyle.Bold;

					GUILayout.Label(data.objName + " [ " + data.typeName + " ] ");
										
					GUILayout.Space(400);

					EditorGUILayout.EndHorizontal();
                }
            }
           
			EditorGUILayout.EndScrollView();
        }
    }

	private void analyzeAssetBundle(Object obj, BuildTarget buildTarget)
	{
		statistics.Clear();
		analyzedObject = obj;

		string assetPath = Path.GetFullPath(AssetDatabase.GetAssetPath(obj));
		WWW www = new WWW("file:///" + assetPath);
		Object[] loadedObjects = www.assetBundle.LoadAllAssets();
		
		foreach (Object loadedObj in loadedObjects)
		{
			StatData stat = new StatData();
			stat.objName = loadedObj.name;
			stat.typeName = loadedObj.GetType().FullName;
			
			statistics.Add(stat);
		}

		www.assetBundle.Unload(true);
		www.Dispose();
		
	}
}