using UnityEngine;
using System.Collections;
using UnityEditor;

[CustomEditor(typeof(UIListView))]

public class ListViewEditor : Editor
{
	public override void OnInspectorGUI()
	{
		NGUIEditorTools.SetLabelWidth(130f);

		GUILayout.Space(3f);
		serializedObject.Update();

		NGUIEditorTools.DrawProperty("EntryUi 재사용", serializedObject, "_reuseEntryUi");

		SerializedProperty sppv = serializedObject.FindProperty("contentPivot");
		UIWidget.Pivot before = (UIWidget.Pivot)sppv.intValue;

		NGUIEditorTools.DrawProperty("Content Origin", sppv, false);

		SerializedProperty sp = NGUIEditorTools.DrawProperty("Movement", serializedObject, "movement");
		if (!(((UIScrollView.Movement)sp.intValue) == UIScrollView.Movement.Horizontal || ((UIScrollView.Movement)sp.intValue) == UIScrollView.Movement.Vertical))
		{
			EditorGUILayout.HelpBox("Horizontal and Vertical movement only works, another value is not support.", MessageType.Warning);
		}

		if (((UIScrollView.Movement)sp.intValue) == UIScrollView.Movement.Custom)
		{
			NGUIEditorTools.SetLabelWidth(20f);

			GUILayout.BeginHorizontal();
			GUILayout.Space(114f);
			NGUIEditorTools.DrawProperty("X", serializedObject, "customMovement.x", GUILayout.MinWidth(20f));
			NGUIEditorTools.DrawProperty("Y", serializedObject, "customMovement.y", GUILayout.MinWidth(20f));
			GUILayout.EndHorizontal();
		}

		NGUIEditorTools.SetLabelWidth(130f);

		NGUIEditorTools.DrawProperty("Drag Effect", serializedObject, "dragEffect");
		NGUIEditorTools.DrawProperty("Use Common Scroll Factor", serializedObject, "commonFactorType");
		NGUIEditorTools.DrawProperty("Scroll Wheel Factor", serializedObject, "scrollWheelFactor");
		NGUIEditorTools.DrawProperty("Momentum Amount", serializedObject, "momentumAmount");
		NGUIEditorTools.DrawProperty("Momentum Damping Factor", serializedObject, "momentumDampingFactor");

		NGUIEditorTools.DrawProperty("Restrict Within Panel", serializedObject, "restrictWithinPanel");
		NGUIEditorTools.DrawProperty("Constrain On Drag", serializedObject, "constrainOnDrag");
		NGUIEditorTools.DrawProperty("Cancel Drag If Fits", serializedObject, "disableDragIfFits");
		NGUIEditorTools.DrawProperty("Smooth Drag Start", serializedObject, "smoothDragStart");
		NGUIEditorTools.DrawProperty("IOS Drag Emulation", serializedObject, "iOSDragEmulation");
		NGUIEditorTools.DrawProperty("Hold The Scroll On", serializedObject, "holdScrollOn");

		NGUIEditorTools.SetLabelWidth(100f);
		if (NGUIEditorTools.DrawHeader("Scroll Bars"))
		{
			NGUIEditorTools.BeginContents();
			NGUIEditorTools.DrawProperty("Horizontal", serializedObject, "horizontalScrollBar");
			NGUIEditorTools.DrawProperty("Vertical", serializedObject, "verticalScrollBar");
			NGUIEditorTools.DrawProperty("Show Condition", serializedObject, "showScrollBars");
			NGUIEditorTools.EndContents();
		}

		NGUIEditorTools.SetLabelWidth(130f);
		NGUIEditorTools.DrawProperty("TemplatePrefab", serializedObject, "templatePrefab");
		NGUIEditorTools.DrawProperty("TemplatePrefabScale", serializedObject, "_templatePrefabScale");

		if (NGUIEditorTools.DrawHeader("Grid"))
		{
			NGUIEditorTools.BeginContents();
			NGUIEditorTools.DrawProperty("Cell Width", serializedObject, "cellWidth");
			NGUIEditorTools.DrawProperty("Cell Height", serializedObject, "cellHeight");

			if (sp.intValue < 2)
			{
				bool columns = (UIScrollView.Movement)sp.intValue == UIScrollView.Movement.Horizontal;
				GUILayout.BeginHorizontal();
				{
					sp = NGUIEditorTools.DrawProperty(columns ? "  Column Limit" : "  Row Limit", serializedObject, "maxPerLine");
					if (sp.intValue < 0) sp.intValue = 0;
					if (sp.intValue == 0) GUILayout.Label("Unlimited");
				}
				GUILayout.EndHorizontal();
			}
			NGUIEditorTools.EndContents();
		}

		if (NGUIEditorTools.DrawHeader("Center On Child"))
		{
			NGUIEditorTools.BeginContents();
			SerializedProperty uc = NGUIEditorTools.DrawProperty("Use CenterOnChild", serializedObject, "useCenterOnChild");
			if ( uc.boolValue == true)
			{
				NGUIEditorTools.DrawProperty("Spring Strength", serializedObject, "springStrength");
				NGUIEditorTools.DrawProperty("Next Page Threshold", serializedObject, "nextPageThreshold");
				
                // gbjeon20150825 centeron에서 사용할 정렬 저장
				NGUIEditorTools.DrawProperty("AlignOnChild", serializedObject, "__AlignOnChild");
			}
			NGUIEditorTools.EndContents();
		}

		NGUIEditorTools.DrawProperty("ExtraBoundsLower", serializedObject, "_extraBoundsLower");
		NGUIEditorTools.DrawProperty("ExtraBoundsUpper", serializedObject, "_extraBoundsUpper");
		NGUIEditorTools.DrawProperty("RecenterPickingLength", serializedObject, "_recenterPickingLength");
		

		serializedObject.ApplyModifiedProperties();

		if (before != (UIWidget.Pivot)sppv.intValue)
		{
			(target as UIScrollView).ResetPosition();
		}
	}

}
