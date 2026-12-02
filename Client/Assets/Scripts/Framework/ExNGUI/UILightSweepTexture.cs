using UnityEngine;
using System.Collections.Generic;

/// <summary>
/// UVAnimTexture
/// </summary>

[ExecuteInEditMode]
[RequireComponent(typeof(UILightSweepTextureUVTween))]
[AddComponentMenu("NGUI/UI/Light Sweep Texture")]
public class UILightSweepTexture : UITexture
{
	[HideInInspector] [SerializeField] float _lightUvScale = 1;
	//[HideInInspector] [SerializeField] float _lightScale2 = 1;
	float _uvSweep;
	float _uvSweep2;

	public float lightUvScale
	{
		get { return _lightUvScale; }
		set { _lightUvScale = value; }
	}
	//public float lightScale2
	//{
	//	get { return _lightScale2; }
	//	set { _lightScale2 = value; }
	//}

	public float uvSweep
	{
		get { return _uvSweep;  } 
		set {
			if (_uvSweep != value)
			{
				_uvSweep = value;
				//MarkAsChanged();
			}
		}
	}
	public float uvSweep2
	{
		get { return _uvSweep2; }
		set
		{
			if (_uvSweep2 != value)
			{
				_uvSweep2 = value;
				//MarkAsChanged();
			}
		}
	}
	

	override protected void Awake()
	{
		base.Awake();

		useUV2 = true;
		uniqueDrawcall = true;
	}


	protected override void OnStart()
	{
		base.OnStart();

		//material = new Material(Shader.Find("FR Light Sweep"));
	}

#if UNITY_EDITOR
	void UpdateInEditMode()
	{
		//if (m_uvSpeed == Vector2.zero)
		//	return;
		//m_uvPos.x += SfxManager.s_timeDeltaInEditMode * m_uvSpeed.x;
		//m_uvPos.y += SfxManager.s_timeDeltaInEditMode * m_uvSpeed.y;
		MarkAsChanged();
	}
#endif

	protected override void OnEnable()
	{
		base.OnEnable();
		onRender += OnRender;
	}

	protected override void OnDisable()
	{
		base.OnDisable();
		onRender -= OnRender;
	}

	void OnRender(Material mat)
	{
		mat.SetFloat("_SweepPos0", _uvSweep * _lightUvScale);
		mat.SetFloat("_SweepPos1", _uvSweep2 * _lightUvScale);
	}

	protected override void OnUpdate()
	{
		//if(m_uvSpeed==Vector2.zero)
		//	return;
		//m_uvPos.x += Time.deltaTime * m_uvSpeed.x;
		//m_uvPos.y += Time.deltaTime * m_uvSpeed.y;
		//MarkAsChanged();
		base.OnUpdate();

		//if (material != null)
		//{
		//	material.SetFloat("_SweepPos0", _uvSweep.x);
		//	material.SetFloat("_SweepPos1", _uvSweep2.x);
		//}
		return;
	}

	override public void OnFillWithUV2(List<Vector3> verts, List<Vector2> uvs, List<Color> cols, List<Vector2> uv2s)
	{
		//int prevVertCnt = verts.Count;

		OnFill2(verts, uvs, cols, uv2s);

		//int nowVertCnt = verts.Count;

		//Color redColor = Color.red;
		//redColor.a = drawingColor.a;

		//// red 채널용
		//for (int i = prevVertCnt; i < nowVertCnt; ++i)
		//{
		//	var v = verts[i];
		//	v.z = _uvSweep.x;
		//	verts[i] = v;
		//	cols[i] = redColor;
		//}

		//// green 채널용 (위의 vertex들을 복제한다)
		//Color greenColor = Color.green;
		//greenColor.a = drawingColor.a;

		//int count = nowVertCnt - prevVertCnt;
		//for (int i = 0; i < count; ++i)
		//{
		//	var v = verts[prevVertCnt + i];
		//	verts.Add(new Vector3(v.x, v.y,_uvSweep2.x));
		//	uvs.Add(uvs[prevVertCnt + i]);
		//	cols.Add(greenColor);
		//}

		//Color col = drawingColor;

		//Vector4 v = drawingDimensions;

		//verts.Add(new Vector3(v.x, v.y));
		//verts.Add(new Vector3(v.x, v.w));
		//verts.Add(new Vector3(v.z, v.w));
		//verts.Add(new Vector3(v.z, v.y));

		//Rect rc = uvRect;
		//float xMin = rc.xMin + _uvSweep.x;
		//float xMax = rc.xMax + _uvSweep.x;
		//float yMin = rc.yMin + _uvSweep.y;
		//float yMax = rc.yMax + _uvSweep.y;

		//uvs.Add(new Vector2(uvRect.xMin, yMin));
		//uvs.Add(new Vector2(xMin, yMax));
		//uvs.Add(new Vector2(xMax, yMax));
		//uvs.Add(new Vector2(xMax, yMin));

		//cols.Add(col);
		//cols.Add(col);
		//cols.Add(col);
		//cols.Add(col);
	}

