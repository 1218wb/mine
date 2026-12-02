using UnityEngine;
using System.Collections;

public class WaitingUi : UiCtrl
{
	
	public UIWidget _topWidget;
	[Header("자동 배치하려면 첫Sprite를 배치한 뒤 컨텍스트 메뉴의 'ArrangeNow'를 실행하세요")]
	public UISprite[] _pieces;

	public float _barFadeoutTimeScale = 1;
	public float _barRotatingTimeScale = 1;
	public float _cursorFadeInDelayTime = 0.1f;
	public float _cursorFadeInTimeScale = 1;
	public UILabel _elapsedTime;

	float _localTime = 0;
	float _localTimeSinceEanbled = 0;
	bool _justEnabled = false;

	protected override bool OnEscapeKey()
	{
		// WaitingUi창에서는 EscapeKey시 게임종료창을 띄운다.
		MainFrame.showQuitAppMsgBoxByEscapeKey = true;
		return true;
	}

	#if UNITY_EDITOR
	// 테스트 용 코드
	[ContextMenu("ArrangeNow")]
	public void ArrangeNow()
	{
		float innerRad = _pieces[0].transform.localPosition.y;
		float startRotation = _pieces[0].transform.localRotation.eulerAngles.z;
		for (int i = 0; i < _pieces.Length; i++)
		{
			_pieces[i].transform.localRotation = Quaternion.Euler(new Vector3(0, 0, startRotation - 360f * i / _pieces.Length));
			_pieces[i].transform.localPosition = new Vector3(innerRad * Mathf.Sin(Mathf.PI * 2 * i / _pieces.Length), innerRad * Mathf.Cos(Mathf.PI * 2 * i / _pieces.Length), 0);
			_pieces[i].width = _pieces[0].width;
			_pieces[i].height = _pieces[0].height;
			_pieces[i].spriteName = _pieces[0].spriteName;
			_pieces[i].rawPivot = _pieces[0].rawPivot;
			_pieces[i].color = _pieces[0].color;
			_pieces[i].gradientTop = _pieces[0].gradientTop;
			_pieces[i].gradientBottom = _pieces[0].gradientBottom;
			_pieces[i].applyGradient = _pieces[0].applyGradient;
			FrUtil.SetDirty(_pieces[i]);
		}
		
	}
	#endif

	protected override void OnInit()
	{
		for (int i = 0; i < _pieces.Length; i++)
			_pieces[i].alpha = 1f - (float)i / _pieces.Length * 0.5f;
		//if (!FrApplication.IsLiveMode) 라이브아닐때만 출력할것인가?
		//{
		//	_elapsedTime.gameObject.SetActive(true);
		//	_elapsedTime.text = @"0.0";
		//}
	}

	void OnEnable()
	{
		_justEnabled = true;
		_localTimeSinceEanbled = 0;
		_topWidget.alpha = 0;
		_elapsedTime.text = string.Empty;
	}

	protected override void OnUpdate()
	{
		float safeDeltaTime = _justEnabled ? 0 : Mathf.Min(0.05f, Time.unscaledDeltaTime);
		_justEnabled = false;

		_localTime += safeDeltaTime;
		_localTimeSinceEanbled += Time.unscaledDeltaTime;

		_topWidget.alpha = Mathf.Clamp01(_localTimeSinceEanbled * _cursorFadeInTimeScale - _cursorFadeInDelayTime);

		int seqNo = (int)(_localTime * _pieces.Length * _barRotatingTimeScale) % _pieces.Length;

		for (int i = 0; i < _pieces.Length; i++)
		{
			UISprite piece = _pieces[i];
			piece.alpha = Mathf.Max(0, piece.alpha - safeDeltaTime * _barFadeoutTimeScale);

			if (seqNo == i)
				piece.alpha = 1;
		}

		//if (!FrApplication.IsLiveMode) 라이브아닐때만 출력할것인가?
			_elapsedTime.text = _localTimeSinceEanbled.ToString("F1");
	}

}
