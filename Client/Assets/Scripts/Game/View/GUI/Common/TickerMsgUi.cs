using Game.Entity;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class TickerMsgUi : UiCtrl
{
	public UILabel _msg;
	public TweenAlpha _tweenAlpha;
	public TweenPosition _tweenPosition;
	public float _scrollSpeed;

	static TickerMsgUi Instance;

	protected override void OnTest()
	{
		var status = TickerManager.Instance.Status;
		status.TimeFrom = (System.DateTime.Now + System.TimeSpan.FromSeconds(4)).Ticks;
		status.TimeTo = (System.DateTime.Now + System.TimeSpan.FromSeconds(10)).Ticks;
		status.Message = "This is a ticker message.";
		OnTickerModified();
	}

	protected override void OnInit()
	{
		Instance = this;
	}
	protected override void OnClose()
	{
		Instance = null;
	}

	protected override void OnUpdate()
	{
		//_scrollView.transform.localPosition = _scrollView.transform.localPosition + new Vector3(Time.deltaTime * _scrollSpeed, 0, 0);
	}

	public void OnTickerModified()
	{
		var status = TickerManager.Instance.Status;
		if (TickerMsgUi.IsInTime(status))
		{
			_msg.text = status.Message;

			_tweenPosition.to = new Vector3(-500-_msg.width, 0, 0);
			_tweenPosition.duration = (1000 + _msg.width) / Mathf.Max(0.01f, _scrollSpeed);
		}
		else
		{
			_tweenAlpha.onFinished.Add(new EventDelegate(delegate ()
			{
				Close();
			}));
			_tweenAlpha.PlayReverse();
		}
	}

	public static void OnStaticTickerModified()
	{

		if(!Instance && TickerMsgUi.IsInTime(TickerManager.Instance.Status))
			GuiManager.Instance.LoadStaticUi(UiId.TickerMsgUi);

		if(Instance)
			Instance.OnTickerModified();
	}

	public static bool IsInTime(Protocol.Entities.TickerStatus status)
	{
		System.DateTime curTime = ServerClock.Time;
		return (status.TimeFrom < curTime.Ticks && curTime.Ticks < status.TimeTo && !string.IsNullOrEmpty(status.Message));
	}
}
