using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// 수평 스큐 기능을 가진 UISprite
/// </summary>

[ExecuteInEditMode]
[AddComponentMenu("NGUI/UI/NGUI Sprite Skew")]
public class UISpriteSkew : UISprite
{
	[HideInInspector]
	public float mHorzSkew;

	public override void OnFill (List<Vector3> verts, List<Vector2> uvs, List<Color> cols)
	{
		Texture tex = mainTexture;
		if (tex == null) return;

		if (mSprite == null) mSprite = atlas.GetSprite(spriteName);
		if (mSprite == null) return;

		Rect outer = new Rect(mSprite.x, mSprite.y, mSprite.width, mSprite.height);
		Rect inner = new Rect(mSprite.x + mSprite.borderLeft, mSprite.y + mSprite.borderTop,
			mSprite.width - mSprite.borderLeft - mSprite.borderRight,
			mSprite.height - mSprite.borderBottom - mSprite.borderTop);

		outer = NGUIMath.ConvertToTexCoords(outer, tex.width, tex.height);
		inner = NGUIMath.ConvertToTexCoords(inner, tex.width, tex.height);

		int offset = verts.Count;

		mOuterUV = outer;
		mInnerUV = inner;

		SkewFill(verts, uvs, cols);

		if (onPostFill != null)
			onPostFill(this, offset, verts, uvs, cols);
	}

	protected void SkewFill(List<Vector3> verts, List<Vector2> uvs, List<Color> cols)
	{
		Vector4 v = drawingDimensions;
		Vector4 u = new Vector4(mOuterUV.xMin, mOuterUV.yMin, mOuterUV.xMax, mOuterUV.yMax);

		Color gc = drawingColor;

		verts.Add(new Vector3(v.x, v.y));
		verts.Add(new Vector3(v.x, v.w));
		verts.Add(new Vector3(v.z+ mHorzSkew, v.w));
		verts.Add(new Vector3(v.z+ mHorzSkew, v.y));

		uvs.Add(new Vector2(u.x, u.y));
		uvs.Add(new Vector2(u.x, u.w));
		uvs.Add(new Vector2(u.z, u.w));
		uvs.Add(new Vector2(u.z, u.y));

		if (!mApplyGradient)
		{
			cols.Add(gc);
			cols.Add(gc);
			cols.Add(gc);
			cols.Add(gc);
		}
		else
		{
			AddVertexColor(cols, ref gc, 1, 1);
			AddVertexColor(cols, ref gc, 1, 2);
			AddVertexColor(cols, ref gc, 2, 2);
			AddVertexColor(cols, ref gc, 2, 1);
		}
	}

	void AddVertexColor(List<Color> cols, ref Color color, int x, int y)
	{
		if (y == 0 || y == 1)
		{
			cols.Add(color * mGradientBottom);
		}
		else if (y == 2 || y == 3)
		{
			cols.Add(color * mGradientTop);
		}
	}
}
