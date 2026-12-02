using UnityEngine;
using System.Collections;
using System.Collections.Generic;
using System;

public class MathUtil
{
	static Vector3[] headingToVectorTable = new Vector3[1025];

	public const float HALF_PI = Mathf.PI * 0.5f;
	public const float TWO_PI = Mathf.PI * 2f;

	static MathUtil()
	{
		for (int a = 0; a <= 1024; ++a)
		{
			float ang = a * 2 * Mathf.PI / 1024;
			Vector3 v;
			v.x = Mathf.Sin(ang);
			v.y = 0;
			v.z = Mathf.Cos(ang);
			headingToVectorTable[a] = v;
			headingToVectorTable[a].Normalize();
		}
	}

	static public float GetHeading360FromVector(Vector3 v)
	{
		return GetHeading360FromXZ(v.x, v.z);
	}

	static public float GetHeadingFromVector(Vector3 v)
	{
		return GetHeadingFromXZ(v.x, v.z);
	}

	static public float GetHeading360FromXZ(float dx, float dz)
	{
		return Mathf.Rad2Deg * GetHeadingFromXZ(dx, dz);
	}

	static public float GetHeadingFromXZ(float dx, float dz)
	{
		float h;

		if (dz != 0)
		{
			float d = dx / dz;
			if (d > 1)
			{
				h = HALF_PI - d / (d * d + 0.28f);
			}
			else if (d < -1)
			{
				h = -HALF_PI - d / (d * d + 0.28f);
			}
			else
			{
				h = d / (1f + 0.28f * d * d);
			}
			if (dz < 0)
			{
				if (dx > 0)
					h += Mathf.PI;
				else
					h -= Mathf.PI;
			}

		}
		else
		{
			if (dx > 0)
				h = HALF_PI;
			else
				h = -HALF_PI;
		}
		return h;
	}

	// from과 to의 차이를 -PI~+PI로 modulation하여 리턴한다.
	static public float GetAngleDiffInRadian(float from, float to)
	{
		float diff = (to-from) % TWO_PI;
		if(diff < -Mathf.PI)
			diff += TWO_PI;
		if(diff > Mathf.PI)
			diff -= TWO_PI;
		return diff;
	}

	// from과 to의 차이를 -180~+180로 modulation하여 리턴한다.
	static public float GetAngleDiffInDegree(float degreeFrom, float degreeTo)
	{
		float diff = (degreeTo - degreeFrom) % 360f;
		if (diff < -180f)
			diff += 360f;
		if (diff > 180f)
			diff -= 360f;
		return diff;
	}

	// 0~2PI로 modulation된 radian을 얻는다
	public static float NormalizeHeadingInRadian(float rad)
	{
		rad = rad % TWO_PI;
		if(rad < 0)
			rad=TWO_PI + rad;
		return rad;
	}

	// 0 ~ 360도로 modulation시킨다.
	public static float NormalizeHeadingInDegree(float degree)
	{
		degree = degree % 360f;
		if (degree < 0)
			degree = 360f + degree;
		return degree;
	}

	public static float ModulateDegree360(float degree)
	{
		degree = degree % 360f;
		if (degree < 0)
			degree = 360f + degree;
		return degree;
	}

	 public static bool IntersectRayWithSphere(Ray ray, Vector3 center, float radius, out float dist)
	{
		Vector3 dst = ray.origin - center;
		float B = Vector3.Dot(dst, ray.direction);
		float C = Vector3.Dot(dst, dst) - radius * radius;
		float D = B * B - C;
		if (D > 0)
		{ //구가 ray를 완전히 포함한다.
			dist = -B - Mathf.Sqrt(D);
			return true;
		}
		dist = float.MaxValue;
		return false;
	}

