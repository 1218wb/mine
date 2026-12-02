using UnityEngine;
using System.Collections;
using System.Collections.Generic;

public class SfxSound : MonoBehaviour
{
	public string _soundId;
	public float _delayTime;
	[Range(0, 1)]
	public float _volume = 1;
	public bool _playOnAwake = true;
	public bool _playOnEnable = false;

	void Awake()
	{
		if (_playOnAwake)
			Play();
	}

	void OnDestroy()
	{

	}

	void OnEnable()
	{
		if (_playOnEnable)
			Play();
	}

	void Update()
	{

	}

	public void Play()
	{
		SoundManager.Instance.PlaySoundId(_soundId, SoundLoopType.NoLoop, _volume, 1, _delayTime);
	}

}