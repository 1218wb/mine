using UnityEngine;
using UnityEditor;
using System.Collections;
using System.Collections.Generic;

public class SfxWidgetToolBar
{
	public bool m_showSceneToolbar = false;

	static public SfxWidgetToolBar m_instance = new SfxWidgetToolBar();

	[MenuItem("SFX_Util/Widget Toolbar")]
	static public void CreateSfxWidgetToolBar()
	{
		m_instance.Show(true);
		if(SceneView.currentDrawingSceneView)
			SceneView.currentDrawingSceneView.Focus();
	}

	public SfxWidgetToolBar()
	{
		m_showSceneToolbar = EditorPrefs.GetBool("SfxEditor.ShowWidgetToolBar");
		FrDebug.Log("Show:" + m_showSceneToolbar.ToString());
		//if(!EditorApplication.isPlaying)
			SceneView.duringSceneGui += OnSceneGUI;
	}

	static public void OnUpdate()
	{
	}

	public void Show(bool show)
	{
		m_showSceneToolbar = show;
		EditorPrefs.SetBool("SfxEditor.ShowWidgetToolBar", m_showSceneToolbar);
	}
	private static void OnSceneGUI(SceneView sceneview)
	{
		if (!m_instance.m_showSceneToolbar)
			return;

		if (m_instance != null)
			m_instance.DrawWidgetSortToolBar();

		
		/*
		if (Event.current.type == EventType.DragUpdated || Event.current.type == EventType.DragPerform)
		{
			DragAndDrop.visualMode = DragAndDropVisualMode.Copy; // show a drag-add icon on the mouse cursor

			if (draggedObj == null)
			{
				FrDebug.Log("Dragged obj");
				draggedObj = (GameObject)Object.Instantiate(DragAndDrop.objectReferences[0]);
			}
			// compute mouse position on the world y=0 plane
			Ray mouseRay = Camera.current.ScreenPointToRay(new Vector3(Event.current.mousePosition.x, Screen.height - Event.current.mousePosition.y, 0.0f));
			if (mouseRay.direction.y < 0.0f)
			{
				float t = -mouseRay.origin.y / mouseRay.direction.y;
				Vector3 mouseWorldPos = mouseRay.origin + t * mouseRay.direction;
				mouseWorldPos.y = 0.0f;

				//draggedObj.transform.position = terrain.SnapToNearestTileCenter(mouseWorldPos);
			}

			if (Event.current.type == EventType.DragPerform)
			{
				DragAndDrop.AcceptDrag();
				draggedObj = null;
			}

			Event.current.Use();
		}
		 * */
	}

	//static private GameObject draggedObj;

	Rect m_widgetSortToolBarRect1 = new Rect(0, 0, 300, 40);
	Vector2 m_mouseDownPosOffset = Vector2.zero;
	bool m_isDraggingWidgetSortToolBar = false;

