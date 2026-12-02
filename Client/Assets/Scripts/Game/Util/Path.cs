#if UNITY_EDITOR
using UnityEditor;
#endif
//using Holoville.HOTween.Plugins;
using UnityEngine;
using System.Collections.Generic;

namespace RF
{
	public enum PathType
	{
		Linear = 0,
		Curved = 1,
	}
	[AddComponentMenu(@"RF/RF Path")]
	public class Path : MonoBehaviour
	{
		[SerializeField]
		private Vector3[] _points = new Vector3[2];
		[SerializeField]
		private Transform[] _transforms = new Transform[2];
		[SerializeField]
		private PathType _pathType = PathType.Curved;
		[SerializeField]
		private bool _isClosed;
		[SerializeField]
		private bool _isRelative = true;
		[SerializeField]
		private int _exportDivision=5;
		[SerializeField]
		public Vector3[] _capControlKnobs = new Vector3[2];
		[SerializeField]
		public float _capControlMag = 5; // 작업 편의성을 위해 cap control의 영향력을 키워준다.

//#if UNITY_EDITOR
		private RfPathPreview _pathPreview; // Internal so that HOTween OnDrawGizmo can find it and draw the paths.
		private Vector3[] _pathPointsInternal;
		private Transform _relativeTransform;
		private Vector3 _relativeOffset;
		private Vector3 diffChangeVal; // Used for incremental
//#endif
		private const int SUBDIVISIONS_MULTIPLIER = 16;
		private const float EPSILON = 0.001f; // Used for floating points comparison
		//private Vector3 typedStartVal;


		//public PlugVector3Path MakePlugVector3Path() {
		//	var p = new PlugVector3Path(Points, IsRelative, PathType);
		//	if(IsClosed) p.ClosePath();
		//	return p;
		//}

		private void Awake()
		{
			//			if (_transforms.Length != _points.Length)
		}

//#if UNITY_EDITOR
		public void DrawPath(bool doRender = false)
		{
			SetChangeVal();
			_pathPreview._transform = transform;
			//_pathPreview._scale = transform.lossyScale;
			//_pathPreview._trans = transform.position;
			//FrDebug.Log("DrawPath: div: " + _exportDivision);

			//-bool hasExternalRenderer =  GetComponent<LineRenderer>() != null || GetComponent<UILineSprite>() != null || GetComponent<UILineTexture>() != null;

			_pathPreview.DrawPreview(Mathf.Max(1, _exportDivision), doRender);//, !hasExternalRenderer);
		}

		/// <summary>
		///     Adds the correct starting and ending point so the path can be reached from the property's actual position.
		/// </summary>
		private void SetChangeVal()
		{
			if (RelativeTransform == null)
			{
				RelativeTransform = transform;
			}

			// Create path.
			int indMod = 1;
			int pAdd = (_isClosed ? 1 : 0);
			int pointsLength = _points.Length;

			if (_isRelative)
			{
				_relativeOffset = Vector3.zero;// GetPoint(0) - RelativeTransform.localPosition;
				// Path length is the same (plus control points).
				_pathPointsInternal = new Vector3[pointsLength + 2 + pAdd];
				for (int i = 0; i < pointsLength; ++i) _pathPointsInternal[i + indMod] = GetPoint(i) -_relativeOffset;
			}
			else
			{
				Vector3 currVal = RelativeTransform.position;
				// Calculate if currVal and start point are equal,
				// managing floating point imprecision.
				Vector3 diff = currVal - GetPoint(0);
				if (diff.x < 0) diff.x = -diff.x;
				if (diff.y < 0) diff.y = -diff.y;
				if (diff.z < 0) diff.z = -diff.z;
				if (diff.x < EPSILON && diff.y < EPSILON && diff.z < EPSILON)
				{
					// Path length is the same (plus control points).
					_pathPointsInternal = new Vector3[pointsLength + 2 + pAdd];
				}
				else
				{
					// Path needs additional point for current value as starting point (plus control points).
					_pathPointsInternal = new Vector3[pointsLength + 3 + pAdd];
					_pathPointsInternal[1] = currVal;
					indMod = 2;
				}
				for (int i = 0; i < pointsLength; ++i)
				{
					_pathPointsInternal[i + indMod] = GetPoint(i);
				}
			}

			pointsLength = _pathPointsInternal.Length;

			if (_isClosed)
			{
				// Close path.
				_pathPointsInternal[pointsLength - 2] = _pathPointsInternal[1];
			}

			// Add control points.
			if (_isClosed)
			{
				_pathPointsInternal[0] = _pathPointsInternal[pointsLength - 3];
				_pathPointsInternal[pointsLength - 1] = _pathPointsInternal[2];
			}
			else
			{
				_pathPointsInternal[0] = _pathPointsInternal[1] + _capControlKnobs[0] * _capControlMag; 
				Vector3 lastP = _pathPointsInternal[pointsLength - 2];
				//Vector3 diffV = lastP - _pathPointsInternal[pointsLength - 3];
				//_pathPointsInternal[pointsLength - 1] = lastP + diffV;
				_pathPointsInternal[pointsLength - 1] = lastP + _capControlKnobs[1] * _capControlMag; 
				
			}

			// Create the path.
			_pathPreview = new RfPathPreview(_pathType, _pathPointsInternal);

			// Store arc lengths tables for constant speed.
			_pathPreview.StoreTimeToLenTables(_pathPreview.path.Length * SUBDIVISIONS_MULTIPLIER);

			if (!_isClosed)
			{
				// Store the changeVal used for Incremental loops
				diffChangeVal = _pathPointsInternal[pointsLength - 2] - _pathPointsInternal[1];
			}
		}

