using UnityEngine;
using System;
using System.Collections;
using System.Collections.Generic;
using Holoville.HOTween;
using Basis.CDB;

public struct SoundConfig
{
	public float bgmVolume;
	public float voiceVolume;
	public float sfxVolume;
}

public enum SoundLoopType
{
	Undefined,
	NoLoop,
	Loop,
}

[ExecuteInEditMode]
public class SoundManager : MonoSingleton<SoundManager>
{
	public override GameObject GetSingletonParent()
	{
		return MainFrame.Instance==null ? null : MainFrame.Instance.gameObject;
	}

	SoundConfig _config = new SoundConfig();

	AudioListener _listener;
	bool _isTempListener; // camera가 없어서 mainFrame에 붙인 임시 listener인가

	// BGM용 Audio 유닛
	AudioSource _bgmAudio;

	// Voice용 Audio 유닛
	AudioSource _voiceAudio;
	
	// 일반 사운드용 Audio 유닛 10개
	class AudioUnit
	{
		public AudioSource audio;
		public int handle;
		public float startTime;
		public bool delayed;
		public float userVolume;
	}
	
	public int _waveAudioPoolSize = 40;
	List<AudioUnit> _waveAudioPool = new List<AudioUnit>();

	//Dictionary<string, float> _bgmTimeAdvanceMap = new Dictionary<string, float>();

	int _nextHandle = 1;
	public float _bgmFadeTime = 1f;
	Tweener bgmVolumeTweener;
	AudioClip _newBgmClip;
	string _playingBgmSoundId;

	bool _bgmEnabled = true;
	bool _sfxEnabled = true;
	bool _voiceEnabled = true;

	protected override void Awake()
	{
		base.Awake();

		_config.bgmVolume = 0.4f;
		_config.voiceVolume = 1.0f;
		_config.sfxVolume = 1.0f;

		AudioSource[] audioSources = gameObject.GetComponents<AudioSource>();
		bool reuse = (audioSources.Length == _waveAudioPoolSize + 2); // SkillVisualTestScene에서만 사용됨
		if (!reuse)
		{
			foreach (AudioSource source in audioSources)
				NGUITools.Destroy(source);
		}

		_bgmAudio = reuse ? audioSources[0] : gameObject.AddComponent<AudioSource>();
		_voiceAudio = reuse ? audioSources[1] : gameObject.AddComponent<AudioSource>();
		_bgmAudio.volume = _config.bgmVolume;
		_voiceAudio.volume = _config.voiceVolume;

		for (int i = 0; i < _waveAudioPoolSize; i++)
		{
			AudioSource audio = reuse ? audioSources[2+i] : gameObject.AddComponent<AudioSource>();
			audio.volume = _config.sfxVolume;

			AudioUnit unit = new AudioUnit();
			unit.handle = -1;
			unit.audio = audio;
			_waveAudioPool.Add(unit);
		}
	}

	void OnDestroy()
	{
		if (bgmVolumeTweener != null)
			bgmVolumeTweener.Kill();
	}

	public void SetConfig(SoundConfig cfg)
	{
	}

	public float bgmVolume
	{
		get {	return _config.bgmVolume;	}
		set
		{
			if (_config.bgmVolume == value)
				return;
			_config.bgmVolume = value;
			_bgmAudio.volume = _config.bgmVolume;
		}
	}

	// config변경없이 임시로 변경하고자 할 때 쓰임.
	public float playingBgmVolume
	{
		get { return _bgmAudio.volume; }
		set
		{
			_bgmAudio.volume = value;
		}
	}

	public float voiceVolume
	{
		get { return _config.voiceVolume; }
		set
		{
			if (_config.voiceVolume == value)
				return;
			_config.voiceVolume = value;
			_voiceAudio.volume = _config.voiceVolume;
		}
	}
	public float sfxVolume
	{
		get { return _config.sfxVolume; }
		set 
		{
			if (_config.sfxVolume == value)
				return;
			_config.sfxVolume = value;

			for (int i = 0; i < _waveAudioPool.Count; i++)
				_waveAudioPool[i].audio.volume = _waveAudioPool[i].userVolume * _config.sfxVolume;
		}
	}
	
	public bool bgmEnabled
	{
		get { return _bgmEnabled; }
		set 
		{
			if(_bgmEnabled == value)
				return;
			_bgmEnabled = value;
			if (_bgmEnabled)
			{
				if (_playingBgmSoundId != null)
					PlayBgm(_playingBgmSoundId);
			}
			else
			{
				// 주의: 옵션을 다시 켰을 때 전에 재생하던 bgm이 나와야 하므로 _playingBgmSoundId가 사라지지 않게 조치한다.
				string playingId = _playingBgmSoundId;
				StopBgm();
				_playingBgmSoundId = playingId;
			}
		}
	}
	public bool sfxEnabled
	{
		get { return _sfxEnabled; }
		set
		{
			if (_sfxEnabled == value)
				return;
			_sfxEnabled = value;
			if (!_sfxEnabled)
				StopAllSounds(true, false, false);
		}
	}
	public bool voiceEnabled
	{
		get { return _voiceEnabled; }
		set
		{
			if (_voiceEnabled == value)
				return;
			_voiceEnabled = value;
			if (!_voiceEnabled)
				StopAllSounds(false, true, false);
		}
	}
	
