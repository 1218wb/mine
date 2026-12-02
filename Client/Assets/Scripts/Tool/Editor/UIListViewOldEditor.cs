using UnityEngine;
using UnityEditor;

[CustomEditor(typeof(UIListViewOld))]
public class UIListViewOldEditor : UIScrollViewEditor
{
	//UIScrollView _scrollView;

	public override void OnInspectorGUI()
	{
		base.OnInspectorGUI();

		NGUIEditorTools.SetLabelWidth(130f);
		NGUIEditorTools.DrawProperty("Grid", serializedObject, "grid");
		NGUIEditorTools.DrawProperty("TemplatePrefab", serializedObject, "templatePrefab");
		NGUIEditorTools.DrawProperty("TemplatePrefabScale", serializedObject, "_templatePrefabScale");
		
		NGUIEditorTools.DrawProperty("boundsForDebug", serializedObject, "boundsForDebug");
		
		serializedObject.ApplyModifiedProperties();

		UIListViewOld sv = target as UIListViewOld;

		if (!Application.isPlaying)
		{
			if (sv.transform.localPosition != Vector3.zero)
			{
				FrEditorUtil.MsgBox("ScrollView의 포지션값을 zero값으로 수정합니다");
				sv.transform.localPosition = Vector3.zero;
			}
			UIPanel panel = sv.GetComponent<UIPanel>();
			if (panel != null && (panel.baseClipRegion.x != 0 || panel.baseClipRegion.y != 0))
			{
				// Widget Anchor기능을 켜는 순간 이부분이 난리가 난다. 그래서 주석처리 /ukyang
				//FrEditorUtil.MsgBox("ScrollView 패널의 clip center값을 zero값으로 수정합니다");
				//Vector4 newRegion = panel.baseClipRegion;
				//newRegion.x = 0;
				//newRegion.y = 0;
				//panel.baseClipRegion = newRegion;
			}
		}
	}
	//public void OnSceneGUI()
	//{
	//    if (!UIWidget.showHandles) return;

	//    _scrollView2 = target as UIScrollView2;
	//    UIGrid grid = _scrollView2.grid;

	//    if (grid == null)
	//        return;

	//    Vector3[] corners = _GetGridWorldCorners(grid);
	//    Vector3[] handles = UIWidgetInspector.GetHandles(corners);

	//    Color handlesColor = new Color(1.0f, 1f, 0.5f);
	//    NGUIHandles.DrawShadowedLine(handles, handles[0], handles[1], handlesColor);
	//    NGUIHandles.DrawShadowedLine(handles, handles[1], handles[2], handlesColor);
	//    NGUIHandles.DrawShadowedLine(handles, handles[2], handles[3], handlesColor);
	//    NGUIHandles.DrawShadowedLine(handles, handles[0], handles[3], handlesColor);
		
	//}

	//Vector3[] _GetGridWorldCorners(UIGrid grid)
	//{
	//    Vector3[] corners = new Vector3[4];
	//    //Vector3 pos = grid.gameObject.transform.localPosition;
	//    Vector3 pos = grid.gameObject.transform.position;
	//    corners[0] = pos + new Vector3(-grid.cellWidth * 0.5f, -grid.cellHeight * 0.5f, 0);
	//    corners[1] = pos + new Vector3(-grid.cellWidth * 0.5f, +grid.cellHeight * 0.5f, 0);
	//    corners[2] = pos + new Vector3(+grid.cellWidth * 0.5f, +grid.cellHeight * 0.5f, 0);
	//    corners[3] = pos + new Vector3(+grid.cellWidth * 0.5f, -grid.cellHeight * 0.5f, 0);

	//    //float x0 = pos.x - grid.cellWidth * 0.5f;
	//    //float y0 = pos.y - grid.cellHeight * 0.5f;
	//    //float x1 = pos.x + grid.cellWidth * 0.5f;
	//    //float y1 = pos.y + grid.cellHeight * 0.5f;

	//    //Transform wt = grid.gameObject.transform;

	//    //corners[0] = wt.TransformPoint(x0, y0, 0f);
	//    //corners[1] = wt.TransformPoint(x0, y1, 0f);
	//    //corners[2] = wt.TransformPoint(x1, y1, 0f);
	//    //corners[3] = wt.TransformPoint(x1, y0, 0f);

	//    return corners;
	//}
}
