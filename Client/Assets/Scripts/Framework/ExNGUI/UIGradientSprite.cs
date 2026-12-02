using UnityEngine;
using System.Collections;
using System.Collections.Generic;

/// <summary>
/// Y축상의 특정 지점부터 점차 투명해지는 UISprite. alpha값은 1 ~ _bottomAlpha까지 선형으로 줄어든다.
/// </summary>
[ExecuteInEditMode]
[AddComponentMenu("FR NGUI/GradientSprite")]
public class UIGradientSprite : UISprite
{
	/// <summary>
	/// 투명도가 시작되는 지점. 0는 bottom, 1은 top을 의미.
	/// </summary>
	public float _midHeight = 0.5F;

	/// <summary>
	/// bottom부분의 알파값.
	/// </summary>
	public float _bottomAlpha = 0.0F;

	public override void OnFill(List<Vector3> verts, List<Vector2> uvs, List<Color> cols)
	{
		Texture tex = mainTexture;

		if (tex != null)
		{
			if (mSprite == null) mSprite = atlas.GetSprite(spriteName);
			if (mSprite == null) return;

			mOuterUV.Set(mSprite.x, mSprite.y, mSprite.width, mSprite.height);
			mInnerUV.Set(mSprite.x + mSprite.borderLeft, mSprite.y + mSprite.borderTop,
				mSprite.width - mSprite.borderLeft - mSprite.borderRight,
				mSprite.height - mSprite.borderBottom - mSprite.borderTop);

			mOuterUV = NGUIMath.ConvertToTexCoords(mOuterUV, tex.width, tex.height);
			mInnerUV = NGUIMath.ConvertToTexCoords(mInnerUV, tex.width, tex.height);
		}

		switch (type)
		{
			case Type.Sliced:
				SlicedFillGradient(verts, uvs, cols);
				break;
			default:
				SimpleFillGradient(verts, uvs, cols);
				break;
		}
	}

	protected void SimpleFillGradient(List<Vector3> verts, List<Vector2> uvs, List<Color> cols)
	{
		Vector2 uv0 = new Vector2(mOuterUV.xMin, mOuterUV.yMin);
		Vector2 uv1 = new Vector2(mOuterUV.xMax, mOuterUV.yMax);

		Vector4 v = drawingDimensions;

		/* Vertex 순서
		 *1(v.x, v.w)--2(v.z, v.w)
		 * |                /   |
		 * |             /      |
		 * |         /          |
		 * |     /              |
		 *0(v.x, v.y)--3(v.z, v.y)
		*/

		Color colF = color;
		colF.a = finalAlpha;
		Color32 col = atlas.premultipliedAlpha ? NGUITools.ApplyPMA(colF) : colF;

		colF.a = finalAlpha * _bottomAlpha;
		Color32 bottomCol = atlas.premultipliedAlpha ? NGUITools.ApplyPMA(colF) : colF;

		float midH = Mathf.Clamp(_midHeight, 0F, 1F);

		//
		// 하단 ( y=0.0 ~ y=midH)
		//

		// pos
		float midPosY = v.y + (v.w - v.y) * midH;
		verts.Add(new Vector3(v.x, v.y));
		verts.Add(new Vector3(v.x, midPosY));
		verts.Add(new Vector3(v.z, midPosY));
		verts.Add(new Vector3(v.z, v.y));
		// uv
		float midTexY = uv0.y + (uv1.y - uv0.y) * midH;
		uvs.Add(uv0);
		uvs.Add(new Vector2(uv0.x, midTexY));
		uvs.Add(new Vector2(uv1.x, midTexY));
		uvs.Add(new Vector2(uv1.x, uv0.y));
		// color
		cols.Add(bottomCol);
		cols.Add(col);
		cols.Add(col);
		cols.Add(bottomCol);

		//
		// 상단 ( y=midH ~ y=1.0)
		//

		// pos
		verts.Add(new Vector3(v.x, midPosY));
		verts.Add(new Vector3(v.x, v.w));
		verts.Add(new Vector3(v.z, v.w));
		verts.Add(new Vector3(v.z, midPosY));
		// uv
		uvs.Add(new Vector2(uv0.x, midTexY));
		uvs.Add(new Vector2(uv0.x, uv1.y));
		uvs.Add(new Vector2(uv1.x, uv1.y));
		uvs.Add(new Vector2(uv1.x, midTexY));
		// color
		cols.Add(col);
		cols.Add(col);
		cols.Add(col);
		cols.Add(col);
	}

