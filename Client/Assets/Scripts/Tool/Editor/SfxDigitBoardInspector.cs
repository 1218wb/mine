using UnityEditor;
using UnityEngine;
using System.Collections;
using System.Collections.Generic;

[CustomEditor(typeof(SfxDigitBoard))]
public class SfxDigitBoardInspector : UIWidgetInspector
{
	SfxDigitBoard m_target;

	override protected bool ShouldDrawProperties()
	{
		EditorGUIUtility.labelWidth = 100;
		EditorGUIUtility.fieldWidth = 100;
		//EditorGUIUtility.LookLikeControls(130f);

		m_target = target as SfxDigitBoard;

		if (!m_target)
			return false;

		//GUILayout.BeginVertical();

		ComponentSelector.Draw<UIAtlas>(m_target.atlas, OnSelectAtlas, true);
		if (m_target.atlas != null)
		{
			//string spriteName = UISpriteInspector.SpriteField(m_target.atlas, m_target.spriteName);

			//if (m_target.spriteName != spriteName)
			//{
			//    NGUIEditorTools.RegisterUndo("Sprite Change", m_target);
			//    m_target.spriteName = spriteName;
			//    m_target.MakePixelPerfect();
			//    FrUtil.SetDirty(m_target.gameObject);
			//}
			string prefix = EditorGUILayout.TextField("DigitSpriteNamePrefix", m_target.digitSpriteNamePrefix);
			if (prefix != m_target.digitSpriteNamePrefix)
			{
				m_target.digitSpriteNamePrefix = prefix;
				FrUtil.SetDirty(m_target);
			}

			string caption = SpriteField("CaptionSpriteName", m_target.atlas, m_target.captionSpriteName);
			if (caption != m_target.captionSpriteName)
			{
				m_target.captionSpriteName = caption;//=="None" ? "" : "caption";
				FrUtil.SetDirty(m_target);
			}

			int newNum = EditorGUILayout.IntField("Number", (int)m_target.number);
			if (newNum != m_target.number)
			{
				m_target.number = newNum;
				FrUtil.SetDirty(m_target);
			}

			bool windingMode = EditorGUILayout.Toggle("WindingMode", m_target.windingMode);
			if (windingMode != m_target.windingMode)
			{
				m_target.windingMode = windingMode;
				FrUtil.SetDirty(m_target);
			}

			bool startFromZero = EditorGUILayout.Toggle("StartFromZero", m_target.startFromZero);
			if (startFromZero != m_target.startFromZero)
			{
				m_target.startFromZero = startFromZero;
				FrUtil.SetDirty(m_target);
			}

			float windingTimeout = EditorGUILayout.FloatField("WindingSpeed", m_target.windingSpeed);
			if (windingTimeout != m_target.windingSpeed)
			{
				m_target.windingSpeed = windingTimeout;
				FrUtil.SetDirty(m_target);
			}

			float delay = EditorGUILayout.FloatField("WindingDelayTime", m_target.windingDelayTime);
			if (delay != m_target.windingDelayTime)
			{
				m_target.windingDelayTime = delay;
				FrUtil.SetDirty(m_target);
			}

			float gap = EditorGUILayout.FloatField("Gap", m_target.gap);
			if (gap != m_target.gap)
			{
				m_target.gap = gap;
				FrUtil.SetDirty(m_target);
			}

			AudioClip clip = (AudioClip)EditorGUILayout.ObjectField("WindingSound", m_target.windingAudioClip, typeof(AudioClip), false);
			if (clip != m_target.windingAudioClip)
			{
				m_target.windingAudioClip = clip;
				FrUtil.SetDirty(m_target);
			}


		}

		//GUILayout.EndVertical();

		return true;
	}

	static string SpriteField(string title, UIAtlas atlas, string name, params GUILayoutOption[] options)
	{
		BetterList<string> sprites = atlas.GetListOfSprites();
		sprites.Insert(0, "None");

		if (sprites != null && sprites.size > 0)
			return NGUIEditorTools.DrawList(title, sprites.ToArray(), name, options);
		else
			return null;
	}

	void OnSelectAtlas(Object obj)
	{
		if (m_target != null)
		{
			NGUIEditorTools.RegisterUndo("Atlas Selection", m_target);
			bool resize = (m_target.atlas == null);
			m_target.atlas = obj as UIAtlas;
			if (resize) m_target.MakePixelPerfect();
			FrUtil.SetDirty(m_target.gameObject);
		}
	}
}