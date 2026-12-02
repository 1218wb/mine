using UnityEngine;
using System.Collections;

/// <summary>
/// 'AnimationCurve' 에셋의 컨텍스트입니다.
/// </summary>
public class AnimationCurveAsset : ScriptableObject
{
	public AnimationCurve curve;

	public AnimationCurveAsset()
	{
		curve = new AnimationCurve();
		curve.AddKey(0f, 0f);
		curve.AddKey(1f, 0f);
	}
}