	public void DrawWidgetSortToolBar()
	{
		Vector2 oldBarRectPos = new Vector2(m_widgetSortToolBarRect1.x, m_widgetSortToolBarRect1.y);
		Event e = Event.current;
		if (e.type == EventType.MouseDown && e.button == 0)
		{
			m_isDraggingWidgetSortToolBar = m_widgetSortToolBarRect1.Contains(e.mousePosition);
			if (m_isDraggingWidgetSortToolBar)
			{
				m_mouseDownPosOffset = e.mousePosition - new Vector2(m_widgetSortToolBarRect1.x, m_widgetSortToolBarRect1.y);
			}
		}
		else if (e.type == EventType.MouseDrag && e.button == 0 && m_isDraggingWidgetSortToolBar)
		{
			Vector2 pos = e.mousePosition - m_mouseDownPosOffset;
			m_widgetSortToolBarRect1.x = pos.x;
			m_widgetSortToolBarRect1.y = pos.y;
		}
		else if (e.type == EventType.MouseUp && e.button == 0 && m_isDraggingWidgetSortToolBar)
		{
			m_isDraggingWidgetSortToolBar = false;
		}

		m_widgetSortToolBarRect1.x = Mathf.Clamp(m_widgetSortToolBarRect1.x, 0, Screen.width - m_widgetSortToolBarRect1.width);
		m_widgetSortToolBarRect1.y = Mathf.Clamp(m_widgetSortToolBarRect1.y, 0, Screen.height - m_widgetSortToolBarRect1.height * 2);
		if (oldBarRectPos.x != m_widgetSortToolBarRect1.x || oldBarRectPos.y != m_widgetSortToolBarRect1.y)
		{
			EditorPrefs.SetFloat("SfxEditor.WidgetSortToolBar.x", m_widgetSortToolBarRect1.x);
			EditorPrefs.GetFloat("SfxEditor.WidgetSortToolBar.y", m_widgetSortToolBarRect1.y);
		}

		Color oldColor = GUI.color;
		Color oldCColor = GUI.contentColor;

		GUILayout.BeginArea(m_widgetSortToolBarRect1);
		Rect localRect = new Rect(3, 3, m_widgetSortToolBarRect1.width - 6, m_widgetSortToolBarRect1.height - 6);
		GUI.color = new Color(1f, 1f, 1f, 0.8f);
		GUI.contentColor = Color.white;

		GUILayoutOption h = GUILayout.Height(localRect.height - 4);
		GUILayoutOption w = GUILayout.Width(localRect.width / 4.5f);
		GUILayout.BeginVertical();
		GUILayout.FlexibleSpace();
		GUILayout.BeginHorizontal();
		GUILayout.FlexibleSpace();
		if (GUILayout.Button("Top", w, h)) WidgetSortUtil.Widget_MoveToTop();
		if (GUILayout.Button("Front", w, h)) WidgetSortUtil.Widget_MoveFront();
		if (GUILayout.Button("Back", w, h)) WidgetSortUtil.Widget_MoveBack();
		if (GUILayout.Button("Bottom", w, h)) WidgetSortUtil.Widget_MoveToBottom();
		if (GUILayout.Button("x", GUILayout.Height(15), GUILayout.Width(20))) { Show(false); }
		GUILayout.FlexibleSpace();
		GUILayout.EndHorizontal();
		GUILayout.FlexibleSpace();
		GUILayout.EndVertical();
		GUI.color = new Color(1, 1, 1, 0.2f);
		GUI.Button(new Rect(0, 0, m_widgetSortToolBarRect1.width, m_widgetSortToolBarRect1.height), "");
		GUILayout.EndArea();

		GUI.color = oldColor;
		GUI.contentColor = oldCColor;
	}
}


public class WidgetSortUtil
{
	class WidgetGroup
	{
		public UIPanel panel;
		public List<UIWidget> widgets = new List<UIWidget>();
	}

	static void DoSelectionGrouping(List<WidgetGroup> groups)
	{
		// panel별로 그룹핑
		foreach (GameObject go in Selection.gameObjects)
		{
			UIWidget w = go.GetComponent<UIWidget>();
			if (!w)
				continue;
			WidgetGroup group = groups.Find(grp => grp.panel == w.panel);
			if (group == null)
			{
				group = new WidgetGroup();
				group.panel = w.panel;
				//FrDebug.Log("group.panel:" + w.panel.name);
				group.widgets.Add(w);
				groups.Add(group);
			}
			else
			{
				group.widgets.Add(w);
			}
		}
	}

	[MenuItem("SFX_Util/Widget Depth Sort/Move Front &1")]
	public static void Widget_MoveFront()
	{
		List<WidgetGroup> groups = new List<WidgetGroup>();
		DoSelectionGrouping(groups);

		if (groups.Count > 1 && !SfxEditorUtil.MsgBox_OkCancel("They're belonging to at least two panels. go anyway?"))
			return;

		NGUIEditorTools.RegisterUndo("Widget MoveFront", Selection.gameObjects);

		foreach (WidgetGroup g in groups)
		{
			UIPanel panel = g.panel;
			List<UIWidget> selection = g.widgets;

			List<UIWidget> widgets = panel.widgets;
			//FrDebug.Log("panelName:" + panel.name);
			//FrDebug.Log("widgets:");
			foreach (UIWidget w in widgets)
				FrDebug.Log(w.name);

			for (int i = 0; i < widgets.Count; ++i) // 먼저 중복값을 제거
				if (widgets[i])
					widgets[i].depth = i;

			// 맨 뒤 위젯부터 앞으로 훑으면서 selection에 포함되어 있으면 depth 스왑.
			for (int i = 0; i < widgets.Count; ++i)
			{
				UIWidget w = widgets[i];
				if (w == null) // null 위젯이 존재.
					continue;
				if (selection.Contains(w) && i < widgets.Count - 1)
				{
					UIWidget nextW = widgets[i + 1];
					FrDebug.Log(string.Format("Swap {0}:{1} with {2}{3}", w.name, w.depth, nextW.name, nextW.depth));
					int tmp = w.depth;
					w.depth = nextW.depth;
					nextW.depth = tmp;
				}
			}
			FrUtil.SetDirty(panel.gameObject);
		}

	}

