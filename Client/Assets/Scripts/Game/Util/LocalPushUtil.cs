using UnityEngine;
using System.Collections;
using System;

public static class LocalPushUtil
{
	public enum ID
	{
		Test = 1,
		FreeGift = 2,
	}

	static void getPushText(ID id, out string title, out string body)
	{
		switch (id)
		{
			case ID.FreeGift:
				title = "FREE_GIFT_NOTIFICATION_TITLE";
				body = "FREE_GIFT_NOTIFICATION_MSG";
				break;
			case ID.Test:
				title = "TEST";
				body = "test";
				break;
			default:
				title = "title";
				body = "body";
				break;
		}
	}

	public static void Register(ID id, TimeSpan span)
	{
		string title, body;
		getPushText(id, out title, out body);
		Framework.Platform.LocalNotification.SendNotification((int)id, span, title, body, Color.blue);
	}

	public static void Cancel(ID id)
	{
		Framework.Platform.LocalNotification.CancelNotification((int)id);
	}

}
