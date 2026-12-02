using UnityEngine;
using System.Collections;
using System.Collections.Generic;

[System.Serializable]
public class AnchorOffset
{
	public float Rel;
	public int Abs;

	public AnchorOffset(AnchorOffset ofs)
	{
		Abs = ofs.Abs;
		Rel = ofs.Rel;
	}
	public AnchorOffset(float rel, int abs)
	{
		Rel = rel;
		Abs = abs;
	}
}

[ExecuteInEditMode]
public class ResolutionAnchor : MonoBehaviour
{
	public enum AlignType
	{
		ScreenBounds,
		PositionList,
	}

	[System.Flags]
	public enum AlignFlags
	{
		None = 0,
		PosLeft = 1, // Position을 화면 왼쪽에 정렬
		PosTop = 2, // Position을 화면 위쪽에 정렬
		PosRight = 4,  // Position을 화면 오른쪽쪽에 정렬
		PosBottom = 8,  // Position을 화면 아랫쪽에 정렬
		ScaleFit = 16, // 기준크기보다 커지면 가로 세로 중 더 큰 값을 선택해 Transform의 scale에 적용.
					  //ScaleList = 16, // 화면비율마다 Scale을 지정
		FullScreenWidget = 32, // Widget의 크기를 화면에 꽉차게 수정한다.
							   //PositionList = 64,
							   //ZPositionList = 128,
	}

	[HideInInspector]
	public AlignType _alignType = AlignType.ScreenBounds;

	[HideInInspector]
	public AlignFlags _alignFlags;

	//[HideInInspector]
	//public bool[] _useFlags;

	//[HideInInspector]
	//public float[] _scales; // 배열의 인덱스는 ScreenRatioType과 동일순서.

	//[HideInInspector]
	//public Vector2[] _positions; // 배열의 인덱스는 ScreenRatioType과 동일순서.

	//[HideInInspector]
	//public float[] _zPositions; // 배열의 인덱스는 ScreenRatioType과 동일순서.

	//[HideInInspector]
	//public Vector2[] _widgetSizes; // 배열의 인덱스는 ScreenRatioType과 동일순서.

	[HideInInspector] public float _posFromTop;
	[HideInInspector] public float _posFromBottom;

	[HideInInspector] public AnchorOffset _leftOfs;
	[HideInInspector] public AnchorOffset _topOfs;
	[HideInInspector] public AnchorOffset _rightOfs;
	[HideInInspector] public AnchorOffset _bottomOfs;
	[HideInInspector] public Vector3 _origScale = Vector3.one;

	//Vector3 _alignOffset;

	[HideInInspector]
	public bool _supressZScaling = false; // 만약 scaling기능이 z방향에 대해 사이드이펙트를 발생시키는 경우, 이옵션을 켜서 z scaling을 끈다.

	[HideInInspector]
	public bool _modified = false; // 인스펙터 상에서의 디버깅용

	public static List<ResolutionAnchor> list = new List<ResolutionAnchor>();

	int _applyOnUpdate = 0;

	void copyFrom(ref AnchorOffset l, AnchorOffset r)
	{
		l = r;
		if (r != null)
			l = new AnchorOffset(r);
	}

	public void CopyFrom(ResolutionAnchor other)
	{
		_alignFlags = other._alignFlags;
		copyFrom(ref _leftOfs, other._leftOfs);
		copyFrom(ref _topOfs, other._topOfs);
		copyFrom(ref _rightOfs, other._rightOfs);
		copyFrom(ref _bottomOfs, other._bottomOfs);
		_origScale = other._origScale;
		//_positions = other._positions;
	}

