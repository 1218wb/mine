//----------------------------------------------
//            NGUI: Next-Gen UI kit
// Copyright © 2011-2012 Tasharen Entertainment
//----------------------------------------------

using UnityEngine;
using UnityEditor;
using System.Collections.Generic;

/// <summary>
/// UIUVAnimTexture inspector.
/// </summary>


[CanEditMultipleObjects]
#if UNITY_3_5
[CustomEditor(typeof(UITexture))]
#else
[CustomEditor(typeof(UIUVAnimTexture), true)]
#endif
public class UIUVAnimTextureInspector : UITextureInspector
{
	UIUVAnimTexture mUvAnimTex;

	protected override void OnEnable()
	{
		base.OnEnable();
		mUvAnimTex = target as UIUVAnimTexture;
	}

	protected override bool ShouldDrawProperties()
	{
		base.ShouldDrawProperties();

		if (mUvAnimTex.mainTexture != null)
		{
			//Rect rect = EditorGUILayout.RectField("UV Rectangle", mTex.uvRect);

			//if (rect != mTex.uvRect)
			//{
			//	NGUIEditorTools.RegisterUndo("UV Rectangle Change", mTex);
			//	mTex.uvRect = rect;
			//}

			//Rect uvRect = EditorGUILayout.RectField("UV Rect", mTex.UvRect);
			//if (uvRect != mTex.UvRect)
			//	mTex.UvRect = uvRect;

			Vector2 uvSpeed = EditorGUILayout.Vector2Field("UV Speed", mUvAnimTex.uvSpeed);
			if (uvSpeed != mUvAnimTex.uvSpeed)
				mUvAnimTex.uvSpeed = uvSpeed;

		}

		return true;// return (sp.objectReferenceValue != null);
	}

}


//[CustomEditor(typeof(UIUVAnimTexture))]
//public class UIUVAnimTextureInspector : UIWidgetInspector
//{
//	override protected bool ShouldDrawProperties()
//	{
//		Material mat = EditorGUILayout.ObjectField("Material", mWidget.material, typeof(Material), false) as Material;

//		if (mWidget.material != mat)
//		{
//			NGUIEditorTools.RegisterUndo("Material Selection", mWidget);
//			mWidget.material = mat;
//		}
//		if (mWidget.material == null)
//			return false;

//		UIUVAnimTexture uvAnim = mWidget.GetComponent<UIUVAnimTexture>();

//		Rect uvRect = EditorGUILayout.RectField("UV Rect", uvAnim.UvRect);
//		if (uvRect != uvAnim.UvRect)
//			uvAnim.UvRect = uvRect;

//		Vector2 uvSpeed = EditorGUILayout.Vector2Field("UV Speed", uvAnim.uvSpeed);
//		if (uvSpeed != uvAnim.uvSpeed)
//			uvAnim.uvSpeed = uvSpeed;

//		return true;
//	}

//	//override protected void OnDrawTexture()
//	//{
//	//    Texture2D tex = mWidget.mainTexture as Texture2D;

//	//    if (tex != null)
//	//    {
//	//        UIUVAnimTexture uvAnim = mWidget.GetComponent<UIUVAnimTexture>();
//	//        Rect uvRect = uvAnim.UvRect;

//	//        // Draw the atlas
//	//        EditorGUILayout.Separator();
//	//        NGUIEditorTools.DrawSprite(tex, uvRect, null);

//	//        // Sprite size label
//	//        Rect rect = GUILayoutUtility.GetRect(Screen.width, 18f);
//	//        EditorGUI.DropShadowLabel(rect, "Texture Size: " + tex.width + "x" + tex.height);
//	//    }
//	//}
//}