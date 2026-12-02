using UnityEngine;
using System.Collections;
using System.Collections.Generic;

/// <summary>
/// Line Draw용 UITexture
/// </summary>
[ExecuteInEditMode]
[AddComponentMenu("FR NGUI/LineTexture")]
public class UILineTexture : UITexture
{
	//public int _subdivision = 5;
	public float _width = 10;
	public float _wrapSize = 0;
	public bool _texcoordHorz = false;
	public float _speed = 0;
	public Vector3[] _points;

	float _animOffset = 0;
	protected override void OnUpdate()
	{
		base.OnUpdate();

		if (_speed != 0)
		{
			MarkAsChanged();
		}
	}

	static List<float> _tempLengthes = new List<float>();
	public override void OnFill(List<Vector3> verts, List<Vector2> uvs, List<Color> cols)
	{
		if (_points == null)
			return;
		if (_points.Length < 2)
			return;
		//Texture tex = mainTexture;

		Color colF = drawingColor;
		//Color32 col = atlas.premultipliedAlpha ? NGUITools.ApplyPMA(colF) : colF;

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

				cols.Add(colF);
				cols.Add(colF);
				cols.Add(colF);
				cols.Add(colF);
				
				totalLength += diff.magnitude;
				_tempLengthes.Add(totalLength);
			}
			
			prevRight = right;
			prevLeft = left;
		}

		_animOffset += -Time.deltaTime * _speed;
		if (_animOffset > _wrapSize)
			_animOffset = _animOffset % _wrapSize;
		else if(_animOffset < -_wrapSize)
			_animOffset = _animOffset % _wrapSize;

		float prevV = _animOffset;
		for (int i = 0; i < _points.Length; i++)
		{
			float v = 0;
			if (_wrapSize == 0)
				v = _tempLengthes[i] / totalLength;
			else
				v = _tempLengthes[i] / _wrapSize;
			v += _animOffset;

			if (i > 0)
			{
				if (_texcoordHorz)
				{
					uvs.Add(new Vector2(prevV, 0));
					uvs.Add(new Vector2(prevV, 1));
					uvs.Add(new Vector2(v, 1));
					uvs.Add(new Vector2(v, 0));
				}
				else
				{
					uvs.Add(new Vector2(1, prevV));
					uvs.Add(new Vector2(0, prevV));
					uvs.Add(new Vector2(0, v));
					uvs.Add(new Vector2(1, v));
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
