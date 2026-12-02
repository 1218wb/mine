using UnityEngine;
using System.Collections;

public static class AnimUtil
{
	//public static string GetCurrClipName(Animation anim)
	//{
	//	AnimationState state = GetFirstAnimState(anim);
	//	return state.clip.name;
	//}

	public static bool HasClip(Animation anim, string clipName)
	{
		AnimationState state = GetAnimClipAnimState(anim, clipName);
		return state == null ? false : true;
	}
	public static void SetPosition(Animation anim, float time)
	{
		AnimationState state = GetFirstAnimState(anim);
		state.time = time;
		anim.Sample();
	}
	public static void SetPosition(Animation anim, string clipName, float time)
	{
		AnimationState state = GetAnimClipAnimState(anim, clipName);
		if (state != null)
		{
			state.time = time;
			anim.Sample();
		}
	}
	public static float GetPosition(Animation anim)
	{
		AnimationState state = GetFirstAnimState(anim);
		return state.time;
	}
	public static float GetPosition(Animation anim, string clipName)
	{
		AnimationState state = GetAnimClipAnimState(anim, clipName);
		if (state == null)
			return 0;
		else
			return state.time;
	}
	public static float GetLength(Animation anim, string clipName)
	{
		AnimationState state = GetAnimClipAnimState(anim, clipName);
		if (state == null)
			return 0;
		else
			return state.clip.length;
	}

	public static void SetPosition01(Animation anim, float normalizedTime)
	{
		AnimationState state = GetFirstAnimState(anim);
		state.time = normalizedTime * state.length;
		//anim.Sample();
		state.speed = 0;
		
	}
	public static void SetPositionToBegin(Animation anim, bool stopAnim = true)
	{
		
		AnimationState state = GetFirstAnimState(anim);
		state.time = 0;

		bool isPlayingPrev = anim.isPlaying;
		if (!anim.isPlaying)
			anim.Play();
		
		anim.Sample();
		
		if (!isPlayingPrev || stopAnim)
			anim.Stop();
	}
	public static void SetPositionToEnd(Animation anim, bool stopAnim = true)
	{
		AnimationState state = GetFirstAnimState(anim);
		state.time = state.length;

		bool isPlayingPrev = anim.isPlaying;
		if (!anim.isPlaying)
			anim.Play();

		anim.Sample();

		if (!isPlayingPrev || stopAnim)
			anim.Stop();
	}

	public static void PlayAnimForward(Animation anim, float speed = 1, bool rewind = true)
	{
		AnimationState state = GetFirstAnimState(anim);
		PlayAnimForward(anim, state, speed, rewind);
	}

	public static void PlayAnimForward(Animation anim, string clipName, float speed = 1, bool rewind = true)
	{
		AnimationState state = FindAnimState(anim, clipName);
		PlayAnimForward(anim, state, speed, rewind);
	}
	public static void PlayAnimForward(Animation anim, AnimationState state, float speed = 1, bool rewind = true)
	{
		if (state == null)
			return;
		if (rewind)
			state.time = 0;
		state.speed = speed;
		anim.clip = state.clip;
		anim.Play();
	}

	public static void PlayAnimBackward(Animation anim, float speed = 1, bool rewind = true)
	{
		AnimationState state = GetFirstAnimState(anim);
		PlayAnimBackward(anim, state, speed, rewind);
	}

	public static void PlayAnimBackward(Animation anim, string clipName, float speed = 1, bool rewind = true)
	{
		AnimationState state = FindAnimState(anim, clipName);
		PlayAnimBackward(anim, state, speed, rewind);
	}

	public static void PlayAnimBackward(Animation anim, AnimationState state, float speed = 1, bool rewind = true)
	{
		if (state == null)
			return;
		if (rewind)
			state.time = state.length;
		state.speed = -1f * speed;
		anim.Play();
	}

	public static void SetAnimSpeed(Animation anim, float speed)
	{
		AnimationState state = GetFirstAnimState(anim);
		state.speed = speed;
	}

	public static AnimationState GetAnimClipAnimState(Animation anim, string clipName)
	{
		IEnumerator i = anim.GetEnumerator();
		while(i.MoveNext())
		{
			AnimationState state = (AnimationState)i.Current;
			if (state.clip.name == clipName)
				return state;
		}
		return null;
	}

	public static AnimationState GetFirstAnimState(this Animation anim)
	{
		IEnumerator i = anim.GetEnumerator();
		i.MoveNext();
		return (AnimationState)i.Current;
	}

	public static AnimationState FindAnimState(Animation anim, string clipName)
	{
		foreach (AnimationState s in anim)
		{
			if(s.name == clipName)
				return s;
		}
		return null;
	}
}