		/// <summary>
		///     Sets the correct values in case of Incremental loop type.
		/// </summary>
		/// <param name="p_diffIncr">
		///     The difference from the previous loop increment.
		/// </param>
		protected void SetIncremental(int p_diffIncr)
		{
			if (_isClosed)
			{
				return;
			}

			Vector3[] pathPs = _pathPreview.path;
			int pathPsLength = pathPs.Length;
			for (int i = 0; i < pathPsLength; ++i)
			{
				pathPs[i] += (diffChangeVal * p_diffIncr);
			}
			_pathPreview.changed = true;
		}
//#endif

		public void AddPoint(int index)
		{
			var previous = Vector3.zero;
			var hasPrevious = index > 0;
			if (hasPrevious)
			{
				previous = GetPoint(index - 1);
			}
			var next = Vector3.zero;
			var hasNext = index < Points.Length;
			if (hasNext)
			{
				next = GetPoint(index);
			}
			var newNode = Vector3.zero;
			if (!hasPrevious)
			{
				newNode.Set(next.x - .5f, next.y - .5f, next.z);
			}
			else if (!hasNext)
			{
				newNode.Set(previous.x + .5f, previous.y + .5f, previous.z);
			}
			else
			{
				newNode = Vector3.Lerp(previous, next, .5f);
			}

			var old = GetPoints();

			var oldTransforms = Transforms;
			Transforms = new Transform[old.Length + 1];
			// copy over the old array to the new array leaving a gap where the new element was insert
			System.Array.Copy(oldTransforms, 0, Transforms, 0, index);
			System.Array.Copy(oldTransforms, index, Transforms, index + 1, old.Length - index);
			Transforms[index] = null;

			Points = new Vector3[old.Length + 1];

			// copy over the old array to the new array leaving a gap where the new element was insert
			System.Array.Copy(old, 0, Points, 0, index);
			System.Array.Copy(old, index, Points, index + 1, old.Length - index);
			SetPoint(index, newNode);
		}

		public void RemovePoint(int deleteIndex)
		{
			if (deleteIndex >= Points.Length || deleteIndex < 0)
			{
				Debug.LogError("Invalid deleteIndex", this);
				return;
			}
			if (Points.Length < 3)
			{
				Debug.LogError("Can't delete path point, min 2 points required.", this);
			}

			var old = GetPoints();
			Points = new Vector3[old.Length - 1];
			// copy over the old array to the new array excepting the element at the delete index
			System.Array.Copy(old, 0, Points, 0, deleteIndex);
			System.Array.Copy(old, deleteIndex + 1, Points, deleteIndex, old.Length - deleteIndex - 1);

			var oldTransforms = Transforms;
			Transforms = new Transform[oldTransforms.Length - 1];
			// copy over the old array to the new array excepting the element at the delete index
			System.Array.Copy(oldTransforms, 0, Transforms, 0, deleteIndex);
			System.Array.Copy(oldTransforms, deleteIndex + 1, Transforms, deleteIndex, oldTransforms.Length - deleteIndex - 1);


			//			var old = Points;
			//			var old = GetPoints();
			//			Points = new Vector3[old.Length - 1];
			//			// copy over the old array to the new array excepting the element at the delete index
			//			System.Array.Copy(old, 0, Points, 0, deleteIndex);
			//			System.Array.Copy(old, deleteIndex + 1, Points, deleteIndex, old.Length - deleteIndex - 1);
		}

		public PathType PathType
		{
			get { return _pathType; }
			set { _pathType = value; }
		}

		public bool IsClosed
		{
			get { return _isClosed; }
			set { _isClosed = value; }
		}

		public bool IsRelative
		{
			get { return _isRelative; }
			set { _isRelative = value; }
		}
		public int ExportDivision
		{
			get { return _exportDivision; }
			set { _exportDivision = value; }
		}
		public float CapControlMag
		{
			get { return _capControlMag; }
			set { _capControlMag = value; }
		}
		public Vector3[] Points
		{
			get
			{
				return _points;
			}
			private set { _points = value; }
		}

		public Transform[] Transforms
		{
			get { return _transforms; }
			private set { _transforms = value; }
		}

//#if UNITY_EDITOR
		private RfPathPreview PathPreview
		{
			get { return _pathPreview; }
			set { _pathPreview = value; }
		}

