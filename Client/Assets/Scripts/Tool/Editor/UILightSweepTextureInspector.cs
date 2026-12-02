using UnityEngine;
using UnityEditor;
using System.Collections.Generic;

/// <summary>
/// UILightSweepEffect inspector.
/// </summary>
[CanEditMultipleObjects]
[CustomEditor(typeof(UILightSweepTexture), true)]
public class UILightSweepTextureInspector : UITextureInspector
{
	UILightSweepTexture mSweep;

	protected override void OnEnable()
	{
		base.OnEnable();
		mSweep = target as UILightSweepTexture;
	}

	protected override bool ShouldDrawProperties()
	{
		var oldLabelWidth = EditorGUIUtility.labelWidth;
		EditorGUIUtility.labelWidth = 150;
		if (mWidget.mainTexture != null)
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

			float uvSweep = EditorGUILayout.FloatField("LightUVPosA(위치확인용)", mSweep.uvSweep);
			if (uvSweep != mSweep.uvSweep)
			{
				mSweep.uvSweep = uvSweep;
				mSweep.MarkAsChanged();
			}
			float uvSweep2 = EditorGUILayout.FloatField("LightUVPosB(위치확인용)", mSweep.uvSweep2);
			if (uvSweep2 != mSweep.uvSweep2)
			{
				mSweep.uvSweep2 = uvSweep2;
				mSweep.MarkAsChanged();
			}

			float texScale = 1f / mSweep.lightUvScale;
			float texScale2 = Mathf.Clamp(EditorGUILayout.FloatField("LightTex Scale", texScale), 0.01f, 100);
			if (texScale != texScale2)
			{
				mSweep.lightUvScale = 1 / texScale2;
				mSweep.MarkAsChanged();
			}
			//float lightScale2 = EditorGUILayout.FloatField("LightB Scale", mSweep.lightScale2);
			//if (lightScale2 != mSweep.lightScale2)
			//{
			//	mSweep.lightScale2 = lightScale2;
			//	mSweep.MarkAsChanged();
			//}

		}

		EditorGUIUtility.labelWidth = oldLabelWidth;
		GUILayout.Space(5);
		//EditorGUILayout.HelpBox("'Texture'는 Mask텍스쳐를 지정하세요.\r\n'Material'은 LightSweep용으로 작성된 Material을 지정해주세요.", MessageType.Info);
		//if (NGUIEditorTools.DrawHeader("Texture"))
		{
			NGUIEditorTools.BeginContents();
			//base.ShouldDrawProperties();
			DrawTextureProperties();
			NGUIEditorTools.EndContents();
		}
		return true;
	}

	bool DrawTextureProperties()
	{
		if (target == null) return false;
		SerializedProperty sp = NGUIEditorTools.DrawProperty("MaskTexture", serializedObject, "mTexture");
		NGUIEditorTools.DrawProperty("L.S. Material", serializedObject, "mMat");
		
		if (sp != null) NGUISettings.texture = sp.objectReferenceValue as Texture;

		if (mSweep != null && (mSweep.material == null || serializedObject.isEditingMultipleObjects))
		{
			NGUIEditorTools.DrawProperty("Shader", serializedObject, "mShader");
		}

		EditorGUI.BeginDisabledGroup(mSweep == null || mSweep.mainTexture == null || serializedObject.isEditingMultipleObjects);

		NGUIEditorTools.DrawRectProperty("UV Rect", serializedObject, "mRect");

		sp = serializedObject.FindProperty("mFixedAspect");
		bool before = sp.boolValue;
		NGUIEditorTools.DrawProperty("Fixed Aspect", sp);
		if (sp.boolValue != before) (target as UIWidget).drawRegion = new Vector4(0f, 0f, 1f, 1f);

		if (sp.boolValue)
		{
			EditorGUILayout.HelpBox("Note that Fixed Aspect mode is not compatible with Draw Region modifications done by sliders and progress bars.", MessageType.Info);
		}

		EditorGUI.EndDisabledGroup();
		return true;
	}

}

