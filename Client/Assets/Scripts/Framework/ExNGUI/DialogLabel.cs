using UnityEngine;
using System.Collections;
using Holoville.HOTween.Core;
using Holoville.HOTween;

public class DialogLabel : UILabel
{
    //public string _dialogText;
    private string _originalText;
	const string TWEEN_ID = @"DialogLabel";

	[System.NonSerialized]
	public int _currTextLength;

	//public void DialogText(string dialogText, TweenDelegate.TweenCallback function = null)
	//{
	//	ClearDialogText();
	//	_originalText = dialogText;
	//	float time = dialogText.Length * _timeFactor;
	//	DialogText(dialogText, time, function);
	//}

	
	//
	// timeFactor : 한글자 출력 속도
	public void SetText(string dialogText, float timeFactor, TweenDelegate.TweenCallback function = null)
	{
		ClearDialogText();
		//_originalText = dialogText;
		_originalText = I18N.Translate(dialogText);

		text = _originalText;

		int renderingCharCnt = CalcPrintCharCnt();

		float playTime = renderingCharCnt * timeFactor;

		//HOTween.To(this, playTime, new TweenParms().Prop("_dialogText", dialogText).Ease(EaseType.Linear).OnComplete(function).Id(_tweenId));
		HOTween.To(this, playTime, new TweenParms().Prop(@"_currTextLength", renderingCharCnt).Ease(EaseType.Linear).OnComplete(function).Id(TWEEN_ID));
	}

	int CalcPrintCharCnt()
	{
		UpdateNGUIText();

		return NGUIText.CalcPrintCharCnt(_originalText);
	}


	public bool IsDialogPlaying()
	{
		//return _dialogText != _originalText;
		return HOTween.IsTweening(TWEEN_ID);
	}

    public void StopDialogText()
    {
        HOTween.Complete(TWEEN_ID);
		HOTween.Kill(TWEEN_ID);
        //_dialogText = _originalText;
    }

	public void ClearDialogText()
	{
		HOTween.Complete(TWEEN_ID);
		HOTween.Kill(TWEEN_ID);
		//_dialogText = string.Empty;
		_originalText = string.Empty;
		base.mVisibleChars = 0;
		_currTextLength = 0;
	}

    protected override void OnUpdate()
    {
        base.OnUpdate();
		
		//if(Application.isPlaying)
		//	text = _dialogText;

		if (Application.isPlaying)
		{
			if (base.mVisibleChars != _currTextLength)
			{
				base.mVisibleChars = _currTextLength;
				MarkAsChanged();
			}
		}
    }
}
