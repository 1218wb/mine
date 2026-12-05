using UnityEngine;
using UnityEditor;
using System.Collections;

public class SfxEditorWindow : EditorWindow
{
	//[MenuItem("Window/SFX Editor")]
	static void Init() 
	{   
		SfxEditorWindow window = ScriptableObject.CreateInstance<SfxEditorWindow>();
		window.autoRepaintOnSceneChange = true;
		window.Show();
		SceneView.duringSceneGui += OnScene;
		
	}
	private static void OnScene(SceneView sceneview)
	{
		FrDebug.Log("OnScene Event:"+ Event.current.type.ToString());
		Event e = Event.current;
		if(e.type==EventType.MouseDrag)
			FrDebug.Log("MouseDrag");

		if (e.type == EventType.MouseDown)
		{
			FrDebug.Log("MouseDown");
		}
	}
	public void OnDestroy()
	{
		SceneView.duringSceneGui -= OnScene;
	}
	void OnGUI()
	{
		Event e = Event.current;
		if (e.type == EventType.MouseDown)
		{
			FrDebug.Log("MouseDown");
			UICamera cam = GameObject.FindFirstObjectByType(typeof(UICamera)) as UICamera;
			if (cam)
			{
				
				FrDebug.Log("Found camera");
				Object[] objs = new Object[1];
				objs[0] = cam.gameObject;
				Selection.objects = objs;
			}
		}
		if (Camera.allCameras.Length > 0)
		{
			Handles.DrawCamera(new Rect(10, 10, Screen.width, Screen.height), Camera.allCameras[0]);
			Gizmos.matrix = Matrix4x4.identity;
			Gizmos.color = Color.white;
			//float m_gridWidth = 100;
			//float m_gridHeight = 100;
			//float hw = m_gridWidth / 2f;
			//float hh = m_gridHeight / 2f;

			
		}

		if (e.type == EventType.MouseDown)
		{
			Ray ray = HandleUtility.GUIPointToWorldRay(Event.current.mousePosition);
			RaycastHit hit;
			if (Physics.Raycast(ray, out hit))
			{
				FrDebug.Log("Raycast ok");
				GameObject go = hit.transform.gameObject;
				if (go)
				{
					Object[] objs = new Object[1];
					objs[0] = go;
					Selection.objects = objs;
				}
			}
		}

	}

	[DrawGizmo(GizmoType.NotInSelectionHierarchy)]
	static void RenderCustomGizmo(Transform objectTransform, GizmoType gizmoType)
	{
		if (Event.current == null)
			return;
		
	}
}
