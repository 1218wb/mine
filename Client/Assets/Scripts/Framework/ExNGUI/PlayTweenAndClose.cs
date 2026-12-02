using Holoville.HOTween;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;

[RequireComponent(typeof(UiCtrl))]
public class PlayTweenAndClose : MonoBehaviour
{
	public float _delay = 0f;
	public UITweener _tweener;
	public bool _playReverse;
	public bool _resetPosition;

	UiCtrl _ui;

	public void Play()
	{
		enabled = true;
	}
	
	IEnumerator Start () {
		_ui = GetComponent<UiCtrl>();
		if (_delay > 0)
			yield return new WaitForSeconds(_delay);

		if (_tweener == null)
		{
			_ui.Close();
			yield break;
		}

		if (_resetPosition)
			_tweener.ResetToBeginning();

		_tweener.onFinished.Add(new EventDelegate(onTweenFinished));

		if (_playReverse)
			_tweener.PlayReverse();
		else
			_tweener.PlayForward();
	}

	void onTweenFinished()
	{
		_ui.Close();
	}
}