	void OnEnable()
	{
		list.Add(this);

		//if (Application.isPlaying && ResolutionManager.Instance._opType != ResolutionManager.OpType.None)
		//{
		//	ScreenRatioType currRatioType = ResolutionManager.Instance._currRatioType;
		//	ApplyValue(currRatioType);

		//	if (Application.isPlaying && BitFlags.HasFlag(_alignFlags, AlignFlags.FullScreenWidget))
		//	{
		//		UIPanel panel = NGUITools.FindInParents<UIPanel>(gameObject);
		//		if (panel != null)
		//		{
		//			UIPanel[] panels = panel.GetComponentsInChildren<UIPanel>();
		//			foreach (UIPanel p in panels)
		//				p.UpdateAnchors();

		//			UIWidget[] widgets = panel.GetComponentsInChildren<UIWidget>();
		//			foreach (UIWidget widget in widgets)
		//				widget.UpdateAnchors();
		//		}
		//	}
		//}
	}
	void OnDisable()
	{
		list.Remove(this);
	}

	void Awake()
	{

	}

	void Start()
	{
		UpdateResolutionAnchor();
	}

	void OnDestroy()
	{
	}

	void Update()
	{
		// ResolutionAnchor들의 hierarchy관계에 따라 1회으로는 Anchor의 적용을 놓치는 경우가 있다.
		if (Application.isPlaying && (_applyOnUpdate < 1 || Application.isEditor))
		{
			_applyOnUpdate++;
			UpdateResolutionAnchor();
		}

		//if (Application.isPlaying && ResolutionManager.Instance._opType != ResolutionManager.OpType.None)
		//{
		//	ScreenRatioType currRatioType = ResolutionManager.Instance._currRatioType;
		//	ApplyValue(currRatioType);
		//}

		//#if UNITY_EDITOR

		//// 현재 화면비율이 16:9이고 'EditMode에서 해상도 대응'이 꺼져있는 경우에 한해서 Transform이 변화되었을 때 지동으로 Anchor값을 갱신해 준다.
		//if(!Application.isPlaying && !ResolutionManager._enableResolutionApplyInEditMode && ResolutionManager.Instance != null/* && ResolutionManager.Instance._currRatioType == ScreenRatioType.SR_16_9*/)
		//{
		//	if (BitFlags.HasFlag(_alignFlags, AlignFlags.PosTop | AlignFlags.PosLeft | AlignFlags.PosBottom | AlignFlags.PosRight | AlignFlags.ScaleList) && transform.hasChanged)
		//	{
		//		UpdateAnchor(false);
		//	}
		//}
		//#endif

	}

	public void UpdateResolutionAnchor()
	{
		internalUpdateResolutionAnchor();
	}
	public void UpdateResolutionAnchorForce()
	{
		internalUpdateResolutionAnchor(true);
	}

	void internalUpdateResolutionAnchor(bool force = false)
	{
		if ((Application.isPlaying || force) && ResolutionManager.Instance != null && ResolutionManager.Instance._opType != ResolutionManager.OpType.None)
		{
			ApplyValue(ResolutionManager.Instance.CurrentContentSize, true, true);
		}
	}
	//public void UpdateResolutionAnchor2()
	//{
	//	if (Application.isPlaying && ResolutionManager.Instance._opType != ResolutionManager.OpType.None)
	//	{
	//		ScreenRatioType currRatioType = ResolutionManager.Instance._currRatioType;
	//		ApplyValue(currRatioType, true, false);
	//	}
	//}

