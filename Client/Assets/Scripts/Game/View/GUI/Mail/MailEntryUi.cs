using Basis.CDB;
using Game.View;
using Protocol.Entities;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class MailEntryUi : UIListEntry
{
	public UITexture _avartar;
	public UILabel _nickname;
	public UILabel _remainTime;
	public UILabel _msg;
	public UILabel _rewardCnt;
	public GameObject _claimBtGo;
	public GameObject _removeBtGo;
	public GameObject _rewardUiGo;

	long _portraitEx;

	public void Setup(Mail mail, string nickname, long portraitEx)
	{
		_nickname.text = nickname;

		_portraitEx = portraitEx;

		PortraitTextureCache.Instance.OnPortraitLoad -= onPortraitLoad;
		PortraitTextureCache.Instance.OnPortraitLoad += onPortraitLoad;
		Texture2D tex = PortraitTextureCache.Instance.LoadPortraitAsync(portraitEx, false);
		_avartar.mainTexture = tex;

		_msg.text = mail.Msg;
		_rewardCnt.text = "$" + mail.RewardCnt.ToMoneyString();

		long tickLeft = mail.SendTime + MiscCDB.Instance.MailExpirationDays * System.TimeSpan.TicksPerDay - ServerClock.Time.Ticks;
		_remainTime.text = DateUtil.FormatTimeLeft_Smart(tickLeft);

		_claimBtGo.SetActiveEx(mail.RewardCnt > 0);
		_removeBtGo.SetActiveEx(mail.RewardCnt == 0);
		_rewardUiGo.SetActiveEx(mail.RewardCnt > 0);
	}

	private void OnDestroy()
	{
		PortraitTextureCache.Instance.OnPortraitLoad -= onPortraitLoad;
	}

	void onPortraitLoad(long portraitNoOrFbUserId, Texture2D tex, bool bigSize)
	{
		if (_portraitEx == portraitNoOrFbUserId)
			_avartar.mainTexture = tex;
	}
}
