using UnityEngine;
using System.Collections;
using System.Collections.Generic;

/// <summary>
/// 원형 UITexture
/// </summary>
[ExecuteInEditMode]
[AddComponentMenu("FR NGUI/RfNGUI CircleTexture")]
public class UICircleTexture : UITexture
{
	public int _division8x = 1;

	public override void OnFill(List<Vector3> verts, List<Vector2> uvs, List<Color> cols)
	{
		Vector4 v = drawingDimensions;
		Rect uvRc = uvRect;

		Color col = drawingColor;

		Vector3 halfSize = new Vector3( (v.z - v.x) * 0.5f, (v.w - v.y) * 0.5f, 0);
		Vector3 center = new Vector3(v.x, v.y, 0) + halfSize;

		Vector2 halfUV = new Vector2((uvRc.xMax - uvRc.xMin) * 0.5f, (uvRc.yMax - uvRc.yMin)* 0.5f);
		Vector2 centerUV = new Vector2(uvRc.xMin, uvRc.yMin) +  halfUV;
		
		Vector3 prevPos = center + new Vector3(0, halfSize.y, 0);
		Vector2 prevUV = centerUV + new Vector2(0, halfUV.y);

		/* Vertex 순서
		 *1(v.x, v.w)--2(v.z, v.w)
		 * |                /
		 * |             /
		 * |         /  
		 * |     /      
		 *0,3(v.x, v.y)
		*/

		int division = Mathf.Min(64, _division8x * 8);

		for (int i = 1; i <= division; i++)
		{
			float theta = Mathf.PI * 2 * i / division;
			float sinVal = Mathf.Sin(theta);
			float cosVal = Mathf.Cos(theta);
			Vector3 pos = new Vector3(center.x + halfSize.x * sinVal, center.y + halfSize.y * cosVal);
			verts.Add(center);
			verts.Add(prevPos);
			verts.Add(pos);
			verts.Add(pos);

			Vector2 uv = new Vector2(centerUV.x + halfUV.x * sinVal, centerUV.y + halfUV.y * cosVal);
			uvs.Add(centerUV);
			uvs.Add(prevUV);
			uvs.Add(uv);
			uvs.Add(uv);

			cols.Add(col);
			cols.Add(col);
			cols.Add(col);
			cols.Add(col);

			prevPos = pos;
			prevUV = uv;
		}
	}


}