	 public static bool IntersectLineCircleXZ(Vector3 center, float radius, Vector3 lineFrom, Vector3 lineTo)
	 {
		 return IntersectLineCircle(new Vector2(center.x,center.z), radius,new Vector2(lineFrom.x, lineFrom.z), new Vector2(lineTo.x, lineTo.z));
	 }
	 public static bool IntersectLineCircle(Vector2 center, float radius, Vector2 lineFrom, Vector2 lineTo)
	 {
		 float h2;
		 Vector2 ac = center - lineFrom;
		 Vector2 ab = lineTo - lineFrom;
		 float ab2 = Vector2.Dot(ab, ab);
		 float acab = Vector2.Dot(ac, ab);
		 float t = acab / ab2;

		 if (t < 0)
			 t = 0;
		 else if (t > 1)
			 t = 1;

		 Vector2 h = ((ab * t) + lineFrom) - center;
		 h2 = Vector2.Dot(h, h);

		 return (h2 <= (radius * radius));
	 }

	 public static Vector3 RotateVectorXZ(Vector3 v, float radian)
	 {
		 float x = v.x * Mathf.Cos(radian) - v.z * Mathf.Sin(radian);
		 float z = v.x * Mathf.Sin(radian) + v.z * Mathf.Cos(radian);
		 return new Vector3(x, v.y, z);
	 }

	 public static Vector3 GetHeadingVector(float rad)
	 {
		 rad = NormalizeHeadingInRadian(rad);

		 return headingToVectorTable[(int)(rad / TWO_PI * 1024)];
	 }

	 public static bool IsEqualXZ(Vector3 a, Vector3 b)
	 {
		 if (a.x == b.x && a.z == b.z)
			 return true;
		 return false;
	 }

	public static Vector2 ToVec2(Vector3 v)
	{
		return new Vector2(v.x, v.z);
	}

	public static Vector2 GetDiffXZ(Vector3 to, Vector3 from)
	{
		return new Vector3(to.x - from.x, 0, to.z - from.z);
	}


	public static Vector3 ExtractTranslationFromMatrix(ref Matrix4x4 matrix)
	{
		Vector3 translate;
		translate.x = matrix.m03;
		translate.y = matrix.m13;
		translate.z = matrix.m23;
		return translate;
	}

	public static Quaternion ExtractRotationFromMatrix(ref Matrix4x4 matrix)
	{
		Vector3 forward;
		forward.x = matrix.m02;
		forward.y = matrix.m12;
		forward.z = matrix.m22;

		Vector3 upwards;
		upwards.x = matrix.m01;
		upwards.y = matrix.m11;
		upwards.z = matrix.m21;

		return Quaternion.LookRotation(forward, upwards);
	}
	public static Vector3 ExtractScaleFromMatrix(ref Matrix4x4 matrix)
	{
		Vector3 scale;
		scale.x = new Vector4(matrix.m00, matrix.m10, matrix.m20, matrix.m30).magnitude;
		scale.y = new Vector4(matrix.m01, matrix.m11, matrix.m21, matrix.m31).magnitude;
		scale.z = new Vector4(matrix.m02, matrix.m12, matrix.m22, matrix.m32).magnitude;
		return scale;
	}
	
	public static float GetSignedAngle(Vector3 a, Vector3 b)
	{
		float angle = Vector3.Angle(a, b);
		return angle * Mathf.Sign(Vector3.Cross(a, b).y);
	}
	public static float GetSignedAngle(Vector2 a, Vector2 b)
	{
		float angle = Vector2.Angle(a, b);
		return angle * Mathf.Sign(GetCrossProductScalar(a, b));
	}
	public static float GetCrossProductScalar(Vector2 a, Vector2 b)
	{
		return a.x * b.y - a.y * b.x;
	}

	public static bool InRange(float val, float from, float to)
	{
		return from <= val && val <= to;
	}

	public class Frustum2D
	{
		Vector3 _pos;
		Vector3 _look;
		Vector3 _right;
		float _near;
		float _far;
		float _rightFactor;
		public Frustum2D(Vector3 pos, Vector3 lookN, float near, float far, float fovDegree)
		{
			_pos = pos;
			_look = lookN;
			_look.y = 0;
			_look.Normalize();

			_right = Vector3.Cross(_look, Vector3.up);
			_rightFactor = Mathf.Tan( fovDegree * Mathf.Deg2Rad * 0.5f );
			_near = near;
			_far = far;
		}