	public void PlayBgm(string soundId)
	{
		_playingBgmSoundId = soundId;
		if (!_bgmEnabled)
			return;

		SoundDef dbData = SoundCDB.Instance.GetDefByIdString(soundId);
		if (dbData == null)
			return;
		string path = GetFilePath(dbData);
		if (String.IsNullOrEmpty(path))
			return;

		string clipName = dbData.fileName.Substring(0, dbData.fileName.LastIndexOf('.'));
		
		if (_bgmAudio.isPlaying && _bgmAudio.clip == null)
			FrDebug.Warning("_bgmAudio is Playing not has No clip.");

		if (_newBgmClip == null && _bgmAudio.isPlaying && _bgmAudio.clip != null && String.Compare(_bgmAudio.clip.name, clipName, StringComparison.OrdinalIgnoreCase) == 0)
		{
			// 이미 재생중인 경우 단지 volume만 정상화시킨다.
			if(_config.bgmVolume != _bgmAudio.volume)
				bgmVolumeTweener = HOTween.To(_bgmAudio, _bgmFadeTime, new TweenParms().Prop(@"volume", _config.bgmVolume));
			return;
		}
		//AudioClip clip = Resources.Load(path) as AudioClip;
		AudioClip clip = FrResources.Instance.Load(path) as AudioClip;
		PlayBgm(clip);
	}

	public void PlayBgm(AudioClip clip)
	{
		if (!CheckListener())
			return;

		if(bgmVolumeTweener != null)
			bgmVolumeTweener.Kill();

		if (_bgmAudio.isPlaying)
		{
			// 기존 BGM을 FadeOut 시킨 뒤, 새로운 BGM을 FadeIn 시킨다.
			_newBgmClip = clip;
			bgmVolumeTweener = HOTween.To(_bgmAudio, _bgmFadeTime, new TweenParms().Prop(@"volume", 0f).OnComplete(this.OnCompleteBgmFadeOut, clip));
		}
		else
		{
			// 기존 BGM이 없는 경우, 단지 FadeIn하며 재생을 시작한다.
			StartNewBgmWithFadeIn(clip);
		}
		
	}

	public void StopBgm(bool withFadeOut = false)
	{
		_playingBgmSoundId = null;

		if (withFadeOut)
		{
			bgmVolumeTweener = HOTween.To(_bgmAudio, _bgmFadeTime, new TweenParms().Prop(@"volume", 0f).OnComplete(delegate() { _bgmAudio.Stop(); }));
		}
		else
			_bgmAudio.Stop();
	}

    public void PlayVoice(string soundId, float volume = 1f, float pitch = 1f)
    {
        SoundDef dbData = SoundCDB.Instance.GetDefByIdString(soundId);
        if (dbData == null || dbData.Category != (int)SoundCategory.Voice)
            return;
        string path = GetFilePath(dbData);
        if (String.IsNullOrEmpty(path))
            return;

		//AudioClip clip = Resources.Load(path) as AudioClip;
		AudioClip clip = FrResources.Instance.Load(path) as AudioClip;

        PlayVoice(clip, volume, pitch); 
    }

	public void PlayVoice(AudioClip clip, float volume = 1f, float pitch = 1f)
    {
        if (!CheckListener())
            return;

		_voiceAudio.clip = clip;
		_voiceAudio.volume = volume;
		_voiceAudio.pitch = pitch;
		_voiceAudio.loop = false;
		_voiceAudio.Play();

		//AudioUnit unit = GetFreeAudioUnit();
		//unit.audio.clip = clip;
		//unit.handle = _nextHandle++;
		//unit.audio.PlayOneShot(clip, volume);

    }

	public void StopVoice()
	{
		_voiceAudio.Stop();
	}

	public void SetPitch(int handle, float pitch)
	{
		AudioUnit unit = FindAudioUnitByHandle(handle);
		if (unit != null && unit.audio.isPlaying)
			unit.audio.pitch = pitch;
	}

