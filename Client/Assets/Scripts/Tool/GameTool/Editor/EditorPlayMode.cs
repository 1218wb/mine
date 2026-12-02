#pragma warning disable 0618 // obsolete feature
using UnityEditor;
using System;
using UnityEngine;

/// <summary>
/// Editor의 PlayMode변경 Notifier.
/// 
/// EditorApplication.playmodeStateChanged만 가지고는 정확한 판단을 하기 어렵기 때문에(플레이모드로 전환 직전이라든지) 작성하게 됨.
/// </summary>
[InitializeOnLoad]
public class EditorPlayMode
{
	public enum PlayModeState
	{
		Stopped,
		Playing,
		Paused
	}

	private static PlayModeState _currentState = PlayModeState.Stopped;

	static EditorPlayMode()
	{
		EditorApplication.playmodeStateChanged = OnUnityPlayModeChanged;
		if (EditorApplication.isPaused)
			_currentState = PlayModeState.Paused;
	}

	public static event Action<PlayModeState, PlayModeState> playModeChanged;

	public static void Play()
	{
		EditorApplication.isPlaying = true;
	}

	public static void Pause()
	{
		EditorApplication.isPaused = true;
	}

	public static void Stop()
	{
		EditorApplication.isPlaying = false;
	}


	private static void OnPlayModeChanged(PlayModeState currentState, PlayModeState changedState)
	{
		//FrDebug.Log("[" + currentState + "] => [" + changedState + "]");
		if (currentState == PlayModeState.Stopped && changedState == PlayModeState.Playing && !EditorApplication.isPlaying)
		{
			GameEvents.onEditorAboutToStart();
		}
		if (currentState == PlayModeState.Paused && changedState == PlayModeState.Playing)
		{
			GameEvents.onEditorResumed();
		}
		if (currentState == PlayModeState.Playing && changedState == PlayModeState.Paused)
		{
			GameEvents.onEditorPaused();
		}

		if (playModeChanged != null)
			playModeChanged(currentState, changedState);
	}

	private static void OnUnityPlayModeChanged()
	{
		var changedState = PlayModeState.Stopped;
		switch (_currentState)
		{
			case PlayModeState.Stopped:
				if (EditorApplication.isPlayingOrWillChangePlaymode)
				{
					changedState = PlayModeState.Playing;
				}
				else if (EditorApplication.isPaused)
				{
					changedState = PlayModeState.Paused;
				}
				break;
			case PlayModeState.Playing:
				if (EditorApplication.isPaused)
				{
					changedState = PlayModeState.Paused;
				}
				else if (EditorApplication.isPlaying)
				{
					changedState = PlayModeState.Playing;
				}
				else
				{
					changedState = PlayModeState.Stopped;
				}
				break;
			case PlayModeState.Paused:
				if (EditorApplication.isPlayingOrWillChangePlaymode && !EditorApplication.isPaused)
				{
					changedState = PlayModeState.Playing;
				}
				else if (EditorApplication.isPlayingOrWillChangePlaymode && EditorApplication.isPaused)
				{
					changedState = PlayModeState.Paused;
				}
				break;
			default:
				throw new ArgumentOutOfRangeException();
		}

		// Fire PlayModeChanged event.
		if (_currentState != changedState)
			OnPlayModeChanged(_currentState, changedState);

		// Set current state.
		_currentState = changedState;
	}

}
public class EditorAboutToStart : MonoBehaviour
{

	// Use this for initialization
	void Start()
	{

	}

	// Update is called once per frame
	void Update()
	{

	}
}
