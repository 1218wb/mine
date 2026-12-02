using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace Game.View.GUI
{

	public class DevRoomPlayerUi : MonoBehaviour
	{
		public CardUi[] _cardUis;
		public UILabel _playerName;
		public UILabel _positionLabel;
		public UILabel _moneyDesc;
		public UILabel _lastAction;
		public UILabel _winner;
		public UILabel _handType;
		public UIWidget _highlight;

		double _origMoney;
		double _currMoney;

		private void Awake()
		{
			_FixCardDepth();
			_lastAction.text = string.Empty;
			_moneyDesc.text = string.Empty;
			_handType.gameObject.SetActive(false);
			_winner.gameObject.SetActive(false);

		}

		[ContextMenu("Fix CardUi Depth")]
		void _FixCardDepth()
		{
			UIWidget[] widgets0 = _cardUis[0].GetComponentsInChildren<UIWidget>(true);
			UIWidget[] widgets1 = _cardUis[1].GetComponentsInChildren<UIWidget>(true);
			for (int i = 0; i < widgets0.Length; i++)
				widgets1[i].depth = widgets0[i].depth + 100;
		}

		public void SetHighlight(bool state)
		{
			_highlight.gameObject.SetActive(state);
		}

		public void SetLastAction(string text)
		{
			_lastAction.text = text;
		}

		public void SetMoneyDesc(string text)
		{
			_moneyDesc.text = text;
		}

		public void SetDark(bool state)
		{
			foreach (var ui in _cardUis)
				ui.Color = state ? new Color(0.5f, 0.5f, 0.5f) : Color.white;
		}

		public void SetWinner(string text)
		{
			_winner.gameObject.SetActive(true);
			_winner.text = text;
		}

		public void SetHandType(string text)
		{
			_handType.gameObject.SetActive(true);
			_handType.text = text;
		}

		public void Setup(string name, PlayerPositionType posType, int holeCard0, int holeCard1, double money)
		{
			_lastAction.text = string.Empty;
			_playerName.text = name;
			_winner.gameObject.SetActive(false);
			_handType.gameObject.SetActive(false);
			SetDark(false);

			switch (posType)
			{
				default:
					_positionLabel.gameObject.SetActive(false);
					break;
				case PlayerPositionType.Dealer:
					_positionLabel.gameObject.SetActive(true);
					_positionLabel.text = "D";
					_positionLabel.color = Color.yellow;
					break;
				case PlayerPositionType.SB:
					_positionLabel.gameObject.SetActive(true);
					_positionLabel.text = "SB";
					_positionLabel.color = new Color(0, 1, 1);
					break;
				case PlayerPositionType.BB:
					_positionLabel.gameObject.SetActive(true);
					_positionLabel.text = "D";
					_positionLabel.text = "BB";
					_positionLabel.color = new Color(1, 0, 1);
					break;
			}

			_cardUis[0].Setup(holeCard0);
			_cardUis[1].Setup(holeCard1);
			_origMoney = money;
			_currMoney = money;

			_RefreshMoneyDesc();
		}

		void _RefreshMoneyDesc()
		{
			_moneyDesc.text = "BuyIn:" + _origMoney + " Now:" + _currMoney;
		}
	}

}