using UnityEngine;
using System.Collections;
using System.Text;

public class CIShowScene : MonoBehaviour
{
	public GameObject _playEarthUi;

	public UIRoot _uiRoot;

	public GameObject[] _uiObjects;
	public GameObject[] _logoObjects;
		
	public enum State
	{
		Init,
		GoogleCI,
		PlayEarthCI,
		Title,
	};

	State _state = State.Init;
	public int textureWidth = 1480;
	public int textureHeight = 400;
	// 여백을 포함한 logo size
	public int logoRealWidth = 2560;
	
	// Use this for initialization
	void Start () 
	{
		UpdateResolution();
        /*--
		var reporter = FindFirstObjectByType<Reporter>();
		if (reporter != null)
			reporter.enabled = false;
        --*/
			//ILGLogic.SetSDKLanguage(DeviceConfig.instance.Lang);

#if UNITY_ANDROID
			// GoogleLogo를 띄우지 말아달라는 엔터측 요청.
			//_ChangeState(State.GoogleCI);
			_ChangeState(State.PlayEarthCI);
#else
        _ChangeState(State.PlayEarthCI);
#endif
	}

	//*
	void UpdateResolution()
	{
		if (!Application.isPlaying)
		{
			return;
		} 

		for (int i = 0; i < _uiObjects.Length; ++i)
		{
			GameObject ui = _uiObjects[i];

			UITexture texture = ui.GetComponent<UITexture>();

			texture.height = Screen.height;
			texture.width =  Screen.width;
		}

		float scaler = (float)Screen.width / logoRealWidth;

		for (int i = 0; i < _logoObjects.Length; ++i)
		{
			GameObject ui = _logoObjects[i];

			UITexture texture = ui.GetComponent<UITexture>();

			texture.width = (int)(texture.width * scaler);

			Vector3 pos = ui.transform.localPosition;
			pos *= scaler;
			ui.transform.localPosition = pos;
		}

		if(UIRoot.list[0] != null)
		{
			UIRoot _uiroot = UIRoot.list[0];
			_uiroot.manualWidth  = Screen.width;
			_uiroot.manualHeight = Screen.height;
		}
	
	}
	
	IEnumerator ShowGoogleCIMovie(CallbackType onCompleteCb)
	{
#if UNITY_ANDROID
		Handheld.PlayFullScreenMovie(@"downloaded on play 2 horizontal.mp4", new Color32(247, 247, 247, 255), FullScreenMovieControlMode.Hidden, FullScreenMovieScalingMode.AspectFit);
#endif

		Debug.Log(string.Format("Time.unscaledTime : {0} ", Time.unscaledTime));

		yield return new WaitForEndOfFrame();
		onCompleteCb();
	}

	IEnumerator ShowPlayearthCI(CallbackType onCompleteCb)
	{
		//NGUITools.SetActive(_playEarthUi, true);
		yield return new WaitForEndOfFrame();

		// 주의: WaitForSeconds()과 deltaTime 등은 사용하지 말 것. 이 값들은 CShow씬에서 대단히 부정확한데, 첫로딩 부하 때문인 것으로 추측됨.
		
		float beginTime = Time.realtimeSinceStartup;
		while (Time.realtimeSinceStartup < beginTime + 2)
			yield return null;

		// 화면 FadeOut
		beginTime = Time.realtimeSinceStartup;
		while (true)
		{
			float alpha = Mathf.Clamp01(1 - (Time.realtimeSinceStartup - beginTime) * 2);
			_playEarthUi.GetComponent<UIPanel>().alpha = alpha;
			if (alpha == 0)
				break;
			yield return null;
		}
		// 완전히 FadeOut된 뒤 1프레임 기다림
		yield return new WaitForEndOfFrame();

		onCompleteCb();
	}

	public void OnClick()
	{
		switch (_state)
		{
			case State.GoogleCI:
			{
                _ChangeState(State.PlayEarthCI);
				break;
			}
			case State.PlayEarthCI: 
			{
				_ChangeState(State.Title);
				break;
			}
		}
	}

	void _ChangeState(State newState)
	{
		if (_state == newState)
			return;

		Debug.Log("CIShow - ChangeState: " + newState);

		_state = newState;

		switch (_state)
		{
			case State.GoogleCI: // google ci 진입
				{
					NGUITools.SetActive(_playEarthUi, false);

					StartCoroutine(ShowGoogleCIMovie(delegate()
					{
						_ChangeState(State.PlayEarthCI);
					}));
					break;
				}
			case State.PlayEarthCI: // play earth ci 진입
				{
					StartCoroutine(ShowPlayearthCI(delegate()
					{
						_ChangeState(State.Title);
					}));
					break;
				}
			case State.Title: // title live 진입
				{
					// mainframe 이 생성 안되기 때문에 scenelodaingmanager를 사용할 수 없음
					UnityEngine.SceneManagement.SceneManager.LoadSceneAsync(SceneNames.Title);
					break;
				}
		}
	}

}
