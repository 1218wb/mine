using UnityEngine;
using System.Collections;
using Holoville.HOTween;

public class InstantMsgUi : UiCtrlT<InstantErrorUiParam> {

	public UILabel _msgLb;

	public static bool PlaySound { get; set; } = true;
	public static void Show(string msg, float timeout = 1, bool replaceNow = false, bool withSound = true)
	{
		if (PlaySound && withSound)
			SoundManager.Instance.PlaySoundClip(CachedSounds.Play_TableOut.Clip);

		GuiManager.Instance.ShowInstantMsg(msg, timeout, replaceNow);
	}
	public static void Hide()
	{
		GuiManager.Instance.HideInstantMsg();
	}

	protected override void OnTest()
	{
		_uiParam = new InstantErrorUiParam(@"테스트 메시지");
	}

	protected override void OnInit()
	{
		_supressPopupCollider = true;

		_msgLb.text = _uiParam.msg;

        if ( !_uiParam.toggle )
		    StartCoroutine(_StartAnimations());
        else
            StartCoroutine( StartOnAnimation() );
	}

	protected override void OnDisableUI()
	{
	}

	IEnumerator _StartAnimations()
	{
		UIPanel panel = GetComponent<UIPanel>();

		// 커지면서 나타난다.
		float tweenDT = 0.3f;
		panel.alpha = 0;
		transform.localScale = new Vector3(0f, 0f, 1);
		HOTween.To(panel, tweenDT, @"alpha", 1f, false, EaseType.EaseOutExpo, 0);
		HOTween.To(transform, tweenDT, @"localScale", new Vector3(1, 1, 1), false, EaseType.EaseOutBack, 0);

		// 조금 기다린 후,
		yield return new WaitForSeconds(tweenDT + _uiParam.timeout);

		// 다시 작아지면서 사라진다.
		HOTween.To(panel, tweenDT, @"alpha", 0f, false, EaseType.EaseInExpo, 0);
		yield return HOTween.To(transform, tweenDT, @"localScale", new Vector3(0, 0, 1), false, EaseType.EaseInBack, 0).WaitForCompletion();

		yield return new WaitForSeconds(tweenDT);

		// UI를 닫는다.
		Close();
	}

    IEnumerator StartOnAnimation()
    {
        UIPanel panel = GetComponent<UIPanel>();

		// README: 커지면서 나타남. by jhlee
		float tweenDT = 0.3f;
		panel.alpha = 0;
		transform.localScale = new Vector3(0f, 0f, 1);
		HOTween.To(panel, tweenDT, @"alpha", 1f, false, EaseType.EaseOutExpo, 0);
		HOTween.To(transform, tweenDT, @"localScale", new Vector3(1, 1, 1), false, EaseType.EaseOutBack, 0);

        // README: 커지면서 나타나는 에니메이션이 종료 될때까지 대기 함. by jhlee
        yield return new WaitForSeconds(tweenDT);
    }

    IEnumerator StartOffAnimation()
    {
        UIPanel panel = GetComponent<UIPanel>();
		float tweenDT = 0.3f;

        // README: 다시 작아지면서 사라짐. by jhlee
		HOTween.To(panel, tweenDT, @"alpha", 0f, false, EaseType.EaseInExpo, 0);
		yield return HOTween.To(transform, tweenDT, @"localScale", new Vector3(0, 0, 1), false, EaseType.EaseInBack, 0).WaitForCompletion();

        // README: 작아지면서 사라지는 에니메이션이 종료 될때까지 대기 함. by jhlee
		yield return new WaitForSeconds(tweenDT);

		Close();
    }

    public void PerformClose()
    {
        if ( _uiParam.toggle )
            StartCoroutine( StartOffAnimation() );
    }
}

public class InstantErrorUiParam : UiParam
{
	public string msg;
	public float timeout;
    public bool toggle; // README: On/Off로 조작 가능하도록 설정. by jhlee
	public InstantErrorUiParam(string msg, float timeout = 1, bool toggle = false)
	{
		this.msg = msg;
		this.timeout = timeout;
        this.toggle = toggle;
	}
}