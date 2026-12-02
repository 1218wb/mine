using UnityEngine;

/// <summary>
/// UILightSweepTexture의 UV를 Tween시킴.
/// </summary>
[AddComponentMenu("NGUI/Tween/Light Sweep Texture UV Tween")]
public class UILightSweepTextureUVTween : UITweener
{
	public float from = 1;
	public float to = -1;
	public float secondChannelDelayTime = 0.2f;

	[HideInInspector]
	public bool worldSpace = false;

	UILightSweepTexture mEffect;

	// 두번째 빛채널(G)용.
	float mFactor2 = 0f;

	/// <summary>
	/// Tween's current value.
	/// </summary>
	public float value
	{
		get
		{
			return mEffect==null ? 0 : mEffect.uvSweep;
		}
		set
		{
			if(mEffect!= null) mEffect.uvSweep = value;
		}
	}

	// 두번째 빛채널(G)용.
	public float value2
	{
		get
		{
			return mEffect == null ? 0 : mEffect.uvSweep2;
		}
		set
		{
			if (mEffect != null) mEffect.uvSweep2 = value;
		}
	}

	void Awake () { mEffect = GetComponent<UILightSweepTexture>(); }

	/// <summary>
	/// Tween the value.
	/// </summary>

	protected override void OnUpdate (float factor, bool isFinished)
	{
		// 사용하지 않음. Sample()을 override하여 직접 구현해야 했으므로.
		//value = from * (1f - factor) + to * factor; 
	}

	/// <summary>
	/// Start the tweening operation.
	/// </summary>

	static public UILightSweepTextureUVTween Begin (GameObject go, float duration, float pos)
	{
		UILightSweepTextureUVTween comp = UITweener.Begin<UILightSweepTextureUVTween>(go, duration);
		comp.from = comp.value;
		comp.to = pos;

		if (duration <= 0f)
		{
			comp.Sample(1f, true);
			comp.enabled = false;
		}
		return comp;
	}

	[ContextMenu("Set 'From' to current value")]
	public override void SetStartToCurrentValue () { from = value; }

	[ContextMenu("Set 'To' to current value")]
	public override void SetEndToCurrentValue () { to = value; }

	[ContextMenu("Assume value of 'From'")]
	void SetCurrentValueToStart () { value = from; }

	[ContextMenu("Assume value of 'To'")]
	void SetCurrentValueToEnd () { value = to; }


	protected override void DoUpdate()
	{
		float delta = ignoreTimeScale && !useFixedUpdate ? Time.unscaledDeltaTime : Time.deltaTime;
		float time = ignoreTimeScale && !useFixedUpdate ? Time.unscaledTime : Time.time;

		if (!mStarted)
		{
			delta = 0;
			mStarted = true;
			mStartTime = time + delay;
		}

		if (time < mStartTime) return;

		mFactor += (duration == 0f) ? 1f : amountPerDelta * delta * timeScale;
		mFactor2 = (duration == 0f) ? 1f : (mFactor - amountPerDelta * secondChannelDelayTime);

		// loop

		if (mFactor > 1f && mFactor2 > 1f)
		{
			mStarted = false;
			mFactor = mFactor2 = 0;
		}

		Sample(mFactor, false);
	}


	public override void Sample(float factor, bool isFinished)
	{
		float lerpF = mySample(mFactor);
		float lerpF2 = mySample(mFactor2);
		
		value = from * (1f - lerpF) + to * lerpF;
		value2 = from * (1f - lerpF2) + to * lerpF2;
	}

	float mySample(float factor)
	{
		// Calculate the sampling value
		float val = Mathf.Clamp01(factor);

		if (method == Method.EaseIn)
		{
			val = 1f - Mathf.Sin(0.5f * Mathf.PI * (1f - val));
			if (steeperCurves) val *= val;
		}
		else if (method == Method.EaseOut)
		{
			val = Mathf.Sin(0.5f * Mathf.PI * val);

			if (steeperCurves)
			{
				val = 1f - val;
				val = 1f - val * val;
			}
		}
		else if (method == Method.EaseInOut)
		{
			const float pi2 = Mathf.PI * 2f;
			val = val - Mathf.Sin(val * pi2) / pi2;

			if (steeperCurves)
			{
				val = val * 2f - 1f;
				float sign = Mathf.Sign(val);
				val = 1f - Mathf.Abs(val);
				val = 1f - val * val;
				val = sign * val * 0.5f + 0.5f;
			}
		}
		else if (method == Method.BounceIn)
		{
			val = BounceLogic(val);
		}
		else if (method == Method.BounceOut)
		{
			val = 1f - BounceLogic(1f - val);
		}

		// Call the virtual update
		//OnUpdate((animationCurve != null) ? animationCurve.Evaluate(val) : val, isFinished);

		return (animationCurve != null) ? animationCurve.Evaluate(val) : val;


	}
}