		// horzRadius : frustum side와 계산될 radius
		// vertRadius : near, far와 계산될 radius
		public bool HitTest(Vector3 p, float horzRadius, float vertRadius)
		{
			Vector3 OP = p - _pos;

			float f = Vector3.Dot(OP, _look); // f: forward방향으로의 거리

			if (f < _near - vertRadius || _far + vertRadius < f) return false;

			float r = Vector3.Dot(OP, _right);

			float rLimit = _rightFactor * f + horzRadius;
			if (r < -rLimit || rLimit < r) return false;
			
			return true;
		}
	}

	public class Frustum3D
	{
		Vector3 _pos;
		Vector3 _look;
		Vector3 _right;
		Vector3 _up;
		float _near;
		float _far;
		float _rightFactor;
		float _upFactor;
		public Frustum3D(Vector3 pos, Vector3 look, Vector3 right, Vector3 up, float near, float far, float fovDegree, float camAspect)
		{
			_pos = pos;
			_look = look;
			_up = up;
			_right = right;
			
			_upFactor = Mathf.Tan(fovDegree * Mathf.Deg2Rad * 0.5f);
			_rightFactor = _upFactor * camAspect;
			
			_near = near;
			_far = far;
		}

		// sphere와의 충돌 테스트
		public bool HitTest(Vector3 p, float radius, bool includeNearFarTest = true, bool encloseMode = false)
		{
			if (encloseMode)
				radius = -radius * 2;

			Vector3 OP = p - _pos;

			float f = Vector3.Dot(OP, _look); // f: forward방향으로의 거리

			if (includeNearFarTest && (f < _near - radius || _far + radius < f)) return false;

			float r = Vector3.Dot(OP, _right);
			float rLimit = _rightFactor * f + radius;
			if (r < -rLimit || rLimit < r) return false;

			float u = Vector3.Dot(OP, _up);
			float uLimit = _upFactor * f + radius;
			if (u < -uLimit || uLimit < u) return false;

			return true;
		}

		// 구를 플러스텀에 포함하면서 최대한 근접시키기 위한 zOffset값. 즉 카메라가 물러나거나 다가가야 하는 거리. 
		public float CalcZoomOutAmountForPullshot(Vector3 p, float radius)
		{
			Vector3 OP = p - _pos;

			float f = Vector3.Dot(OP, _look); // f: forward방향으로의 거리
			
			float r = Vector3.Dot(OP, _right);
			float rLimit = _rightFactor * f;

			// 벗어나는가
			float rDelta = r < 0 ? (-r - rLimit) : (r - rLimit);
			
			float fullMax = float.MinValue;
			//if (rDelta + radius > 0) // 이 조건문의 주석을 풀면, 구를 포함하지 못해 물러나야 하는 거리만 계산함.
			{
				fullMax = rDelta / _rightFactor + radius * 2.5641f; // 2.5641은 1 / sin(40~50) 을 근사한 것.
			}
			
			float u = Vector3.Dot(OP, _up);
			float uLimit = _upFactor * f;

			// 벗어나는가
			float uDelta = u < 0 ? (-u - uLimit) : (u - uLimit);
			
			//if (uDelta + radius > 0) // 이 조건문의 주석을 풀면, 구를 포함하지 못해 물러나야 하는 거리만 계산함.
			{
				float full = uDelta / _upFactor + radius * 2.5641f; // 2.5641은 1 / sin(40~50) 을 근사한 것.
				if (full > fullMax)
					fullMax = full;
			}
			
			return fullMax;
		}
	}

	public static long Clamp(long val, long min, long max)
	{
		if (val < min)
			return min;
		if (val > max)
			return max;
		return val;
	}

	public static bool IsEqualPosition(Vector3 a, Vector3 b, float epsilon = 0.01f)
	{
		return Mathf.Abs(a.x - b.x) < epsilon && Mathf.Abs(a.y - b.y) < epsilon && Mathf.Abs(a.z - b.z) < epsilon;
	}

}