	// 성공시 handle을 리턴한다. 실패시 -1을 리턴함.
	public int PlaySoundId(string soundId, SoundLoopType loopType = SoundLoopType.Undefined, float volume = 1f, float pitch = 1f, float delayTime = 0)
	{
		if (string.IsNullOrEmpty(soundId))
			return -1;
		if (!_sfxEnabled)
			return -1;
		SoundDef def = SoundCDB.Instance.FindDefByIdString(soundId);

		if (def == null || (def.Category != (int)SoundCategory.Ui && def.Category != (int)SoundCategory.Effect))
		{
#if UNITY_EDITOR
			FrDebug.Error("Invalid soundId: " + soundId);
#endif
			return -1;
		}
		return PlaySoundDef(def, loopType, volume, pitch, delayTime);
	}

	// 같은 timeTick에 동일 사운드가 재생되는 걸 막기 위한 맵.
	HashSet<int> _dupFilterMap = new HashSet<int>();
	int _dupFilterTimeTick = -1;

	public int PlaySoundDef(SoundDef sndDef, SoundLoopType loopType = SoundLoopType.Undefined, float volume = 1f, float pitch = 1f, float delayTime = 0)
	{
		if (!_sfxEnabled)
			return -1;
		
		string path = GetFilePath(sndDef);
		if (String.IsNullOrEmpty(path))
			return -1;

		bool isLoop = (loopType == SoundLoopType.Undefined) ? (sndDef.loop == 1) : (loopType == SoundLoopType.Loop);
		
		//AudioClip clip = Resources.LoadAssetAtPath(path, typeof(AudioClip)) as AudioClip;
		//AudioClip clip = Resources.Load(path) as AudioClip;
		AudioClip clip = FrResources.Instance.Load(path) as AudioClip;
		return PlaySoundClip(clip, isLoop, volume * sndDef.volume, pitch, delayTime);
	}

	public static AudioClip LoadClip(string soundId)
	{
		SoundDef sndDef = SoundCDB.Instance.FindDefByIdString(soundId);
		string path = GetFilePath(sndDef);
		return FrResources.Instance.Load(path) as AudioClip;
	}

	public int PlaySoundClip(AudioClip clip, bool isLoop = false, float volume = 1f, float pitch = 1f, float delayTime=0, int dupHint = 0)
	{
		if (!_sfxEnabled)
			return -1;
		if (!CheckListener())
			return -1;

		// 같은 timeTick에 동일 사운드가 한꺼번에 재생되는 걸 막는다.
		int dupKey = (dupHint == 0 ? clip.GetInstanceID() : dupHint) + (int)(delayTime * 100);
		if (_dupFilterTimeTick != Time.frameCount)
			_dupFilterMap.Clear();
		else if (_dupFilterMap.Contains(dupKey))
			return -1;

		_dupFilterMap.Add(dupKey);
		_dupFilterTimeTick = Time.frameCount;

		AudioUnit unit = GetFreeAudioUnit();
		unit.audio.clip = clip;
		unit.audio.time = 0;
		unit.handle = _nextHandle++;
		unit.audio.loop = isLoop;
		unit.userVolume = volume;
		unit.audio.volume = _config.sfxVolume * volume;
		unit.audio.pitch = pitch;
		unit.startTime = Time.time;
		unit.delayed = false;

		if (delayTime != 0)
		{
			if (delayTime < 0)
			{
				unit.audio.time = -delayTime;  // 음수인 경우 재생위치를 전진시킨다.
				unit.audio.Play();
			}
			else
			{
				unit.audio.PlayDelayed(delayTime);
				unit.delayed = true;
			}
		}
		else
		{
			unit.audio.Play();
		}

		return unit.handle;
	}

	//IEnumerator _DeferredPlay(AudioUnit unit, int handle, float delayTime)
	//{
	//	yield return new WaitForSeconds(delayTime);

	//	if (unit.handle == handle)
	//		unit.audio.Play();
	//}

	public void StopSound(int handle)
	{
		if (handle == -1)
			return;
		AudioUnit unit = FindAudioUnitByHandle(handle);
		if (unit == null || !unit.audio.isPlaying)
			return;
		
		unit.audio.Stop();
		unit.handle = -1;
	}

	// handle방식보다 정교하지 않지만 clip으로 play한 경우, 간편하게 사용.
	public void StopSound(AudioClip clip)
	{
		if (clip == null)
			return;
		AudioUnit unit = _waveAudioPool.Find(au => au.audio?.clip == clip);
		if (unit != null && unit.audio.isPlaying)
		{
			unit.audio.Stop();
			unit.handle = -1;
		}
	}

	public void StopAllSounds(bool sfx, bool voice, bool bgm)
	{
		if (sfx)
		{
			for (int i = 0; i < _waveAudioPool.Count; i++)
			{
				AudioUnit unit = _waveAudioPool[i];
				unit.audio.Stop();
			}
		}

		if(voice)
			_voiceAudio.Stop();

		if (bgm)
		{
			_playingBgmSoundId = null;
			_bgmAudio.Stop();
			if (bgmVolumeTweener != null)
				bgmVolumeTweener.Kill();
			_newBgmClip = null;
		}
	}


