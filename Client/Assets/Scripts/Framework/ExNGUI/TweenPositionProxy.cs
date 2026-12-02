using UnityEngine;

/// <summary>
/// TweenScale 대리자. 
/// 다른 곳에 존재하는 Tween을 끌어다 씀으로써 여러 오브젝트가 동기화된 Tween움직임을 보일 수 있게 함이 목적이다.
/// LocalPositon만 지원
/// </summary>
[AddComponentMenu("NGUI/Tween/Tween Position Proxy")]
public class TweenPositionProxy : MonoBehaviour
{
	public TweenPosition _tweenPosition;

	Transform mTrans;

	public Transform cachedTransform { get { if (mTrans == null) mTrans = transform; return mTrans; } }

	void Update()
	{
		if (_tweenPosition != null && !_tweenPosition.worldSpace)
		{
			if (_tweenPosition.onlyXPos || _tweenPosition.onlyYPos)
			{
				Vector3 val = cachedTransform.localPosition;
				if (_tweenPosition.onlyXPos)
					val.x = _tweenPosition.value.x;
				if (_tweenPosition.onlyYPos)
					val.y = _tweenPosition.value.y;
				cachedTransform.localPosition = val;
			}
			else
			{
				cachedTransform.localPosition = _tweenPosition.value;
			}
		}
	}

#if UNITY_EDITOR
	/// <summary>
	/// NestedPrefab 교체작업시 호출된다.
	/// </summary>
	public void OnNestedPrefabPreserveValues(TweenPositionProxy old)
	{
		if (_tweenPosition == null)
			_tweenPosition = old._tweenPosition;

		
	}
#endif

}