	void OnFill2(List<Vector3> verts, List<Vector2> uvs, List<Color> cols, List<Vector2> uv2s)
	{
		Texture tex = mainTexture;
		if (tex == null) return;

		Rect rc = uvRect;
		Rect outer = new Rect(rc.x * tex.width, rc.y * tex.height, tex.width * rc.width, tex.height * rc.height);
		Rect inner = outer;
		Vector4 br = border;
		inner.xMin += br.x;
		inner.yMin += br.y;
		inner.xMax -= br.z;
		inner.yMax -= br.w;

		float w = 1f / tex.width;
		float h = 1f / tex.height;

		outer.xMin *= w;
		outer.xMax *= w;
		outer.yMin *= h;
		outer.yMax *= h;

		inner.xMin *= w;
		inner.xMax *= w;
		inner.yMin *= h;
		inner.yMax *= h;

		int offset = verts.Count;

		{
			mOuterUV = outer;
			mInnerUV = inner;

			var v = drawingDimensions;
			var u = drawingUVs;
			var c = drawingColor;

			if (type == Type.Sliced)
				SlicedFill2(verts, uvs, cols, uv2s, ref v, ref u, ref c);
			else
				SimpleFill2(verts, uvs, cols, uv2s, ref v, ref u, ref c);

		}

		if (onPostFill != null)
			onPostFill(this, offset, verts, uvs, cols);
	}

