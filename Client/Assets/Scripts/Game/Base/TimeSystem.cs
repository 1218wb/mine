#define NO_CHECK_LOCALIZE // localize helper툴의 '로컬라이즈 안된 텍스트가 검색'에서 제외시킨다.
using UnityEngine;
using System.Collections;

public class TimeEx
{
	public static float fixedTimeLerpT;
	public static int fixedTickCnt;
	public static bool isEachSecond;
}

public class TimeSystem : MonoBehaviour
{
	public static TimeSystem Instance;

	const int SIMUL_TIME_DIV = 20;
	float _simulDeltaTime = 1f / SIMUL_TIME_DIV; // 0.05

	[System.NonSerialized]
	public float _globalTimeScale = 1.0f;

	[System.NonSerialized]
	public float _instantTimeScale = 1.0f;

	[System.NonSerialized]
	public float _tsPlaybackScale = 1.0f; // 트리거시스템에서 지정한 게임(연출)진행 속도

	[System.NonSerialized]
	public float _cinemaDirectorTimeScale = 1.0f; // CinemaDirector에서 지정한 TimeScale

	[System.NonSerialized]
	public bool _pausedByTutorialSystem = false;

	//bool _pauseTime = false;

	[System.NonSerialized]
	public float _battleSpeed = 1.0f;

	[System.NonSerialized]
	public int _pauseRefCnt = 0;

	[System.Flags]
	public enum ForceNormalSpeedFlags
	{
		ByBattlePause = 1<<0,
		ByCutScene = 1<<1,
		ByConfirmBox = 1<<2,
		NotThreeStarCleared = 1<<3, // 3성클리어를 하지 않는 던전은 일반 스피드
	}
	public ForceNormalSpeedFlags _forceNormalSpeedFlags = 0;

	public float simulDeltaTime { get { return _simulDeltaTime; } }

	//public static float _globalTimeScale = 1.0f;

	void Awake()
	{
		ExceptionUtil.Throw(Instance == null, "Already has Instance. (Remove 'MainFrame' in your Scene. Then start again!)");

		Instance = this;

		TimeEx.fixedTickCnt = 0;
		TimeEx.isEachSecond = false;

		if (Application.isEditor)
		{
			_globalTimeScale = PlayerPrefs.GetFloat("TimeTool.timeScale", 1f);
		}
	}

	// Use this for initialization
	void Start()
	{
	}

	void FixedUpdate()
	{
		// TimeSystem이 실행순위가 가장 높으니 ClockManager를 Update시킨다.
		ClockManager clockManager = ClockManager.Instance;
		if(clockManager != null)
			clockManager.UpdateClock();
		
		TimeEx.fixedTimeLerpT = (Time.time - Time.fixedTime) / Time.fixedDeltaTime;
		TimeEx.fixedTickCnt++;
		TimeEx.isEachSecond = ((TimeEx.fixedTickCnt % SIMUL_TIME_DIV) == 0) ? true : false;
			
		//FrDebug.Log("TimeSystem FixedUpdate() fixedTimeRate: " + TimeEx.fixedTimeLerpT + " Tick: " + Time.frameCount);
	}

	// Update is called once per frame
	void Update()
	{
		// TimeSystem이 실행순위가 가장 높으니 ClockManager를 Update시킨다.
		ClockManager clockManager = ClockManager.Instance;
		if (clockManager != null)
			clockManager.UpdateClock();

		bool sceneWantPauseTime = (SceneManager.Instance == null) ? false : SceneManager.Instance.WantTimePause();

		if (_pauseRefCnt > 0 || _pausedByTutorialSystem || sceneWantPauseTime)
			Time.timeScale = 0;
		else
			Time.timeScale = _globalTimeScale * _instantTimeScale * (_forceNormalSpeedFlags == 0 ? _battleSpeed : 1f) * _tsPlaybackScale * _cinemaDirectorTimeScale;

		Time.fixedDeltaTime = _simulDeltaTime;// *Time.timeScale;

		TimeEx.fixedTimeLerpT = (Time.time - Time.fixedTime) / Time.fixedDeltaTime;
		//FrDebug.Log("TimeSystem Update() fixedTimeRate: " + TimeEx.fixedTimeLerpT + " Tick: " + Time.frameCount);
	}

	
	public void Pause()
	{
		_pauseRefCnt++;
		if (_pauseRefCnt == 1)
		{
			//FIXME: 게임의 Pause/Resume을 GameSystem(?)을 통해서 하고 이곳에서의 soundManager호출을 금지 /ukyang
			SoundManager.Instance._OnTimePaused();
			Update();
		}
		
	}
	public void Resume()
	{
		_pauseRefCnt--;
		FrDebug.Assert(_pauseRefCnt >= 0, "TimeSystem Pause/Resume Call Mismatch.");

		if (_pauseRefCnt == 0)
		{
			SoundManager.Instance._OnTimeResumed();
			Update();
		}
	}
	public void SetBattleSpeedHigh()
	{
		//_battleSpeed = BattleVisualSettings.Instance.battleDoubleSpeedRate;
	}
	public void SetBattleSpeedNormal()
	{
		_battleSpeed = 1f;
	}



}
