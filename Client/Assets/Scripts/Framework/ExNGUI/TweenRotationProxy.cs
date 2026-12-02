using UnityEngine;

/// <summary>
/// TweenScale 대리자. 
/// 다른 곳에 존재하는 Tween을 끌어다 씀으로써 여러 오브젝트가 동기화된 Tween움직임을 보일 수 있게 함이 목적이다.
/// </summary>
[AddComponentMenu("NGUI/Tween/Tween Rotation Proxy")]
public class TweenRotationProxy : MonoBehaviour
{
	public TweenRotation _tweenRotation;

	Transform mTrans;

	public Transform cachedTransform { get { if (mTrans == null) mTrans = transform; return mTrans; } }

	public Quaternion value { get { return cachedTransform.localRotation; } set { cachedTransform.localRotation = value; } }

	void Update()
	{
		if (_tweenRotation != null)
			value = _tweenRotation.value;
	}


#if UNITY_EDITOR
	/// <summary>
	/// NestedPrefab 교체작업시 호출된다.
	/// </summary>
	public void OnNestedPrefabPreserveValues(TweenRotationProxy old)
	{
		if (_tweenRotation == null)
			_tweenRotation = old._tweenRotation;
	}
#endif
}
