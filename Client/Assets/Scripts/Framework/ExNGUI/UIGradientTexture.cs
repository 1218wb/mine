using UnityEngine;
using System.Collections;
using System.Collections.Generic;

/// <summary>
/// Y축상의 특정 지점부터 점차 투명해지는 UITexture. alpha값은 1 ~ _bottomAlpha까지 선형으로 줄어든다.
/// </summary>
[ExecuteInEditMode]
[AddComponentMenu("RF NGUI/RGradientTexture")]
public class UIGradientTexture : UITexture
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
		Vector4 v = drawingDimensions;
		Rect uvRc = uvRect;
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
		Color col = premultipliedAlpha ? NGUITools.ApplyPMA(colF) : colF;

		colF.a = finalAlpha * _bottomAlpha;
		Color bottomCol = premultipliedAlpha ? NGUITools.ApplyPMA(colF) : colF;

		float midH = Mathf.Clamp(_midHeight, 0F, 1F);
		float midPosY = v.y + (v.w - v.y) * midH;
		float midTexY = uvRc.yMin + (uvRc.yMax - uvRc.yMin) * midH;

		//
		// 하단 ( y=0.0 ~ y=midH)
		//

		// pos
		verts.Add(new Vector3(v.x, v.y));
		verts.Add(new Vector3(v.x, midPosY));
		verts.Add(new Vector3(v.z, midPosY));
		verts.Add(new Vector3(v.z, v.y));
		// uv
		uvs.Add(new Vector2(uvRc.xMin, uvRc.yMin));
		uvs.Add(new Vector2(uvRc.xMin, midTexY));
		uvs.Add(new Vector2(uvRc.xMax, midTexY));
		uvs.Add(new Vector2(uvRc.xMax, uvRc.yMin));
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
		uvs.Add(new Vector2(uvRc.xMin, midTexY));
		uvs.Add(new Vector2(uvRc.xMin, uvRc.yMax));
		uvs.Add(new Vector2(uvRc.xMax, uvRc.yMax));
		uvs.Add(new Vector2(uvRc.xMax, midTexY));
		// color
		cols.Add(col);
		cols.Add(col);
		cols.Add(col);
		cols.Add(col);
	}


}
