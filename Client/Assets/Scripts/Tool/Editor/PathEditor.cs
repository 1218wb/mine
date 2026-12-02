using System;
using System.Linq;
//using Holoville.HOTween;
using RF;
using UnityEditor;
using UnityEngine;
using Object = UnityEngine.Object;

[CanEditMultipleObjects]
[CustomEditor(typeof(Path))]
public class PathEditor : Editor
{
	private Path[] _targets;
	//private bool _showHOTweenPathGizmos;

	private void OnEnable() {
		_targets = targets.Where(editTarget => editTarget as Path != null).Select(path => (Path) path).ToArray(); 
		
		Array.ForEach(_targets, path => {path.CheckTransformsIntegrity();});
		//_showHOTweenPathGizmos = HOTween.showPathGizmos;
		//HOTween.showPathGizmos = true;
	}

	public Path First {
		get { return _targets[0]; }
	}

	private void OnDisable() {
		//HOTween.showPathGizmos = _showHOTweenPathGizmos;
	}

	public override void OnInspectorGUI()
	{
		EditorGUIUtility.labelWidth = 120;
		EditorGUILayout.BeginHorizontal();
		EditorGUILayout.LabelField("Relative", GUILayout.Width(50));
		bool newRelative = EditorGUILayout.Toggle(GUIContent.none, First.IsRelative, GUILayout.Width(20));
		if(newRelative != First.IsRelative) {
			RecordPaths("RfPath relative");
			Array.ForEach(_targets, path => path.IsRelative = newRelative);
		}
		EditorGUILayout.Space();
		EditorGUILayout.LabelField("Closed", GUILayout.Width(45));
		bool newClosed = EditorGUILayout.Toggle(GUIContent.none, First.IsClosed, GUILayout.Width(20));
		if(newClosed != First.IsClosed) {
			RecordPaths("RfPath closed");
			Array.ForEach(_targets, path => path.IsClosed = newClosed);
		}
		EditorGUILayout.Space();
		EditorGUILayout.LabelField("Type", GUILayout.Width(40));
		PathType newPathType = (PathType) EditorGUILayout.EnumPopup(GUIContent.none, First.PathType, GUILayout.Width(80));
		if(newPathType != First.PathType) {
			RecordPaths("RfPath path type");
			Array.ForEach(_targets, path => path.PathType = newPathType);
		}
		EditorGUILayout.Space();
		EditorGUILayout.EndHorizontal();
		int newDiv = EditorGUILayout.IntField("Export Division", First.ExportDivision);
		if (newDiv != First.ExportDivision)
		{
			RecordPaths("RfPath export division");
			Array.ForEach(_targets, path => path.ExportDivision = newDiv);
			foreach (var currentPath in _targets)
			{
				currentPath.DrawPath();
				currentPath.OnModified();
			}
		}
		float newMag = EditorGUILayout.FloatField("CapControl Magnifier", First.CapControlMag);
		if (newMag != First.CapControlMag)
		{
			RecordPaths("RfPath cap control mag");
			Array.ForEach(_targets, path => path.CapControlMag = newMag);
			foreach (var currentPath in _targets)
			{
				currentPath.DrawPath();
				currentPath.OnModified();
			}
		}
		GUILayout.Space(5);

		bool showPointEdit = true;
		if(_targets.Length > 1) {
			var pointCount = First.Points.Length;
			if(_targets.Any(t => t.Points.Length != pointCount)) {
				EditorGUILayout.HelpBox("Multi-Object Editing: Paths must have the same number of points.", MessageType.Info);
				showPointEdit = false;
			}
		}

		if (showPointEdit)
		{
			FrEditorUtil.FillRect(new Rect(30, 0, Screen.width, 2), new Color(0, 0, 0, 0.25f));
			{
				Vector3 newPnt = EditorGUILayout.Vector3Field("Front ctrl knob", First._capControlKnobs[0]);
				if (newPnt != First._capControlKnobs[0])
				{
					RecordPaths("RfPath front control knob");
					Array.ForEach(_targets, path => path.SetControlKnob(0, newPnt));
					Array.ForEach(_targets, path => path.DrawPath());
					Array.ForEach(_targets, path => path.OnModified());
				}
			}
			FrEditorUtil.FillRect(new Rect(30, 0, Screen.width, 2), new Color(0, 0, 0, 0.25f));

			for (var i = 0; i < First.Points.Length; i++)
			{
				// draw the node and remove button
				EditorGUILayout.BeginHorizontal();
				//				EditorGUILayout.LabelField("Node " + i, GUILayout.Width(60));
				//				Vector3 newNode = EditorGUILayout.Vector3Field(GUIContent.none, First.Points[i]);
				Vector3 newNode = EditorGUILayout.Vector3Field("Node " + i, First.GetPoint(i));
				if (newNode != First.GetPoint(i))
				{
					RecordPaths("RfPath change point");
					Array.ForEach(_targets, path => path.SetPoint(i, newNode));
					Array.ForEach(_targets, path => path.DrawPath());
					Array.ForEach(_targets, path => path.OnModified());
				}

				if (First.Points.Length > 2 && GUILayout.Button("Remove", GUILayout.Width(60)))
				{
					RecordPaths("RfPath remove point");
					Array.ForEach(_targets, path => path.RemovePoint(i));
				}
				EditorGUILayout.EndHorizontal();


				// Use transforms instead of vector3
				if (First.Transforms.Length > i)
				{
					Transform newNodeTR = EditorGUILayout.ObjectField("Optional Target", First.Transforms[i], typeof(Transform), true, GUILayout.Width(245)) as Transform;
					if (newNodeTR != First.Transforms[i])
					{
						RecordPaths("RfPath change transform");
						Vector3 pos = Vector3.zero;
						if (newNodeTR != null)
							pos = newNodeTR.position;
						Array.ForEach(_targets, path => { path.Transforms[i] = newNodeTR; if (newNodeTR != null) { path.SetPoint(i, pos); } });
					}
				}


				// draw the add new node and swap nodes button
				EditorGUILayout.BeginHorizontal();
				if (GUILayout.Button("+", GUILayout.Width(20), GUILayout.Height(15)))
				{
					RecordPaths("RfPath add point");
					Array.ForEach(_targets, path => path.AddPoint(i + 1));
				}
				if (i < First.Points.Length - 1 && GUILayout.Button("swap", GUILayout.Width(60), GUILayout.Height(15)))
				{
					RecordPaths("RfPath swap points");
					Array.ForEach(_targets, path =>
					{
						var t = path.GetPoint(i);
						var tBis = path.Transforms[i];
						//						path.SetPoint(i, path.GetPoint(i + 1));
						//						path.SetPoint(i + 1, t);
						path.Points[i] = path.GetPoint(i + 1);
						path.Points[i + 1] = t;
						path.Transforms[i] = path.Transforms[i + 1];
						path.Transforms[i + 1] = tBis;
					});
				}
				EditorGUILayout.EndHorizontal();

				FrEditorUtil.FillRect(new Rect(30, 0, Screen.width, 2), new Color(0, 0, 0, 0.25f));
			}

			{
				Vector3 newPnt = EditorGUILayout.Vector3Field("Back ctrl knob", First._capControlKnobs[1]);
				if (newPnt != First._capControlKnobs[1])
				{
					RecordPaths("RfPath back control knob");
					Array.ForEach(_targets, path => path.SetControlKnob(1, newPnt));
					Array.ForEach(_targets, path => path.DrawPath());
					Array.ForEach(_targets, path => path.OnModified());
				}
			}
			FrEditorUtil.FillRect(new Rect(30, 0, Screen.width, 2), new Color(0, 0, 0, 0.25f));
		}


		//update and redraw:
		if(GUI.changed) {
			Array.ForEach(_targets, FrUtil.SetDirty);
			Array.ForEach(_targets, path => path.OnModified());
		}
	}