	// Static variables to reduce garbage collection
	//static Vector2[] mTempPos = new Vector2[4];
	//static Vector2[] mTempUVs = new Vector2[4];
	static float[] mTempHeightNorms = new float[4] {0,0,0,0}; // 각지점의 높이를 전체높이로 normalize한 값

	protected void SlicedFillGradient(List<Vector3> verts, List<Vector2> uvs, List<Color> cols)
	{
		var v = drawingDimensions;
		var u = drawingUVs;
		var c = drawingColor;

		if (!mSprite.hasBorder)
		{
			SimpleFill(verts, uvs, cols, ref v, ref u, ref c);
			return;
		}

		Vector4 br = border * atlas.pixelSize;

		/* Vertex 순서 및 temp변수가 의미하는 지점
		 *
		 *                     temp[3]
		 *1(d.x, d.w)--2(d.z, d.w)
		 * |                /     |
		 * |    +---temp[2] |
		 * |    |    /     |     |
		 * |temp[1]---+     |
		 * |     /               |
		 *0(d.x, d.y)--3(d.z, d.y)
		 *(temp[0]
		*/

		mTempPos[0].x = v.x;
		mTempPos[0].y = v.y;
		mTempPos[3].x = v.z;
		mTempPos[3].y = v.w;

		mTempPos[1].x = mTempPos[0].x + br.x;
		mTempPos[1].y = mTempPos[0].y + br.y;
		mTempPos[2].x = mTempPos[3].x - br.z;
		mTempPos[2].y = mTempPos[3].y - br.w;

		mTempUVs[0] = new Vector2(mOuterUV.xMin, mOuterUV.yMin);
		mTempUVs[1] = new Vector2(mInnerUV.xMin, mInnerUV.yMin);
		mTempUVs[2] = new Vector2(mInnerUV.xMax, mInnerUV.yMax);
		mTempUVs[3] = new Vector2(mOuterUV.xMax, mOuterUV.yMax);

		float midH = Mathf.Clamp(_midHeight, 0F, 1F);

		// 알파감소가 시작되는 _midHeight지점이 어느 구역에 있나 조사하여 midHeightCell에 담아둔다.
 		int midHeightCell = 0;
		float totalH = v.w - v.y;
		for(int i=0; i<3; i++)
		{
			float hRate = (mTempPos[i+1].y-v.y) / totalH;
			mTempHeightNorms[i + 1] = hRate; // 각 셀구역의 높이값도 mTempHeightNorms[iCell]에 담아둔다.
			if(hRate >= midH) {
				midHeightCell = i;
				break;
			}
		}

		Color colF = color;
		colF.a = finalAlpha;
		Color32 col = atlas.premultipliedAlpha ? NGUITools.ApplyPMA(colF) : colF;

		for (int x = 0; x < 3; ++x)
		{
			int x2 = x + 1;

			for (int y = 0; y < 3; ++y)
			{
				if (centerType == AdvancedType.Invisible && x == 1 && y == 1) continue;

				int y2 = y + 1;

				if(y > midHeightCell) // 현재 y셀이 알파감소하지 않는 구간에 있는 경우. 보통 윗부분에 해당 ( alpha = 1)
				{
					verts.Add(new Vector3(mTempPos[x].x, mTempPos[y].y));
					verts.Add(new Vector3(mTempPos[x].x, mTempPos[y2].y));
					verts.Add(new Vector3(mTempPos[x2].x, mTempPos[y2].y));
					verts.Add(new Vector3(mTempPos[x2].x, mTempPos[y].y));

					uvs.Add(new Vector2(mTempUVs[x].x, mTempUVs[y].y));
					uvs.Add(new Vector2(mTempUVs[x].x, mTempUVs[y2].y));
					uvs.Add(new Vector2(mTempUVs[x2].x, mTempUVs[y2].y));
					uvs.Add(new Vector2(mTempUVs[x2].x, mTempUVs[y].y));

					cols.Add(col);
					cols.Add(col);
					cols.Add(col);
					cols.Add(col);
				}
				else if(y < midHeightCell) // y셀이 알파감소구간에 완전히 포함되어 있는 경우. 보통 아랫부분에 해당 (예: alpha = [0.8 ~ 0.0] )
				{
					float topAlpha = _bottomAlpha + (_midHeight == 0 ? 0 : ((1.0F - _bottomAlpha) * mTempHeightNorms[y + 1] / _midHeight));
					float bottomAlpha = _bottomAlpha + (_midHeight == 0 ? 0 : ((1.0F - _bottomAlpha) * mTempHeightNorms[y] / _midHeight));

					Color colTopF = color;
					colTopF.a = topAlpha;
					Color32 colTop = atlas.premultipliedAlpha ? NGUITools.ApplyPMA(colTopF) : colTopF;
					Color colBottomF = color;
					colBottomF.a = bottomAlpha;
					Color32 colBottom = atlas.premultipliedAlpha ? NGUITools.ApplyPMA(colBottomF) : colBottomF;

					verts.Add(new Vector3(mTempPos[x].x, mTempPos[y].y));
					verts.Add(new Vector3(mTempPos[x].x, mTempPos[y2].y));
					verts.Add(new Vector3(mTempPos[x2].x, mTempPos[y2].y));
					verts.Add(new Vector3(mTempPos[x2].x, mTempPos[y].y));

					uvs.Add(new Vector2(mTempUVs[x].x, mTempUVs[y].y));
					uvs.Add(new Vector2(mTempUVs[x].x, mTempUVs[y2].y));
					uvs.Add(new Vector2(mTempUVs[x2].x, mTempUVs[y2].y));
					uvs.Add(new Vector2(mTempUVs[x2].x, mTempUVs[y].y));

					cols.Add(colBottom);
					cols.Add(colTop);
					cols.Add(colTop);
					cols.Add(colBottom);
				}
				else // 이 y셀에서 알파감소구간이 시작되는 경우. 보통 중간부분에 해당 ( 이 셀에서는 두 영역이 생긴다 [1.0 ~ 1.0], [1.0 ~ 0.8] )
				{
					float midPosY = v.y + (v.w - v.y) * midH;
					float midTexY = mTempUVs[y].y + (mTempUVs[y2].y - mTempUVs[y].y) * (midH - mTempHeightNorms[y]) / (mTempHeightNorms[y2] - mTempHeightNorms[y]);

					//
					// 하단  y범위: [mTempHeightNorms[y], midH]
					//

					// pos

					verts.Add(new Vector3(mTempPos[x].x, mTempPos[y].y));
					verts.Add(new Vector3(mTempPos[x].x, midPosY));
					verts.Add(new Vector3(mTempPos[x2].x, midPosY));
					verts.Add(new Vector3(mTempPos[x2].x, mTempPos[y].y));
					// uv

					uvs.Add(new Vector2(mTempUVs[x].x, mTempUVs[y].y));
					uvs.Add(new Vector2(mTempUVs[x].x, midTexY));
					uvs.Add(new Vector2(mTempUVs[x2].x, midTexY));
					uvs.Add(new Vector2(mTempUVs[x2].x, mTempUVs[y].y));
					// color
					float bottomAlpha = _bottomAlpha + (_midHeight == 0 ? 0 : ((1.0F - _bottomAlpha) * mTempHeightNorms[y] / _midHeight));
					Color colBottomF = color;
					colBottomF.a = bottomAlpha;
					Color32 colBottom = atlas.premultipliedAlpha ? NGUITools.ApplyPMA(colBottomF) : colBottomF;

					cols.Add(colBottom);
					cols.Add(col);
					cols.Add(col);
					cols.Add(colBottom);

					//
					// 상단 y범위: [midH, mTempHeightNorms[y+1]]
					//

					// pos
					verts.Add(new Vector3(mTempPos[x].x, midPosY));
					verts.Add(new Vector3(mTempPos[x].x, mTempPos[y2].y));
					verts.Add(new Vector3(mTempPos[x2].x, mTempPos[y2].y));
					verts.Add(new Vector3(mTempPos[x2].x, midPosY));
					// uv
					uvs.Add(new Vector2(mTempUVs[x].x, midTexY));
					uvs.Add(new Vector2(mTempUVs[x].x, mTempUVs[y2].y));
					uvs.Add(new Vector2(mTempUVs[x2].x, mTempUVs[y2].y));
					uvs.Add(new Vector2(mTempUVs[x2].x, midTexY));
					// color
					cols.Add(col);
					cols.Add(col);
					cols.Add(col);
					cols.Add(col);
				}
			}
		}
	}
}