	[MenuItem("SFX_Util/Widget Depth Sort/Move Back &2")]
	public static void Widget_MoveBack()
	{
		List<WidgetGroup> groups = new List<WidgetGroup>();
		DoSelectionGrouping(groups);

		if (groups.Count > 1 && !SfxEditorUtil.MsgBox_OkCancel("They're belonging to at least two panels. go anyway?"))
			return;

		NGUIEditorTools.RegisterUndo("Widget MoveBack", Selection.gameObjects);

		foreach (WidgetGroup g in groups)
		{
			UIPanel panel = g.panel;
			List<UIWidget> selection = g.widgets;

			List<UIWidget> widgets = panel.widgets;

			for (int i = 0; i < widgets.Count; ++i) // 먼저 중복값을 제거
				if (widgets[i])
					widgets[i].depth = i;

			// 맨 앞 위젯부터 뒤로 훑으면서 selection에 포함되어 있으면 depth 스왑.
			for (int i = widgets.Count - 1; i >= 0; --i)
			{
				UIWidget w = widgets[i];
				if (w == null) // null 위젯이 존재.
					continue;
				if (selection.Contains(w) && i > 0)
				{
					UIWidget nextW = widgets[i - 1];
					int tmp = w.depth;
					w.depth = nextW.depth;
					nextW.depth = tmp;
				}
			}
			FrUtil.SetDirty(panel.gameObject);
		}
	}

	[MenuItem("SFX_Util/Widget Depth Sort/Move to the top &#1")]
	public static void Widget_MoveToTop()
	{
		List<WidgetGroup> groups = new List<WidgetGroup>();
		DoSelectionGrouping(groups);

		if (groups.Count > 1 && !SfxEditorUtil.MsgBox_OkCancel("They're belonging to at least two panels. go anyway?"))
			return;

		NGUIEditorTools.RegisterUndo("Widget MoveToTop", Selection.gameObjects);

		foreach (WidgetGroup g in groups)
		{
			UIPanel panel = g.panel;
			List<UIWidget> selection = g.widgets;

			List<UIWidget> widgets = panel.widgets;

			for (int i = 0; i < widgets.Count; ++i) // 먼저 중복값을 제거
				if (widgets[i])
					widgets[i].depth = i;

			int seq = 0;
			for (int i = 0; i < widgets.Count; ++i)
			{
				UIWidget w = widgets[i];
				if (w == null) // null 위젯이 존재.
					continue;
				if (selection.Contains(w))
				{
					w.depth = widgets.Count + seq; // 가장 앞로 보낸다
					seq++;
				}
			}

			FrUtil.SetDirty(panel.gameObject);
		}
	}

	[MenuItem("SFX_Util/Widget Depth Sort/Move to the bottom &#2")]
	public static void Widget_MoveToBottom()
	{
		List<WidgetGroup> groups = new List<WidgetGroup>();
		DoSelectionGrouping(groups);

		if (groups.Count > 1 && !SfxEditorUtil.MsgBox_OkCancel("They're belonging to at least two panels. go anyway?"))
			return;

		NGUIEditorTools.RegisterUndo("Widget MoveToBottom", Selection.gameObjects);

		foreach (WidgetGroup g in groups)
		{
			UIPanel panel = g.panel;
			List<UIWidget> selection = g.widgets;

			List<UIWidget> widgets = panel.widgets;

			for (int i = 0; i < widgets.Count; ++i) // 먼저 중복값을 제거
				if (widgets[i])
					widgets[i].depth = selection.Count + i; //앞번호들은 비워 놓음

			int seq = 0;
			for (int i = 0; i < widgets.Count; ++i)
			{
				UIWidget w = widgets[i];
				if (w == null) // null 위젯이 존재.
					continue;
				if (selection.Contains(w))
				{
					w.depth = seq; // 가장 앞으로 보낸다
					seq++;
				}
			}

			FrUtil.SetDirty(panel.gameObject);
		}
	}


}