using UnityEngine;
using System.Collections;

/// <summary>
/// GameObject의 활성/비활성화를 Tween동작과 함께 실행.
/// </summary>
public class UITweenObject : MonoBehaviour
{
	[HideInInspector][SerializeField] public UITweener[] _tweeners;

	enum States
	{
		Showing,
		Show,
		Hiding,
		Hide,
	}
	States _state = States.Show;

	void Awake()
	{
		UITweener maxTimeTweener = null;
		float maxTime = 0;
		foreach (UITweener tweener in _tweeners)
		{
			if (tweener != null && maxTime < tweener.delay + tweener.duration)
			{
				maxTime = tweener.delay + tweener.duration;
				maxTimeTweener = tweener;
			}
		}
		if (maxTimeTweener != null)
		{
			maxTimeTweener.onFinished.Add(new EventDelegate(OnTweenFinished));
		}
		_state = gameObject.activeInHierarchy ? States.Show : States.Hide;
	}

	void OnTweenFinished()
	{
		if (_state == States.Hiding)
		{
			_state = States.Hide;
			gameObject.SetActive(false);
		}
		else if (_state == States.Showing)
		{
			_state = States.Show;
		}
	}

	public virtual void Show(bool instant)
	{
		if (_state == States.Showing || _state == States.Show)
			return;

		_state = States.Showing;
		gameObject.SetActive(true);

		foreach (UITweener tweener in _tweeners)
		{
			if (tweener != null)
			{
				//tweener.ResetToBeginning();
				tweener.PlayForward();
			}
		}
	}

	public virtual void Hide(bool instant)
	{
		if (_state == States.Hiding || _state == States.Hide)
			return;

		_state = States.Hiding;

		foreach (UITweener tweener in _tweeners)
		{
			if (tweener != null)
			{
				tweener.PlayReverse();
			}
		}
	}

	//void OnDisable()
	//{
	//	if(Application.isPlaying)
	//		gameObject.SetActive(false);
	//}
}
