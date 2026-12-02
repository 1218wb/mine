using UnityEngine;
using System.Collections;

public class Timer
{
	enum State
	{
		None,
		Started,
		Stopped,
	}
	State state = State.None;
	protected float _startTime = 0;
	
	public void Start ()
	{
		_startTime = Time.realtimeSinceStartup;
		state = State.Started;
	}
	
	public void Stop ()
	{
		state = State.Stopped;
	}

	public float GetElapsedTime()
	{
		if (state == State.None)
			return 0;
		return Time.realtimeSinceStartup - _startTime;
	}
}
