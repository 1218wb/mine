using UnityEngine;
using System.Collections;
using System.Collections.Generic;

/// <summary>
/// Line Draw용 UITexture
/// </summary>
[ExecuteInEditMode]
[AddComponentMenu("FR NGUI/LineSprite")]
public class UILineSprite : UISprite
{
	//public int _division = 5;
	public float _width = 10;
	public bool _texcoordHorz = false;
	public Vector3[] _points;

	static List<float> _tempLengthes = new List<float>();
	public override void OnFill(List<Vector3> verts, List<Vector2> uvs, List<Color> cols)
	{
		if (_points == null)
			return;
		if (_points.Length < 2)
			return;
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

		Vector2 uv0 = new Vector2(mOuterUV.xMin, mOuterUV.yMin);
		Vector2 uv1 = new Vector2(mOuterUV.xMax, mOuterUV.yMax);
		float vSize = uv1.y - uv0.y;

		Color32 col = drawingColor;

		//int startVertex = verts.size;

		Vector3 prevRight = Vector3.zero;
		Vector3 prevLeft = Vector3.zero;
		float totalLength = 0;
		_tempLengthes.Clear();
		_tempLengthes.Add(0);

		for(int i=0; i<_points.Length; i++)
		{
			Vector3 diff = (i==0) ? (_points[i+1]-_points[i]) : (_points[i] - _points[i-1]);
			Vector3 dir = diff.normalized;
			
			Vector3 rightVec = Vector3.Cross(dir, Vector3.forward) * _width;

			Vector3 right = _points[i] + rightVec;
			Vector3 left = _points[i] - rightVec;

			

			if (i > 0)
			{
				verts.Add(prevRight);
				verts.Add(prevLeft);
				verts.Add(left);
				verts.Add(right);

				cols.Add(col);
				cols.Add(col);
				cols.Add(col);
				cols.Add(col);
				
				totalLength += diff.magnitude;
				_tempLengthes.Add(totalLength);
			}
			
			prevRight = right;
			prevLeft = left;
		}

		float prevV = 0;
		for (int i = 0; i < _points.Length; i++)
		{
			float v = uv0.y + vSize * _tempLengthes[i] / totalLength;
			if (i > 0)
			{
				if (_texcoordHorz)
				{
					uvs.Add(new Vector2(prevV, uv0.x));
					uvs.Add(new Vector2(prevV, uv1.x));
					uvs.Add(new Vector2(v, uv1.x));
					uvs.Add(new Vector2(v, uv0.x));
				}
				else
				{
					uvs.Add(new Vector2(uv1.x, prevV));
					uvs.Add(new Vector2(uv0.x, prevV));
					uvs.Add(new Vector2(uv0.x, v));
					uvs.Add(new Vector2(uv1.x, v));
				}
			}
			prevV = v;
		}

	}


		//Vector3 halfSize = new Vector3( (v.z - v.x) * 0.5f, (v.w - v.y) * 0.5f, 0);
		//Vector3 center = new Vector3(v.x, v.y, 0) + halfSize;

		//Vector2 halfUV = new Vector2((uvRc.xMax - uvRc.xMin) * 0.5f, (uvRc.yMax - uvRc.yMin)* 0.5f);
		//Vector2 centerUV = new Vector2(uvRc.xMin, uvRc.yMin) +  halfUV;
		
		//Vector3 prevPos = center + new Vector3(0, halfSize.y, 0);
		//Vector2 prevUV = centerUV + new Vector2(0, halfUV.y);

		///* Vertex 순서
		// *1(v.x, v.w)--2(v.z, v.w)
		// * |                /
		// * |             /
		// * |         /  
		// * |     /      
		// *0,3(v.x, v.y)
		//*/

		//int division = Mathf.Min(64, _division8x * 8);

		//for (int i = 1; i <= division; i++)
		//{
		//	float theta = Mathf.PI * 2 * i / division;
		//	float sinVal = Mathf.Sin(theta);
		//	float cosVal = Mathf.Cos(theta);
		//	Vector3 pos = new Vector3(center.x + halfSize.x * sinVal, center.y + halfSize.y * cosVal);
		//	verts.Add(center);
		//	verts.Add(prevPos);
		//	verts.Add(pos);
		//	verts.Add(pos);

		//	Vector2 uv = new Vector2(centerUV.x + halfUV.x * sinVal, centerUV.y + halfUV.y * cosVal);
		//	uvs.Add(centerUV);
		//	uvs.Add(prevUV);
		//	uvs.Add(uv);
		//	uvs.Add(uv);

		//	cols.Add(col);
		//	cols.Add(col);
		//	cols.Add(col);
		//	cols.Add(col);

		//	prevPos = pos;
		//	prevUV = uv;
		//}
	


}