	protected void SlicedFill2(List<Vector3> verts, List<Vector2> uvs, List<Color> cols, List<Vector2> uv2s, ref Vector4 v, ref Vector4 u, ref Color gc)
	{
		Vector4 br = border * pixelSize;

		if (br.x == 0f && br.y == 0f && br.z == 0f && br.w == 0f)
		{
			SimpleFill(verts, uvs, cols, ref v, ref u, ref gc);
			return;
		}

		mTempPos[0].x = v.x;
		mTempPos[0].y = v.y;
		mTempPos[3].x = v.z;
		mTempPos[3].y = v.w;

		float cx = v.z - v.x;
		float cy = v.w - v.y;

		if (mFlip == Flip.Horizontally || mFlip == Flip.Both)
		{
			mTempPos[1].x = mTempPos[0].x + br.z;
			mTempPos[2].x = mTempPos[3].x - br.x;

			mTempUVs[3].x = mOuterUV.xMin;
			mTempUVs[2].x = mInnerUV.xMin;
			mTempUVs[1].x = mInnerUV.xMax;
			mTempUVs[0].x = mOuterUV.xMax;

			//mTempUV2s[3].x = mOuterUV.xMin * _lightUvScale;
			//mTempUV2s[2].x = Mathf.Lerp(mOuterUV.xMin, mOuterUV.xMax, br.z / cx) * _lightUvScale;
			//mTempUV2s[1].x = Mathf.Lerp(mOuterUV.xMax, mOuterUV.xMin, br.x / cx) * _lightUvScale;
			//mTempUV2s[0].x = mOuterUV.xMax * _lightUvScale;
		}
		else
		{
			mTempPos[1].x = mTempPos[0].x + br.x;
			mTempPos[2].x = mTempPos[3].x - br.z;

			mTempUVs[0].x = mOuterUV.xMin;
			mTempUVs[1].x = mInnerUV.xMin;
			mTempUVs[2].x = mInnerUV.xMax;
			mTempUVs[3].x = mOuterUV.xMax;

			
		}
		// LightTex 는 방향을 바꾸지 않는다.
		mTempUV2s[0].x = mOuterUV.xMin * _lightUvScale;
		mTempUV2s[1].x = Mathf.Lerp(mOuterUV.xMin, mOuterUV.xMax, br.z / cx) * _lightUvScale;
		mTempUV2s[2].x = Mathf.Lerp(mOuterUV.xMax, mOuterUV.xMin, br.x / cx) * _lightUvScale;
		mTempUV2s[3].x = mOuterUV.xMax * _lightUvScale;

		if (mFlip == Flip.Vertically || mFlip == Flip.Both)
		{
			mTempPos[1].y = mTempPos[0].y + br.w;
			mTempPos[2].y = mTempPos[3].y - br.y;

			mTempUVs[3].y = mOuterUV.yMin;
			mTempUVs[2].y = mInnerUV.yMin;
			mTempUVs[1].y = mInnerUV.yMax;
			mTempUVs[0].y = mOuterUV.yMax;

			//mTempUV2s[3].y = mOuterUV.yMin;
			//mTempUV2s[2].y = Mathf.Lerp(mOuterUV.yMin, mOuterUV.yMax, br.w / cy);
			//mTempUV2s[1].y = Mathf.Lerp(mOuterUV.yMax, mOuterUV.yMin, br.y / cy);
			//mTempUV2s[0].y = mOuterUV.yMax;
		}
		else
		{
			mTempPos[1].y = mTempPos[0].y + br.y;
			mTempPos[2].y = mTempPos[3].y - br.w;

			mTempUVs[0].y = mOuterUV.yMin;
			mTempUVs[1].y = mInnerUV.yMin;
			mTempUVs[2].y = mInnerUV.yMax;
			mTempUVs[3].y = mOuterUV.yMax;

			
		}
		// LightTex 는 방향을 바꾸지 않는다.
		mTempUV2s[0].y = mOuterUV.yMin;
		mTempUV2s[1].y = Mathf.Lerp(mOuterUV.yMin, mOuterUV.yMax, br.w / cy);
		mTempUV2s[2].y = Mathf.Lerp(mOuterUV.yMax, mOuterUV.yMin, br.y / cy);
		mTempUV2s[3].y = mOuterUV.yMax;

		for (int x = 0; x < 3; ++x)
		{
			int x2 = x + 1;

			for (int y = 0; y < 3; ++y)
			{
				if (centerType == AdvancedType.Invisible && x == 1 && y == 1) continue;

				int y2 = y + 1;

				verts.Add(new Vector3(mTempPos[x].x, mTempPos[y].y));
				verts.Add(new Vector3(mTempPos[x].x, mTempPos[y2].y));
				verts.Add(new Vector3(mTempPos[x2].x, mTempPos[y2].y));
				verts.Add(new Vector3(mTempPos[x2].x, mTempPos[y].y));

				uvs.Add(new Vector2(mTempUVs[x].x, mTempUVs[y].y));
				uvs.Add(new Vector2(mTempUVs[x].x, mTempUVs[y2].y));
				uvs.Add(new Vector2(mTempUVs[x2].x, mTempUVs[y2].y));
				uvs.Add(new Vector2(mTempUVs[x2].x, mTempUVs[y].y));

				uv2s.Add(new Vector2(mTempUV2s[x].x, mTempUV2s[y].y));
				uv2s.Add(new Vector2(mTempUV2s[x].x, mTempUV2s[y2].y));
				uv2s.Add(new Vector2(mTempUV2s[x2].x, mTempUV2s[y2].y));
				uv2s.Add(new Vector2(mTempUV2s[x2].x, mTempUV2s[y].y));

				if (!mApplyGradient)
				{
					cols.Add(gc);
					cols.Add(gc);
					cols.Add(gc);
					cols.Add(gc);
				}
				else
				{
					AddVertexColours(cols, ref gc, x, y);
					AddVertexColours(cols, ref gc, x, y2);
					AddVertexColours(cols, ref gc, x2, y2);
					AddVertexColours(cols, ref gc, x2, y);
				}
			}
		}

		
	}
	void SimpleFill2(List<Vector3> verts, List<Vector2> uvs, List<Color> cols, List<Vector2> uv2s, ref Vector4 v, ref Vector4 u, ref Color c)
	{
#if NGUI_CUSTOM_020
		if(mUseInner)
			u = new Vector4(mInnerUV.xMin, mInnerUV.yMin, mInnerUV.xMax, mInnerUV.yMax);
#endif
		verts.Add(new Vector3(v.x, v.y));
		verts.Add(new Vector3(v.x, v.w));
		verts.Add(new Vector3(v.z, v.w));
		verts.Add(new Vector3(v.z, v.y));

		uvs.Add(new Vector2(u.x, u.y));
		uvs.Add(new Vector2(u.x, u.w));
		uvs.Add(new Vector2(u.z, u.w));
		uvs.Add(new Vector2(u.z, u.y));

		float u_x = u.x * _lightUvScale;
		float u_z = u.z * _lightUvScale;

		float u2a; 
		float u2b;
		if (mFlip == Flip.Vertically || mFlip == Flip.Both)
		{
			u2a = u.w;
			u2b = u.y;
		}
		else
		{
			u2a = u.y;
			u2b = u.w;
		}
		uv2s.Add(new Vector2(u_x, u2a));
		uv2s.Add(new Vector2(u_x, u2b));
		uv2s.Add(new Vector2(u_z, u2b));
		uv2s.Add(new Vector2(u_z, u2a));

		if (!mApplyGradient)
		{
			cols.Add(c);
			cols.Add(c);
			cols.Add(c);
			cols.Add(c);
		}
		else
		{
			AddVertexColours(cols, ref c, 1, 1);
			AddVertexColours(cols, ref c, 1, 2);
			AddVertexColours(cols, ref c, 2, 2);
			AddVertexColours(cols, ref c, 2, 1);
		}
	}
}