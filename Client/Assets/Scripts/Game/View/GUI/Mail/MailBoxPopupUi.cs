using Game.Entity;
using Protocol.Entities;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class MailBoxPopupUi : UiCtrl
{
	public UILabel _countDesc;
	public UIListView _listView;

	List<Mail> _mergedMails = new List<Mail>();

	protected override void OnInit()
	{

		Refresh();
	}

	protected override void OnClose()
	{

	}

	protected override void OnRefresh(int flags)
	{
		var mailMgr = MailManager.Instance;

		_mergedMails.Clear();
		_mergedMails.AddRange(mailMgr.PersonalMails);
		_mergedMails.AddRange(mailMgr.GlobalMails);
		_mergedMails.Sort((a, b) => {
			return b.SendTime.CompareTo(a.SendTime);
		});
		_listView.Init(_mergedMails.Count, onUpdateListEntryUi, null, onClickListEntryUi, flags==1 ? true : false);

		refreshCountDesc();
	}

	void onUpdateListEntryUi(GameObject go, int index)
	{
		var entryUi = go.GetComponent<MailEntryUi>();

		entryUi.Setup(_mergedMails[index], I18N.Translate(LC.GM), 1);
	}

	void onClickListEntryUi(GameObject go, int index)
	{
		switch(UISmartButton.current._btId)
		{
			case "Claim":
			case "Remove":
				var mail = _mergedMails[index];
				NetConsumeMail net = new NetConsumeMail(mail.Id, mail.Recipient == 0);
				net.Send(() =>
				{
					if (net.msg.Reward != null && net.msg.Reward.Cnt > 0)
						MsgBoxUi.Show(null, "Got Rewards:" + I18N.Number(net.msg.Reward.Cnt));

					SetNeedRefresh(1);
				});
				break;
		}
	}

	void refreshCountDesc()
	{
		var mailMgr = MailManager.Instance;

		_countDesc.text = string.Format(I18N.Translate(LC.RECEIVED_MAILS), mailMgr.NotiCnt);
	}
}

