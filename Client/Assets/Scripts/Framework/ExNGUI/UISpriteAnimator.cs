using UnityEngine;
using System;
using System.Collections.Generic;

[ExecuteInEditMode]
[RequireComponent(typeof(UISprite))]
[AddComponentMenu("NGUI/UI/Sprite Animator")]
public class UISpriteAnimator : MonoBehaviour
{
	[SerializeField]
	float m_FPS = 30;

	[SerializeField]
	string m_prefix = string.Empty;

	UISprite m_sprite = null;
	List<UISpriteData> m_atlasSprites = new List<UISpriteData>();

	float m_delta = 0f; // deltaTime
	int m_spriteIndex = 0;
	//List<string> m_spriteNames = new List<string>();

	/// <summary>
	/// Animation framerate.
	/// </summary>
	public float framesPerSecond { get { return m_FPS; } set { m_FPS = value; } }

	/// <summary>
	/// Set the name prefix used to filter sprites from the atlas.
	/// </summary>
	public string namePrefix { get { return m_prefix; } set { if (m_prefix != value) { m_prefix = value; RebuildSpriteList(); } } }

	/// <summary>
	/// Rebuild the sprite list first thing.
	/// </summary>
	void Start() { RebuildSpriteList(); }

	/// <summary>
	/// call in editor mode.
	/// </summary>
#if UNITY_EDITOR
	void UpdateInEditMode()
	{
		if (m_atlasSprites.Count > 1 && !Application.isPlaying)
			InternalUpdate(SfxManager.s_timeDeltaInEditMode);
	}
#endif

	/// <summary>
	/// Advance the sprite animation process.
	/// </summary>
	void Update()
	{
		if(Application.isPlaying)
			InternalUpdate(Time.deltaTime);
	}

	void InternalUpdate(float deltaTime)
	{
		if (m_sprite == null)
			m_sprite = GetComponent<UISprite>();

		if (m_atlasSprites.Count > 1)
		{
			m_delta += deltaTime;

			float rate = m_FPS > 0f ? 1f / m_FPS : 0f;

			if (rate < m_delta)
			{
				m_delta = (rate > 0f) ? m_delta - rate : 0f;
				if (++m_spriteIndex >= m_atlasSprites.Count)
					m_spriteIndex = 0;

				m_sprite.spriteName = m_atlasSprites[m_spriteIndex].name;
			}
		}
	}

	/// <summary>
	/// Rebuild the sprite list after changing the sprite name.
	/// </summary>
	void RebuildSpriteList()
	{
		if (m_sprite == null)
			m_sprite = GetComponent<UISprite>();
		m_atlasSprites.Clear();

		if (m_sprite == null || m_sprite.atlas == null)
			return;

		List<UISpriteData> atlasSprites = m_sprite.atlas.spriteList;

		for (int i = 0, imax = atlasSprites.Count; i < imax; ++i)
		{
			UISpriteData sprite = atlasSprites[i];

			if (string.IsNullOrEmpty(m_prefix) || sprite.name.StartsWith(m_prefix))
			{
				m_atlasSprites.Add(sprite);
			}
		}
		m_atlasSprites.Sort(SpriteNameComparison);
	}

	Comparison<UISpriteData> SpriteNameComparison = delegate(UISpriteData a, UISpriteData b)
	{
	    if (a == null)
	    {
	        if (b == null) return 0;
	        else return -1;
	    }
	    else
	    {
	        if (b == null) return 1;
	        return String.Compare(a.name, b.name);
	    }
	};
}