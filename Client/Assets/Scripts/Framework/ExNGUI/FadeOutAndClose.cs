using Holoville.HOTween;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;

[RequireComponent(typeof(UIPanel))]
[RequireComponent(typeof(UiCtrl))]
public class FadeOutAndClose : MonoBehaviour
{
	public float _delay = 0.2f;
	public float _duration = 0.3f;
	public EaseType _easeType = EaseType.Linear;
	UIPanel _panel;
	UiCtrl _ui;
	Tweener _tweener;

	public void Play()
	{
		enabled = true;
	}
	
	void Start () {
		_panel = GetComponent<UIPanel>();
		_ui = GetComponent<UiCtrl>();
		_tweener = HOTween.To(_panel, _duration, new TweenParms().Prop(@"alpha", 0).Ease(_easeType).Delay(_delay).OnComplete(() =>
		{
			_ui.Close();
		}));
	}
	
	private void OnDestroy()
	{
		FrUtil.SafeKill(ref _tweener);	
	}

}