	private AudioUnit GetFreeAudioUnit()
	{
		for (int i = 0; i < _waveAudioPool.Count; i++)
		{
			AudioUnit unit = _waveAudioPool[i];
			if (!unit.audio.isPlaying)
				return unit;
		}

		// idle상태의 audio unit이 없다. 가장 오래된 unit을 리턴한다.
		float oldestTime = float.MaxValue;
		
		int j = 0;
		int iSelected = 0;
		for (; j < _waveAudioPool.Count; j++)
		{
			AudioUnit unit = _waveAudioPool[j];
			if (oldestTime > unit.startTime)
			{
				oldestTime = unit.startTime;
				iSelected = j;
			}
		}
		FrDebug.Warning(LogTags.Sound, "All Wave Audio Sources Are Busy!! audio[" + iSelected + "] will be used.");
		return _waveAudioPool[iSelected];
	}

	private AudioUnit FindAudioUnitByHandle(int handle)
	{
		for (int i = 0; i < _waveAudioPool.Count; i++)
		{
			AudioUnit unit = _waveAudioPool[i];
			if (unit.handle == handle)
				return unit;
		}
		return null;
	}

	public bool CheckListener()
	{
		if (_listener == null || _isTempListener || !NGUITools.GetActive(_listener))
		{
			bool isTempListener;
			AudioListener newListener = FrUtil.CheckAudioListener(out isTempListener);

			if (newListener != null && !isTempListener && _listener != null && _isTempListener)
				_listener.enabled = false;

			if (newListener != null && newListener != _listener)
			{
				_listener = newListener;
				_isTempListener = isTempListener;
			}
			if (_listener == null || !_listener.enabled || !NGUITools.GetActive(_listener.gameObject))
				return false;
		}
		return true;
	}

	private static string GetFilePath(SoundDef data)
	{
		switch ((SoundCategory)data.Category)
		{
			case SoundCategory.Bgm:
				return @"Sounds/Bgm/" + data.fileName.Substring(0, data.fileName.LastIndexOf('.'));
			case SoundCategory.Ui:
				//return "Assets/Sound/Ui/" + data.fileName;
				return @"Sounds/Ui/" + data.fileName.Substring(0, data.fileName.LastIndexOf('.'));
			case SoundCategory.Effect:
				return @"Sounds/Effects/" + data.fileName.Substring(0, data.fileName.LastIndexOf('.'));
            case SoundCategory.Voice:
				return @"Sounds/Voice/" + data.fileName.Substring(0, data.fileName.LastIndexOf('.'));
			case SoundCategory.Ambient:
				return @"Sounds/Ambient/" + data.fileName.Substring(0, data.fileName.LastIndexOf('.'));
			default:
				return string.Empty;
		}
	}

	void OnCompleteBgmFadeOut(TweenEvent e)
	{
		//_bgmTimeAdvanceMap[_bgmAudio.clip.name] = _bgmAudio.time;
		
		if (_newBgmClip != null)
			StartNewBgmWithFadeIn(_newBgmClip);

	}

	void StartNewBgmWithFadeIn(AudioClip clip)
	{
		// FadeIn하며 재생한다.
		_newBgmClip = null;
		_bgmAudio.clip = clip;
		_bgmAudio.volume = 0;
		_bgmAudio.Play();
		_bgmAudio.loop = true;
		//float advancedTime;
		//if (_bgmTimeAdvanceMap.TryGetValue(clip.name, out advancedTime))
		//	_bgmAudio.time = advancedTime;
		
		bgmVolumeTweener = HOTween.To(_bgmAudio, _bgmFadeTime, new TweenParms().Prop(@"volume", _config.bgmVolume));
	}

	bool _timePaused = false;
	public void _OnTimePaused()
	{
		if (_timePaused)
			return;
		_timePaused = true;
		// delay 사운드 제거, loop 사운드를 중지
		for (int i = 0; i < _waveAudioPool.Count; i++)
		{
			AudioUnit unit = _waveAudioPool[i];
			if(unit.handle == -1)
				continue;
			if (unit.delayed)
			{
				unit.audio.Stop();
				unit.handle = -1;
			}
			else if (unit.audio.loop)
			{
				unit.audio.mute = true;
			}
		}
		

	}
	public void _OnTimeResumed()
	{
		if (!_timePaused)
			return;
		_timePaused = false;
		// loop 사운드를 재개
		for (int i = 0; i < _waveAudioPool.Count; i++)
		{
			AudioUnit unit = _waveAudioPool[i];
			if (unit.handle == -1)
				continue;
			if (unit.audio.loop)
				unit.audio.mute = false;
		}
	}
}