	private void OnSceneGUI() {
		if(Application.isPlaying) return;

		foreach(var currentPath in _targets) {

			//Handles.matrix = currentPath.transform.localToWorldMatrix;
			//Handles.matrix = currentPath.transform.localToWorldMatrix;
			Matrix4x4 mat = currentPath.transform.localToWorldMatrix;
			Matrix4x4 matInv = currentPath.transform.worldToLocalMatrix;

			currentPath.DrawPath();

			if(!currentPath.enabled || currentPath.Points.Length < 2) return;

			//Vector3 scale = currentPath.transform.lossyScale;
			//Vector3 trans = currentPath.transform.position;
			Handles.color = new Color(1f, .3f, .3f, .6f);

			// node positions in the preferred space
			var handlePositions = !currentPath.IsRelative ? currentPath.GetPoints() : currentPath.PathPointsInternal;
			var relativeAdjustment = currentPath.IsRelative ? 1 : 0;

			var handleLabel = new GUIStyle();
			handleLabel.fontSize = 15;
			handleLabel.fontStyle = FontStyle.Bold;
			handleLabel.normal.textColor = new Color(.9f, .9f, .9f, .9f);

			for(var i = 0; i < currentPath.Points.Length; i++) {
				Vector3 v = handlePositions[i + relativeAdjustment];
				//v.x *= scale.x;
				//v.y *= scale.y;
				//v.z *= scale.z;
				//v += trans;
				v = mat.MultiplyPoint(v);
				Handles.Label(v, " " + i, handleLabel);
			}
			// 컨트롤 핸들
			for (var i = 0; i < 2; i++)
			{
				Vector3 basePnt = (i == 0) ? currentPath.Points[0] : currentPath.Points[currentPath.Points.Length - 1];
				Vector3 v = currentPath._capControlKnobs[i] + basePnt;
				//v.x *= scale.x;
				//v.y *= scale.y;
				//v.z *= scale.z;
				//v += trans;
				v = mat.MultiplyPoint(v);
				Handles.Label(v, "⊙", handleLabel);
			}

			//node handle display:
			for(var i = 0 + relativeAdjustment; i < currentPath.Points.Length + relativeAdjustment; i++)
			{
				Vector3 v = handlePositions[i];
				
				if (i == 0)
					continue;

				//v.x *= scale.x;
				//v.y *= scale.y;
				//v.z *= scale.z;
				//v += trans;
				v = mat.MultiplyPoint(v);
				var newPosition = Handles.PositionHandle(v, Quaternion.identity);
				if (newPosition != v)
				{
					newPosition = matInv.MultiplyPoint(newPosition);
					//newPosition -= trans;
					//newPosition.x /= scale.x;
					//newPosition.y /= scale.y;
					//newPosition.z /= scale.z;

					RecordPath(currentPath, "RfPath change point");
					if (!currentPath.IsRelative)
					{
						currentPath.SetPoint(i, newPosition);
					}
					else
					{
						currentPath.SetPoint(i - relativeAdjustment, newPosition + currentPath.RelativeOffset);
					}
					currentPath.OnModified();
				}
			}

			// cap control 핸들
			if (!currentPath.IsClosed)
			{
				for (int i = 0; i < 2; i++)
				{
					Vector3 basePnt = (i==0) ? currentPath.Points[0] : currentPath.Points[currentPath.Points.Length - 1];
					Vector3 v = currentPath._capControlKnobs[i] + basePnt;
					//v.x *= scale.x;
					//v.y *= scale.y;
					//v.z *= scale.z;
					//v += trans;
					v = mat.MultiplyPoint(v);
					var newPosition = Handles.PositionHandle(v, Quaternion.identity);
					if (newPosition != v)
					{
						newPosition = matInv.MultiplyPoint(newPosition);
						//newPosition -= trans;
						//newPosition.x /= scale.x;
						//newPosition.y /= scale.y;
						//newPosition.z /= scale.z;

						RecordPath(currentPath, "RfPath change point");
						if (!currentPath.IsRelative)
						{
							currentPath.SetControlKnob(i, newPosition - basePnt);
						}
						else
						{
							currentPath.SetControlKnob(i, newPosition - basePnt + currentPath.RelativeOffset);
						}
						currentPath.OnModified();
					}
				}
			}
		}
	}

	private void RecordPaths(string action) {
#if UNITY_3_5 || UNITY_4_0 || UNITY_4_0_1 || UNITY_4_1 || UNITY_4_2
		Undo.RegisterUndo(_targets, action);
#else
		Undo.RecordObjects(_targets, action);
#endif
	}

	private void RecordPath(Object path, string action) {
#if UNITY_3_5 || UNITY_4_0 || UNITY_4_0_1 || UNITY_4_1 || UNITY_4_2
		Undo.RegisterUndo(path, action);
#else
		Undo.RecordObject(path, action);
#endif
	}

	
}