	/// <summary>
	/// 앵커의 Align 수치들을 갱신한다.
	/// </summary>
	/// <param name="forcely"></param>
	public void UpdateAnchor(bool forcely = true, bool updateOffset = true)
	{
		//FrDebug.Log("ResolutionAnchor[" + name + "] UpdateAnchor.");
		Vector2 contentSize = ResolutionManager.Instance.CurrentContentSize;

		UIRoot uiRoot = UIRoot.list.Count > 0 ? UIRoot.list[0] : null;
		if (uiRoot == null)
			return;

		float maxX = Mathf.CeilToInt(contentSize.x * 0.5f);
		float minX = -maxX;
		float maxY = Mathf.CeilToInt(contentSize.y * 0.5f);
		float minY = maxY;

		Matrix4x4 uiRootInvMat = uiRoot.transform.worldToLocalMatrix;

		bool modified = false;
		if (IntBitFlags.HasFlag((int)_alignFlags, (int)AlignFlags.FullScreenWidget))
		{
			if (forcely)
				modified = true;
		}
		if (IntBitFlags.HasFlag((int)_alignFlags, (int)AlignFlags.PosTop) && _topOfs != null)
		{
			if (updateOffset)
			{
				float newVal = maxY * (1f - _topOfs.Rel) - uiRootInvMat.MultiplyPoint(transform.position).y;
				if (forcely || Mathf.Abs(_topOfs.Abs - newVal) > Mathf.Epsilon)
				{
					_topOfs.Abs = Mathf.RoundToInt(newVal);
					modified = true;
				}
			}
			else
			{
				float newVal = 1f - (_topOfs.Abs + uiRootInvMat.MultiplyPoint(transform.position).y) / maxY;
				if (forcely || Mathf.Abs(_topOfs.Rel - newVal) > Mathf.Epsilon)
				{
					_topOfs.Rel = newVal;
					modified = true;
				}
			}
		}
		if (IntBitFlags.HasFlag((int)_alignFlags, (int)AlignFlags.PosRight) && _rightOfs != null)
		{
			if (updateOffset)
			{
				float newVal = maxX * (1f - _rightOfs.Rel) - uiRootInvMat.MultiplyPoint(transform.position).x;
				if (forcely || Mathf.Abs(_rightOfs.Abs - newVal) > Mathf.Epsilon)
				{
					_rightOfs.Abs = Mathf.RoundToInt(newVal);
					modified = true;
				}
			}
			else
			{
				float newVal = 1f - (_rightOfs.Abs + uiRootInvMat.MultiplyPoint(transform.position).x) / maxX;
				if (forcely || Mathf.Abs(_rightOfs.Rel - newVal) > Mathf.Epsilon)
				{
					_rightOfs.Rel = newVal;
					modified = true;
				}
			}
		}
		if (IntBitFlags.HasFlag((int)_alignFlags, (int)AlignFlags.PosBottom) && _bottomOfs != null)
		{
			if (updateOffset)
			{
				float newVal = uiRootInvMat.MultiplyPoint(transform.position).y - minY * (1f - _bottomOfs.Rel);
				if (forcely || Mathf.Abs(_bottomOfs.Abs - newVal) > Mathf.Epsilon)
				{
					_bottomOfs.Abs = Mathf.RoundToInt(newVal);
					modified = true;
				}
			}
			else
			{
				float newVal = 1f - (uiRootInvMat.MultiplyPoint(transform.position).y - _bottomOfs.Abs) / minY;
				if (forcely || Mathf.Abs(_bottomOfs.Rel - newVal) > Mathf.Epsilon)
				{
					_bottomOfs.Rel = newVal;
					modified = true;
				}
			}
		}
		if (IntBitFlags.HasFlag((int)_alignFlags, (int)AlignFlags.PosLeft) && _leftOfs != null)
		{
			if (updateOffset)
			{
				float newVal = uiRootInvMat.MultiplyPoint(transform.position).x - minX * (1f - _leftOfs.Rel);
				if (forcely || Mathf.Abs(_leftOfs.Abs - newVal) > Mathf.Epsilon)
				{
					_leftOfs.Abs = Mathf.RoundToInt(newVal);
					modified = true;
				}
			}
			else
			{
				float newVal = 1f - (uiRootInvMat.MultiplyPoint(transform.position).x - _leftOfs.Abs) / minX;
				if (forcely || Mathf.Abs(_leftOfs.Rel - newVal) > Mathf.Epsilon)
				{
					_leftOfs.Rel = newVal;
					modified = true;
				}
			}
		}

		if (IntBitFlags.HasFlag((int)_alignFlags, (int)AlignFlags.ScaleFit))
		{
			var defaultSize = ResolutionManager.DefaultContentSize;
			var curSize = ResolutionManager.Instance.CurrentContentSize;

			if (curSize != defaultSize)
			{
				float xRatio = (curSize.x > defaultSize.x) ? (curSize.x / defaultSize.x) : 1;
				float yRatio = (curSize.y > defaultSize.y) ? (curSize.y / defaultSize.y) : 1;
			}


		}
		//if (IntBitFlags.HasFlag((int)_alignFlags, (int)AlignFlags.ScaleList) && !_scales.IsNullOrEmpty())
		//{
		//	ScreenRatioType currRatioType = ResolutionManager.Instance._currRatioType;
		//	float newVal = transform.localScale.x;
		//	if (forcely || Mathf.Abs(_scales[(int)currRatioType] - newVal) > Mathf.Epsilon)
		//	{
		//		_scales[(int)currRatioType] = transform.localScale.x;
		//		modified = true;
		//	}
		//}
		//      if (IntBitFlags.HasFlag((int)_alignFlags, (int)AlignFlags.PositionList) && !_positions.IsNullOrEmpty())
		//{
		//	ScreenRatioType currRatioType = ResolutionManager.Instance._currRatioType;
		//	float newX = transform.localPosition.x;
		//	float newY = transform.localPosition.y;
		//	if (forcely || Mathf.Abs(_positions[(int)currRatioType].x - newX) > Mathf.Epsilon || Mathf.Abs(_positions[(int)currRatioType].y - newY) > Mathf.Epsilon)
		//	{
		//		_positions[(int)currRatioType].x = transform.localPosition.x;
		//		_positions[(int)currRatioType].y = transform.localPosition.y;
		//		modified = true;
		//	}
		//}
		//if (IntBitFlags.HasFlag((int)_alignFlags, (int)AlignFlags.ZPositionList) && !_zPositions.IsNullOrEmpty())
		//{
		//	ScreenRatioType currRatioType = ResolutionManager.Instance._currRatioType;
		//	float newZ = transform.localPosition.z;
		//	if (forcely || Mathf.Abs(_zPositions[(int)currRatioType] - newZ) > Mathf.Epsilon || Mathf.Abs(_zPositions[(int)currRatioType] - newZ) > Mathf.Epsilon)
		//	{
		//		_zPositions[(int)currRatioType] = transform.localPosition.z;
		//		modified = true;
		//	}
		//}

		if (modified)
		{
			FrDebug.Log("ResolutionAnchor[" + name + "] Modified.");
			_modified = true;
		}
	}


