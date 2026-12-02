using UnityEngine;
using UnityEditor;
using System.Collections;
using System.Collections.Generic;
using System.Text;
using System.IO;

public class SceneToolWindow : EditorWindow
{

	//[MenuItem("Tools/Show Scene Tool")]
	static void Init()
	{
		SceneToolWindow wnd = (SceneToolWindow)EditorWindow.GetWindow(typeof(SceneToolWindow));
		wnd.titleContent = new GUIContent("Scene Tool");
		wnd.Show();
	}

	void OnGUI()
	{

	}
	//static int n = 0;
	[DrawGizmo(GizmoType.NotInSelectionHierarchy)]
	static void RenderCustomGizmo(Transform objectTransform, GizmoType gizmoType)
	{
		//FrDebug.Log("RenderCustomGizmo " + (n++));

		
	}

	void OnEnable()
	{
		SceneView.duringSceneGui += SceneGUI;
	}

	void OnDisable()
	{
		SceneView.duringSceneGui -= SceneGUI;
	}

	//public static GameObject _draggingObject;
	
	void SceneGUI(SceneView sceneView)
	{
		//FrDebug.Log("SceneGUI " + (n++));
		/*
		if (Event.current == null)
			return;

		if(Selection.gameObjects.Length==0)
			return;

		GameObject currGo = Selection.gameObjects[0];

		
		Ray ray = HandleUtility.GUIPointToWorldRay(Event.current.mousePosition);
		RaycastHit hit;
		if (Physics.Raycast(ray, out hit))
		{
			FrDebug.Log("HitObj:" + hit.transform.gameObject.name);
		}
		 * */
	}
}
