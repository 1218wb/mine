using UnityEngine;
using System.Collections.Generic;

/// <summary>
/// UVAnimTexture
/// </summary>

[ExecuteInEditMode]
[AddComponentMenu("NGUI/UI/UVAnimTexture")]
public class UIUVAnimTexture : UITexture
{
	//[SerializeField]
	//Rect m_uvRect = new Rect(0,0,1,1);
	[SerializeField]
	Vector2 m_uvSpeed = new Vector2(0, 0);

	Vector2 m_uvPos = new Vector2(0, 0);
	//bool m_needUpdate = false;

	//public Rect UvRect
	//{
	//	get
	//	{
	//		return m_uvRect;
	//	}
	//	set
	//	{
	//		m_uvRect = value;
	//		//m_needUpdate = true;
	//	}
	//}

	public Vector2 uvSpeed
	{
		get
		{
			return m_uvSpeed;
		}
		set
		{
			m_uvSpeed = value;
			MarkAsChanged();
			//m_needUpdate = true;
		}
	}

#if UNITY_EDITOR
	void UpdateInEditMode()
	{
		if (m_uvSpeed == Vector2.zero)
			return;
		m_uvPos.x += SfxManager.s_timeDeltaInEditMode * m_uvSpeed.x;
		m_uvPos.y += SfxManager.s_timeDeltaInEditMode * m_uvSpeed.y;
		MarkAsChanged();
	}
#endif

	protected override void OnUpdate()
	{
		if(m_uvSpeed==Vector2.zero)
			return;
		m_uvPos.x += Time.deltaTime * m_uvSpeed.x;
		m_uvPos.y += Time.deltaTime * m_uvSpeed.y;
		MarkAsChanged();
		return;
	}

	override public void OnFill(List<Vector3> verts, List<Vector2> uvs, List<Color> cols)
	{
		Color col = drawingColor;

		Vector4 v = drawingDimensions;

		verts.Add(new Vector3(v.x, v.y));
		verts.Add(new Vector3(v.x, v.w));
		verts.Add(new Vector3(v.z, v.w));
		verts.Add(new Vector3(v.z, v.y));

		Rect rc = uvRect;
		float xMin = rc.xMin + m_uvPos.x;
		float xMax = rc.xMax + m_uvPos.x;
		float yMin = rc.yMin + m_uvPos.y;
		float yMax = rc.yMax + m_uvPos.y;

		uvs.Add(new Vector2(xMax, yMax));
		uvs.Add(new Vector2(xMax, yMin));
		uvs.Add(new Vector2(xMin, yMin));
		uvs.Add(new Vector2(xMin, yMax));

		cols.Add(col);
		cols.Add(col);
		cols.Add(col);
		cols.Add(col);
	}
}