using Game.Entity;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace Game.View.GUI
{
	public class ChatInputUi : UiCtrl
	{
		public UIInput _input;

		protected override void OnInit()
		{
			_input.isSelected = true;
		}
		protected override void OnClose()
		{
		}

		public void OnInputChange()
		{
		}

		public void OnInputSummit()
		{
			Close();

			string msg = _input.value.Trim();
			if (msg == string.Empty)
				return;
			NetSpeech net = new NetSpeech(0, msg);
			net.Send(() =>
			{
				if (RoomMainUi.Instance != null)
					RoomMainUi.Instance.OnResp_Speech(net.msg);
			});
		}
	}

}