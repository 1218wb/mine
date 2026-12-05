using HoldemLogic;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using Holoville.HOTween;
using Google.Protobuf.Collections;

public class CommunityCardsController : MonoBehaviour
{
	public CardUi[] _cardUis;

	public float _twDropHeight = 50;
	public float _twDropDuration = 0.2f;
	public float _twGapAfterDrop = 0.2f;
	public float _twRotationDuration = 0.1f;

	float _initialY = 0;
	List<Tweener> _tweeners = new List<Tweener>();

	void Awake ()
	{
		_initialY = _cardUis[0].transform.localPosition.y;
		HideAll();
	}

	void OnDestroy()
	{
		FrUtil.SafeKill(_tweeners);
	}
	public void HideAll()
	{
		FrUtil.SafeKill(_tweeners);

		foreach (var cardUi in _cardUis)
		{
			cardUi.SetActiveEx(false);
			cardUi.Setup(-1);
		}
	}

	public void Setup(RepeatedField<int> cardIds)
	{
		FrUtil.SafeKill(_tweeners);

		int openCnt = cardIds.IsNullOrEmpty() ? 0 : cardIds.Count;
		for (int i = 0; i < openCnt; i++)
		{
			CardId cardId = cardIds[i];
			_cardUis[i].Setup(cardId);
			_cardUis[i].SetActiveEx(cardId.Value != -1);
		}
		for (int i = openCnt; i < _cardUis.Length; i++)
		{
			_cardUis[i].Setup(-1);
			_cardUis[i].SetActiveEx(false);
		}
	}

	[ContextMenu("Test OpenCardAnim")]
	public void OpenCardTest()
	{
		for (int i = 0; i < _cardUis.Length; i++)
			OpenCard(i, i + 1, i * 1);
	}

	public void OpenCard(int index, int cardId, float delayTime, CallbackType onEnd = null)
	{
		CardUi ui = _cardUis[index];
		ui.Alpha = 0;
		ui.Setup(-1);
		
		Vector3 posStart = ui.transform.localPosition;
		Vector3 posFinal = ui.transform.localPosition;
		posStart.y = _initialY + _twDropHeight;
		posFinal.y = _initialY;

		ui.transform.localPosition = posStart;
		
		ui.SetActiveEx(true);

		// 카드가 내려와 닿는 시점(delayTime + 낙하 시간)에 재생한다.
		// 플랍처럼 같은 프레임에 여러 장을 열면 SoundManager의 같은 프레임 중복 필터(clip + delay 기준)에 걸려 한 번만 울리므로,
		// 카드 인덱스별 dupHint를 넘겨 장마다 따로 들리게 한다.
		AudioClip throwCardClip = CachedSounds.Play_ThrowCard.Clip;
		if (throwCardClip != null)
		{
			int dupHint = throwCardClip.GetInstanceID() + (index + 1) * 1000;
			if (dupHint == 0)
				dupHint = 1;
			SoundManager.Instance.PlaySoundClip(throwCardClip, false, 1f, 1f, delayTime + _twDropDuration, dupHint);
		}

		// 1. 약간 위에서 내려옴. 점점 불투명
		float durTime = _twDropDuration;
		_tweeners.Add(HOTween.To(ui, durTime, new TweenParms().Prop(@"Alpha", 1.0f).Ease(EaseType.EaseOutSine).Delay(delayTime)));
		_tweeners.Add(HOTween.To(ui.transform, durTime, new TweenParms().Prop(@"localPosition", posFinal).Ease(EaseType.EaseInSine).Delay(delayTime).OnComplete(delegate (TweenEvent p_callbackData)
		{
			
		})));

		// 2. 카드 반바퀴 돌림(스케일을 사용).
		_tweeners.Add(HOTween.To(ui.transform, _twRotationDuration*0.5f, new TweenParms().Prop(@"localScale", new Vector3(0,1,1)).Ease(EaseType.Linear).Delay(delayTime + _twDropDuration + _twGapAfterDrop).OnComplete(delegate (TweenEvent p_callbackData)
		{
			ui.Setup(cardId);

			_tweeners.Add(HOTween.To(ui.transform, _twRotationDuration * 0.5f, new TweenParms().Prop(@"localScale", new Vector3(1, 1, 1)).Ease(EaseType.Linear).Delay(0).OnComplete(delegate(TweenEvent ev)
			{
				if (onEnd != null)
					onEnd();
			})));
		})));
	}

	public void StartShowResultCards(CardId[] resultCards)
	{
		foreach (var cardUi in _cardUis)
		{
			if (resultCards.Contains(cardUi.CardId))
			{
				cardUi.SetLighten();
				_tweeners.Add(HOTween.To(cardUi.transform, 0.2f, new TweenParms().Prop(@"localScale", new Vector3(1.2f, 1.2f, 1)).Ease(EaseType.Linear)));
			}
			else
			{
				cardUi.SetDarken();
				_tweeners.Add(HOTween.To(cardUi.transform, 0.2f, new TweenParms().Prop(@"localScale", Vector3.one).Ease(EaseType.Linear)));
			}
		}
	}

	public void StopShowResultCards()
	{
		foreach (var cardUi in _cardUis)
		{
			cardUi.SetLighten();
			cardUi.transform.localScale = Vector3.one;
		}
	}
}