		public Vector3[] PathPointsInternal
		{
			get { return _pathPointsInternal; }
		}

		public Transform RelativeTransform
		{
			get { return _relativeTransform; }
			set { _relativeTransform = value; }
		}

		public Vector3 RelativeOffset
		{
			get { return _relativeOffset; }
		}
//#endif


		// Checks the intergity of the Transforms array. It should never be a problem, unless the Path was created BEFORE the update with the Transforms array (in this case, Transforms doesn't match Points in lenght so we need to fix it)
		public void CheckTransformsIntegrity()
		{
			if (Transforms.Length != Points.Length)
			{
				Transforms = new Transform[Points.Length];
			}
		}


		public Vector3 GetPoint(int index)
		{
			// This point does have a target defined
			if (_transforms.Length > index && _transforms[index] != null)
			{
				return _transforms[index].position;
			}
			// Use standard Vector 3 method
			else
			{
				return _points[index];
			}
		}


		public void SetControlKnob(int index, Vector3 val)
		{
			_capControlKnobs[index] = val;
		}

		public void SetPoint(int index, Vector3 val)
		{
			// This point does have a target defined
			if (_transforms.Length > index && _transforms[index] != null)
			{
				_transforms[index].position = val;
			}
			// Also use standard Vector 3 method
			_points[index] = val;
		}


		public Vector3[] GetPoints()
		{
			Vector3[] points = new Vector3[_points.Length];
			for (int i = 0; i < _points.Length; ++i)
			{
				points[i] = GetPoint(i);
			}
			return points;
		}


		public void ApplyToLineTexture(UILineTexture target)
		{
		}
		
		public void OnModified()
		{
			RfPathPreview pp = _pathPreview;

			if (pp.drawPs == null)
				return;

			LineRenderer ren = GetComponent<LineRenderer>();
			if (ren != null)
			{
				ren.positionCount = pp.drawPs.Length;
				for (int i = 0; i < pp.drawPs.Length; ++i)
					ren.SetPosition(i, pp.drawPs[i]);
			}
			UILineSprite sprite = GetComponent<UILineSprite>();
			if (sprite != null)
			{
				sprite._points = new Vector3[pp.drawPs.Length];
				for (int i = 0; i < pp.drawPs.Length; ++i)
					sprite._points[i] = pp.drawPs[i];
				sprite.SetDirty();
			}
			UILineTexture tex = GetComponent<UILineTexture>();
			if (tex != null)
			{
				tex._points = new Vector3[pp.drawPs.Length];
				for (int i = 0; i < pp.drawPs.Length; ++i)
					tex._points[i] = pp.drawPs[i];
				tex.MarkAsChanged();
			}
		}


//#if UNITY_EDITOR
//		static GUIStyle _gizmoLabelStyle;
//		static GUIStyle gizmoLabelStyle
//		{
//			get
//			{
//				if (_gizmoLabelStyle == null)
//				{
//					_gizmoLabelStyle = new GUIStyle(EditorStyles.largeLabel);
//					_gizmoLabelStyle.alignment = TextAnchor.MiddleCenter;
//					_gizmoLabelStyle.normal.textColor = Color.white;
//					_gizmoLabelStyle.fontSize = 32;
//				}
//				return _gizmoLabelStyle;
//			}
//		}
//		void OnDrawGizmos()
//		{
//			float dist = (Camera.current.transform.position - transform.position).magnitude;

//			gizmoLabelStyle.fontSize = (int)Mathf.Lerp(32, 12, dist / 10f);
//			Vector3 wPos = transform.position;// -Camera.current.transform.up * dist * 0.1f;
//			Vector3 scPos = Camera.current.WorldToScreenPoint(wPos);
//			if (scPos.z <= 0)
//				return;

//			Handles.BeginGUI();
//			scPos.y = Screen.height - scPos.y; // Flip Y
//			Vector2 strSize = gizmoLabelStyle.CalcSize(new GUIContent(name));
//			Rect rect = new Rect(0f, 0f, strSize.x + 6, strSize.y + 4);
//			rect.center = scPos;// -Vector3.up * rect.height * 1f;

//			//float alpha = Mathf.Clamp(-Camera.current.transform.forward.y, 0f, 1f);
//			//alpha = 1f-((1f-alpha)*(1f-alpha));
//			//alpha = Mathf.Lerp(-0.2f,1f,alpha);
//			//GUI.color = new Color(0f, 0f, 0f, 0.8f * alpha);
//			//GUI.DrawTexture(rect, EditorGUIUtility.whiteTexture);

//			GUI.color = Color.black;
//			//GUI.color = new Color(GUI.color.r, GUI.color.g, GUI.color.b, alpha);
//			GUI.Label(rect, name, gizmoLabelStyle);

//			GUI.color = Color.white;
//			rect.center = rect.center - Vector2.one;
//			GUI.Label(rect, name, gizmoLabelStyle);

//			GUI.color = Color.white;
//			Handles.EndGUI();
//		}
//#endif
	}
}
