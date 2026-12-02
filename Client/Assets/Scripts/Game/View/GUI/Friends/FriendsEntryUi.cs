using Game.View;
using Protocol.Entities;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class FriendsEntryUi : UIListEntry
{
	public UITexture _avartar;
	public UILabel _nickname;
	public UILabel _giftDay;
	public UILabel _giftTime;
	public UISmartButton _collectBt;

	long _portraitNoOrFbUserId;

	public void Setup(FriendInfo info, string btSprite = null, string btLabel = null)
	{
		_portraitNoOrFbUserId = info.PortraitEx;

		PortraitTextureCache.Instance.OnPortraitLoad -= onPortraitLoad;
		PortraitTextureCache.Instance.OnPortraitLoad += onPortraitLoad;
		Texture2D tex = PortraitTextureCache.Instance.LoadPortraitAsync(info.PortraitEx, false);
		_avartar.mainTexture = tex;

		_nickname.text = info.Nickname;
		if (_giftDay)
			_giftDay.text = info.GiftTime == 0 ? "-" : DateUtil.ToDaysAgoString(new System.TimeSpan(ServerClock.Time.Ticks - info.GiftTime));
		if (_giftTime)
			_giftTime.text = info.LoginTime == 0 ? "-" : (new System.DateTime(info.LoginTime) - ServerClock.UtcOffset).ToString("yyyy.M.d UTC HH:mm");
		if (_collectBt)
		{
			_collectBt._frame.spriteName = btSprite;
			_collectBt._label.text = btLabel;
		}

	}

	private void OnDestroy()
	{
		PortraitTextureCache.Instance.OnPortraitLoad -= onPortraitLoad;
	}

	void onPortraitLoad(long portraitNoOrFbUserId, Texture2D tex, bool bigSize)
	{
		if (_portraitNoOrFbUserId == portraitNoOrFbUserId && !bigSize)
			_avartar.mainTexture = tex;
	}
}
