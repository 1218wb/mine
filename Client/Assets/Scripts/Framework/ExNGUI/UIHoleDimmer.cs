using UnityEngine;
using System.Collections;
using System.Collections.Generic;

/// <summary>
/// 사각 또는 원형 구멍 위젯
/// </summary>
[ExecuteInEditMode]
[AddComponentMenu("FR NGUI/FR NGUI HoleDimmer")]
public class UIHoleDimmer : UITexture
{
	public enum HoleShapeType
	{
		Rectangle,
		Circle,
	}
	public HoleShapeType _holeShape;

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

	float screenWidth = 1280f;
	float screenHeight = 1280f; // 해상도 대응 생각해서 아예 세로를 크게.

	void OnRender(Material mat)
	{
		mat.SetFloat(@"_InvHoleH", mHeight==0 ? 0 : (screenHeight * 2/ mHeight));
		mat.SetFloat(@"_InvHoleW", mWidth==0 ? 0 : (screenWidth * 2/ mWidth));
	}

	public override void OnFill(List<Vector3> verts, List<Vector2> uvs, List<Color> cols)
	{
		Texture tex = mainTexture;
		if (tex == null) return;

		Rect outer = new Rect(uvRect.x * tex.width, uvRect.y * tex.height, tex.width * uvRect.width, tex.height * uvRect.height);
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
		_Fill(verts, uvs, cols, outer, inner);

		if (onPostFill != null)
			onPostFill(this, offset, verts, uvs, cols);
	}

	void _Fill(List<Vector3> verts, List<Vector2> uvs, List<Color> cols, Rect outer, Rect inner)
	{
		mOuterUV = outer;
		mInnerUV = inner;
		_SlicedFill(verts, uvs, cols);
	}

	// 화면 전체를 덮을 거대한 사각영역
	static protected Vector2 _bigPosMin = new Vector2(-1280, -1280);
	static protected Vector2 _bigPosMax = new Vector2(1280, 1280);

	void _SlicedFill(List<Vector3> verts, List<Vector2> uvs, List<Color> cols)
	{
		Vector4 br = border * pixelSize;

		var v = drawingDimensions;
		var u = drawingUVs;
		var c = drawingColor;

		if (br.x == 0f && br.y == 0f && br.z == 0f && br.w == 0f)
		{
			SimpleFill(verts, uvs, cols, ref v, ref u, ref c);
			return;
		}
	
		//하좌
		mTempPos[0].x = v.x;
		mTempPos[0].y = v.y;
		//상우
		mTempPos[3].x = v.z;
		mTempPos[3].y = v.w;

		//안쪽 하좌
		mTempPos[1].x = mTempPos[0].x + br.x;
		mTempPos[1].y = mTempPos[0].y + br.y;
		//안쪽 상우
		mTempPos[2].x = mTempPos[3].x - br.z;
		mTempPos[2].y = mTempPos[3].y - br.w;

		mTempUVs[0].x = mOuterUV.xMin;
		mTempUVs[0].y = mOuterUV.yMin;
		mTempUVs[1].x = mInnerUV.xMin;
		mTempUVs[1].y = mInnerUV.yMin;
		mTempUVs[2].x = mInnerUV.xMax;
		mTempUVs[2].y = mInnerUV.yMax;
		mTempUVs[3].x = mOuterUV.xMax;
		mTempUVs[3].y = mOuterUV.yMax;
	

		for (int x = 0; x < 3; ++x)
		{
			int x2 = x + 1;

			for (int y = 0; y < 3; ++y)
			{
				if (x == 1 && y == 1) continue;

				int y2 = y + 1;

				verts.Add(new Vector3(mTempPos[x].x, mTempPos[y].y));
				verts.Add(new Vector3(mTempPos[x].x, mTempPos[y2].y));
				verts.Add(new Vector3(mTempPos[x2].x, mTempPos[y2].y));
				verts.Add(new Vector3(mTempPos[x2].x, mTempPos[y].y));

				uvs.Add(new Vector2(mTempUVs[x].x, mTempUVs[y].y));
				uvs.Add(new Vector2(mTempUVs[x].x, mTempUVs[y2].y));
				uvs.Add(new Vector2(mTempUVs[x2].x, mTempUVs[y2].y));
				uvs.Add(new Vector2(mTempUVs[x2].x, mTempUVs[y].y));

				cols.Add(c);
				cols.Add(c);
				cols.Add(c);
				cols.Add(c);
			}
		}

		// 좌측 화면 덮기
		verts.Add(new Vector3(_bigPosMin.x, _bigPosMax.y));
		verts.Add(new Vector3(mTempPos[0].x, _bigPosMax.y));
		verts.Add(new Vector3(mTempPos[0].x, _bigPosMin.y));
		verts.Add(new Vector3(_bigPosMin.x, _bigPosMin.y));
		// 우측 화면 덮기
		verts.Add(new Vector3(mTempPos[3].x, _bigPosMax.y));
		verts.Add(new Vector3(_bigPosMax.x, _bigPosMax.y));
		verts.Add(new Vector3(_bigPosMax.x, _bigPosMin.y));
		verts.Add(new Vector3(mTempPos[3].x, _bigPosMin.y));
		// 상단 화면 덮기
		verts.Add(new Vector3(mTempPos[0].x, _bigPosMax.y));
		verts.Add(new Vector3(mTempPos[3].x, _bigPosMax.y));
		verts.Add(new Vector3(mTempPos[3].x, mTempPos[3].y));
		verts.Add(new Vector3(mTempPos[0].x, mTempPos[3].y));
		// 하단 화면 덮기
		verts.Add(new Vector3(mTempPos[0].x, mTempPos[0].y));
		verts.Add(new Vector3(mTempPos[3].x, mTempPos[0].y));
		verts.Add(new Vector3(mTempPos[3].x, _bigPosMin.y));
		verts.Add(new Vector3(mTempPos[0].x, _bigPosMin.y));

		for (int i = 0; i < 4*4; i++)
		{
			uvs.Add(new Vector2(0, 0));
			cols.Add(c);
		}
	}

	//public override void OnFill(List<Vector3> verts, List<Vector2> uvs, List<Color> cols)
	//{
	//	Color col = drawingColor;

	//	_MakeQuad(verts, uvs, cols, col, new Vector3(-screenWidth, -screenHeight), new Vector3(-screenWidth, screenHeight), new Vector3(screenWidth, screenHeight), new Vector3(screenWidth, -screenHeight));
	//}

	//void _MakeQuad(List<Vector3> verts, List<Vector2> uvs, List<Color> cols, Color color, Vector3 v0, Vector3 v1, Vector3 v2, Vector3 v3)
	//{
	//	verts.Add(v0);
	//	verts.Add(v1);
	//	verts.Add(v2);
	//	verts.Add(v3);

	//	uvs.Add(new Vector2(0, 0));
	//	uvs.Add(new Vector2(0, 1));
	//	uvs.Add(new Vector2(1, 1));
	//	uvs.Add(new Vector2(1, 0));

	//	for (int i = 0; i < 4; i++)
	//		cols.Add(color);
	//}
}
