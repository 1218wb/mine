using UnityEngine;
using System.Collections;

/// <summary>
/// TweenAlpha 대리자. 
/// 다른 곳에 존재하는 Tween을 끌어다 씀으로써 여러 오브젝트가 동기화된 Tween움직임을 보일 수 있게 함이 목적이다.
/// </summary>
[AddComponentMenu("NGUI/Tween/Tween Alpha Proxy")]
public class TweenAlphaProxy : MonoBehaviour
{
	public TweenAlpha _tweenAlpha;

	bool mCached = false;
	UIRect mRect;
	Material mMat;
	SpriteRenderer mSr;

	void Cache ()
	{
		mCached = true;
		mRect = GetComponent<UIRect>();
		mSr = GetComponent<SpriteRenderer>();

		if (mRect == null && mSr == null)
		{
			Renderer ren = GetComponent<Renderer>();
			if (ren != null) mMat = ren.material;
			if (mMat == null) mRect = GetComponentInChildren<UIRect>();
		}
	}

	/// <summary>
	/// Tween's current value.
	/// </summary>

	public float value
	{
		get
		{
			if (!mCached) Cache();
			if (mRect != null) return mRect.alpha;
			if (mSr != null) return mSr.color.a;
			return mMat != null ? mMat.color.a : 1f;
		}
		set
		{
			if (!mCached) Cache();

			if (mRect != null)
			{
				mRect.alpha = value;
			}
			else if (mSr != null)
			{
				Color c = mSr.color;
				c.a = value;
				mSr.color = c;
			}
			else if (mMat != null)
			{
				Color c = mMat.color;
				c.a = value;
				mMat.color = c;
			}
		}
	}

	void Update()
	{
		if (_tweenAlpha != null)
			value = _tweenAlpha.value;
	}

#if UNITY_EDITOR
	/// <summary>
	/// NestedPrefab 교체작업시 호출된다.
	/// </summary>
	public void OnNestedPrefabPreserveValues(TweenAlphaProxy old)
	{
		if (_tweenAlpha == null)
			_tweenAlpha = old._tweenAlpha;
	}
#endif


}
