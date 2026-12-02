using Basis.CDB;
using Game.Entity;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace Game.View.GUI
{
	public class ChatMenuPopupUi : MonoBehaviour {

		public UIListView _macroListView;

		List<ChatDef> _sortedChatDefs;

		public void Setup()
		{
			_sortedChatDefs = new List<ChatDef>(ChatCDB.Instance.GetAllDefs());
			_sortedChatDefs.Sort((a, b) => { return a.SortNo.CompareTo(b.SortNo); });
			_macroListView.Init(_sortedChatDefs.Count, onUpdateMacroEntryUi, null, onClickMacroEntryUi, false);
		}

		void onUpdateMacroEntryUi(GameObject go, int index)
		{
			ChatDef def = _sortedChatDefs[index];
			go.GetComponent<ChatMacroEntryUi>().Setup(def.Message);
		}

		void onClickMacroEntryUi(GameObject go, int index)
		{
			gameObject.SetActiveEx(false);

			int macroId = _sortedChatDefs[index].Id;
			NetSpeech net = new NetSpeech(macroId, string.Empty);
			net.Send(() =>
			{
				if (RoomMainUi.Instance != null)
					RoomMainUi.Instance.OnResp_Speech(net.msg);
			});
		}

		public void OnClickManual()
		{
			gameObject.SetActiveEx(false);

			GuiManager.Instance.ShowPopup(UiId.ChatInputUi, null);
		}
	}
}