	//int _appliedFrameCount;

	/// <summary>
	/// 앵커설정대로 현재 오브젝트를 갱신시킨다.
	/// </summary>
	public void ApplyValue(Vector2 contentSize, bool allowFullScreenAnchor = true, bool allowTransformAnchor = true)
	{
		//FrDebug.Log("ResolutionAnchor[" + name + "] ApplyValue.");

		UIRoot uiRoot = UIRoot.list.Count > 0 ? UIRoot.list[0] : null;
		if (uiRoot == null)
			return;
		//--Matrix4x4 uiRootMat = uiRoot.transform.localToWorldMatrix;

		//Bounds bounds = ResolutionManager.Instance.screenBounds[(int)currRatioType];

		if (IntBitFlags.HasFlag((int)_alignFlags, (int)AlignFlags.FullScreenWidget) && allowFullScreenAnchor)
		{
			transform.position = uiRoot.transform.position;
			UIWidget widget = GetComponent<UIWidget>();
			if (widget != null)
			{
				widget.width = (int)contentSize.x + 2;
				widget.height = (int)contentSize.y + 2;
			}
		}
		float maxX = Mathf.CeilToInt(contentSize.x * 0.5f);
		float minX = -maxX;
		float maxY = Mathf.CeilToInt(contentSize.y * 0.5f);
		float minY = -maxY;
		if (allowTransformAnchor)
		{
			if (IntBitFlags.HasFlag((int)_alignFlags, (int)AlignFlags.PosTop))
			{
				float y = maxY * (1.0f - _topOfs.Rel) - _topOfs.Abs;
				y = uiRoot.transform.localToWorldMatrix.MultiplyPoint(new Vector3(0, y, 0)).y;
				Vector3 pos = transform.position; pos.y = y;
				transform.position = pos;
			}
			if (IntBitFlags.HasFlag((int)_alignFlags, (int)AlignFlags.PosBottom))
			{
				float y = minY * (1.0f - _bottomOfs.Rel) + _bottomOfs.Abs;
				y = uiRoot.transform.localToWorldMatrix.MultiplyPoint(new Vector3(0, y, 0)).y;
				Vector3 pos = transform.position; pos.y = y;
				transform.position = pos;
			}
			if (IntBitFlags.HasFlag((int)_alignFlags, (int)AlignFlags.PosLeft))
			{
				float x = minX * (1.0f - _leftOfs.Rel) + _leftOfs.Abs;
				x = uiRoot.transform.localToWorldMatrix.MultiplyPoint(new Vector3(x, 0, 0)).x;
				Vector3 pos = transform.position; pos.x = x;
				transform.position = pos;
			}
			if (IntBitFlags.HasFlag((int)_alignFlags, (int)AlignFlags.PosRight))
			{
				float x = maxX * (1.0f - _rightOfs.Rel) - _rightOfs.Abs;
				x = uiRoot.transform.localToWorldMatrix.MultiplyPoint(new Vector3(x, 0, 0)).x;
				Vector3 pos = transform.position; pos.x = x;
				transform.position = pos;
			}
			if (IntBitFlags.HasFlag((int)_alignFlags, (int)AlignFlags.ScaleFit))
			{
				var defaultSize = ResolutionManager.DefaultContentSize;
				var curSize = ResolutionManager.Instance.CurrentContentSize;

				if (defaultSize != curSize)
				{
					float xRatio = curSize.x / defaultSize.x;
					float yRatio = curSize.y / defaultSize.y;
					Vector3 localScale = (xRatio > yRatio ? xRatio : yRatio) * _origScale;
					transform.localScale = localScale;
				}
				else
				{
					transform.localScale = _origScale;
				}
			}
			//if (IntBitFlags.HasFlag((int)_alignFlags, (int)AlignFlags.ScaleList))
			//{
			//	if ((int)currRatioType >= _scales.Length)
			//		currRatioType = ScreenRatioType.SR_16_9;

			//	float s = _scales[(int)currRatioType];
			//	if (_supressZScaling)
			//		transform.localScale = new Vector3(s, s, 1);
			//	else
			//		transform.localScale = new Vector3(s, s, s);
			//}
			//if (IntBitFlags.HasFlag((int)_alignFlags, (int)AlignFlags.PositionList))
			//{
			//	if ((int)currRatioType >= _positions.Length)
			//		currRatioType = ScreenRatioType.SR_16_9;

			//	Vector2 pos = _positions[(int)currRatioType];
			//	transform.localPosition = new Vector3(pos.x, pos.y, transform.localPosition.z);
			//}
			//if (IntBitFlags.HasFlag((int)_alignFlags, (int)AlignFlags.ZPositionList))
			//{
			//	if ((int)currRatioType >= _zPositions.Length)
			//		currRatioType = ScreenRatioType.SR_16_9;

			//	float pos = _zPositions[(int)currRatioType];
			//	transform.localPosition = new Vector3(transform.localPosition.x, transform.localPosition.y, pos);
			//}
		}
	}

	//bool HasUseFlag(ScreenRatioType currRatioType)
	//{
	//	if (_useFlags != null && _useFlags.Length > (int)ResolutionManager.Instance._currRatioType && _useFlags[(int)ResolutionManager.Instance._currRatioType])
	//		return true;
	//	return false;
	//}

}
