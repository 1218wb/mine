using HoldemLogic;
using System.Collections;
using System.Collections.Generic;
using System.Text;
using UnityEngine;

namespace Game.View.GUI
{

	public class DevRoomMainUi : UiCtrlT<DevRoomMainUiParam>
	{
		public CardUi[] _communityCardUis;
		public UISmartButton _foldBt;
		public UISmartButton _checkBt;
		public UISmartButton _raiseBt;
		public UISmartButton _raise2xBt;
		public UISmartButton _raise4xBt;
		public UISmartButton _allInBt;
		public UIListView _msgListView;
		public UILabel _msgLineParser;
		public UILabel _totalPot;
		public UILabel[] _potDetails;
		public UILabel _status;
		public DevRoomPlayerUi[] _playerUis;


		GameRoom _room;

		Round _round = Round.Predeal;

		List<string> _msgList = new List<string>();

		protected override void OnInit()
		{
			_foldBt.SetClickHandler(OnClickActionBt); _foldBt.SetText("FOLD");
			_checkBt.SetClickHandler(OnClickActionBt); _checkBt.SetText("CHECK");
			_raiseBt.SetClickHandler(OnClickActionBt); _raiseBt.SetText("RAISE");
			_raise2xBt.SetClickHandler(OnClickActionBt); _raise2xBt.SetText("RAISE 2x");
			_raise4xBt.SetClickHandler(OnClickActionBt); _raise4xBt.SetText("RAISE 4x");
			_allInBt.SetClickHandler(OnClickActionBt); _allInBt.SetText("ALL IN");

			createRoom();

		}

		protected override void OnUpdate()
		{
		}

		protected override void OnClose()
		{
			GameRoomManager.Instance.RemoveRoom(_room);
		}

		public void OnClickReset()
		{
			_foldBt.buttonEnabled = true;
			_checkBt.buttonEnabled = true;
			_raiseBt.buttonEnabled = true;
			_raise2xBt.buttonEnabled = true;
			_raise4xBt.buttonEnabled = true;
			_allInBt.buttonEnabled = true;

			if (_room != null)
				GameRoomManager.Instance.RemoveRoom(_room);

			createRoom();
		}

		void createRoom()
		{
			_room = GameRoomManager.Instance.CreateRoom();
			_room.Init(new RoomContext() { DealerIdx = 0, HandCnt = 0, HandPreset = _uiParam.Preset }, _OnEvent);

			for (int i = 0; i < _playerUis.Length; i++)
			{
				_playerUis[i].Setup("Player" + (i + 1),
					(PlayerPositionType)i,
					_room.RoomCtx.HandPreset.HoleCards[i * 2 + 0],
					_room.RoomCtx.HandPreset.HoleCards[i * 2 + 1],
					_room.RoomCtx.HandPreset.Moneys[i]
					);
			}

			for (int i = 0; i < 5; i++)
			{
				_communityCardUis[i].Setup(_room.RoomCtx.HandPreset.CommCards[i]);
				_communityCardUis[i].Alpha = 0.5f;
			}
		}


		public void OnClickActionBt()
		{
			HandEngine engine = _room.HandEngine;
			var betMgr = engine.BetMgr;
			bool hasBet = betMgr.BetLevel > 0;
			long minRaise = betMgr.MinRaise;
			var seats = engine.Seats;
			int hero = engine.Hero;
			long heroChips = seats[hero].Chips;
			long commited = betMgr.committedThisRound[seats[hero].Name];
			long callAmount = betMgr.MostCommitted - betMgr.committedTotal[seats[hero].Name];

			if (UISmartButton.current == _foldBt)
				engine.AddAction(HandActionTypes.Fold, 0);

			if (UISmartButton.current == _checkBt)
			{
				if (hasBet)
					engine.AddAction(HandActionTypes.Call, minRaise - commited);
				else
					engine.AddAction(HandActionTypes.Check, 0);
			}

			long raise = minRaise;

			if (UISmartButton.current == _raiseBt)
				engine.AddAction(hasBet ? HandActionTypes.Raise : HandActionTypes.Bet, callAmount + raise);

			raise *= 2;
			if (UISmartButton.current == _raise2xBt)
				engine.AddAction(hasBet ? HandActionTypes.Raise : HandActionTypes.Bet, callAmount + raise);

			raise *= 2;
			if (UISmartButton.current == _raise4xBt)
				engine.AddAction(hasBet ? HandActionTypes.Raise : HandActionTypes.Bet, callAmount + raise);

			if (UISmartButton.current == _allInBt)
				engine.AddAction(hasBet ? HandActionTypes.Raise : HandActionTypes.Bet, heroChips);


		}

		void _DetermineActionBtEnablings()
		{
			if (_round == Round.Predeal)
			{

			}
		}

		void _AddMessage(string msg)
		{
			_msgLineParser.text = msg;
			string[] tokens = _msgLineParser.processedText.Split(new char[] { '\n' });
			foreach (string token in tokens)
				_msgList.Add(token);
			_msgListView.Init(_msgList.Count, _msgList.Count - 1, _OnUpdateMsgListEntryUi, null, null);
		}

		void _OnUpdateMsgListEntryUi(GameObject go, int index)
		{
			go.GetComponent<DevRoomMsgEntryUi>().Setup(_msgList[index]);
		}

		protected override void OnRefresh(int flags)
		{
			_RefreshWithRoomData();
		}

		void _RefreshWithRoomData()
		{
			HandEngine engine = _room.HandEngine;
			var potMgr = engine.PotMgr;
			var betMgr = engine.BetMgr;
			var history = engine.History;
			var seats = engine.Seats;
			int hero = engine.Hero;
			long heroChips = seats[hero].Chips;
			Round round = history.CurrentRound;
			long minRaise = betMgr.MinRaise;
			//long mostCommited = betMgr.MostCommitted;
			long commited = betMgr.committedThisRound[seats[hero].Name];
			long callAmount = betMgr.MostCommitted - betMgr.committedTotal[seats[hero].Name];

			// update comunity cards
			_communityCardUis[0].Alpha = _communityCardUis[1].Alpha = _communityCardUis[2].Alpha = round >= Round.Flop ? 1 : 0.5f;
			_communityCardUis[3].Alpha = round >= Round.Turn ? 1 : 0.5f;
			_communityCardUis[4].Alpha = round >= Round.River ? 1 : 0.5f;
			// update pots
			_totalPot.text = "$" + I18N.Number(engine.PotMgr.Total);
			for (int i = 0; i < potMgr.PotCount; i++)
			{
				var pot = potMgr.Pots[i];
				string s = string.Format("[{0}] [ffff00]{1}[-] [00ffff] For Players {2} {3} {4} {5} {6}",
					pot.Name, I18N.Number(pot.Size),
					pot.Eligible[0] ? "1" : string.Empty,
					pot.Eligible[1] ? "2" : string.Empty,
					pot.Eligible[2] ? "3" : string.Empty,
					pot.Eligible[3] ? "4" : string.Empty,
					pot.Eligible[4] ? "5" : string.Empty);
				_potDetails[i].text = s;
			}

			// highlight the player on his turn
			for (int i = 0; i < 5; i++)
			{
				_playerUis[i].SetHighlight(i == hero);
				_playerUis[i].SetDark(history.Folded[i]);
			}

			// update the player money
			for (int i = 0; i < 5; i++)
				_playerUis[i].SetMoneyDesc(string.Format("BuyIn:{0} Now:{1}", _uiParam.Preset.Moneys[i], seats[i].Chips));

			// show the misc 
			StringBuilder status = new StringBuilder();
			status.Append("NumPlayersIn:" + betMgr.In);
			status.Append("\nNumCanStillBet:" + betMgr.CanStillBet);
			status.Append("\nNumCalls:" + betMgr.NumberCalls);
			status.Append("\nBetLevel:" + betMgr.BetLevel);
			status.Append("\nMinRaise:$" + betMgr.MinRaise);
			status.Append("\nMostCommit:$" + betMgr.MostCommitted);
			_status.text = status.ToString();

			//// update buttons



			// check/call button
			if (betMgr.BetLevel == 0 || callAmount == 0)
			{
				_checkBt.buttonEnabled = true;
				_checkBt.SetText("CHECK");
			}
			else
			{
				bool hasMinChips = (heroChips >= callAmount);
				_checkBt.buttonEnabled = hasMinChips;
				_checkBt.SetText("CALL\n$" + callAmount);
			}

			// Bet/Raise button

			string action = (betMgr.BetLevel == 0) ? "BET" : "RAISE";
			long raise = minRaise;

			_raiseBt.SetText(action + "\n$" + (callAmount + raise));
			_raiseBt.buttonEnabled = heroChips >= (callAmount + raise);

			raise *= 2;
			_raise2xBt.SetText(action + " 2x\n$" + (callAmount + raise));
			_raise2xBt.buttonEnabled = heroChips >= (callAmount + raise);

			raise *= 2;
			_raise4xBt.SetText(action + " 4x\n$" + (callAmount + raise));
			_raise4xBt.buttonEnabled = heroChips >= (callAmount + raise);

			// all in button
			_allInBt.buttonEnabled = true;
			_allInBt.SetText("ALL IN\n$" + heroChips);

			// winners 
			if (history.CurrentRound == Round.Over)
			{
				_foldBt.buttonEnabled = false;
				_checkBt.buttonEnabled = false;
				_raiseBt.buttonEnabled = false;
				_raise2xBt.buttonEnabled = false;
				_raise4xBt.buttonEnabled = false;
				_allInBt.buttonEnabled = false;

				foreach (var winner in history.Winners)
				{
					int seatIdx = seats.FindIndex(seat => seat.Name == winner.Player);
					_playerUis[seatIdx].SetWinner("Winner! +$" + winner.Amount);
				}
			}

			// Hand type
			if (history.CurrentRound >= Round.Flop)
			{
				int numCards = 2 + (history.Flop == 0 ? 0 : 3) + (history.Turn == 0 ? 0 : 1) + (history.River == 0 ? 0 : 1);
				for (int i = 0; i < 5; i++)
				{
					HoldemHand.Hand.HandTypes handType = HoldemHand.Hand.EvaluateType(history.HoleCards[i] | history.Board, numCards);
					_playerUis[i].SetHandType(handType.ToString());
				}
			}
		}

		void _OnEvent(HoldemLogic.RoomEvent e)
		{
			_AddMessage(e.DebugMsg);

			HandEngine engine = _room.HandEngine;
			var potMgr = engine.PotMgr;
			var betMgr = engine.BetMgr;
			var history = engine.History;
			var seats = engine.Seats;

			if (history.CurrentRound == Round.Over)
			{
				_AddMessage("Winners:");
				foreach (var winner in history.Winners)
				{
					_AddMessage(winner.Player + " +$" + winner.Amount + " from " + winner.Pot);
				}
			}

			if (e.PostAction != null)
			{
				int seatIdx = seats.FindIndex(seat => seat.Name == e.PostAction.PlayerName);
				if (seatIdx != -1)
				{
					string msg = "" + e.PostAction.ActionType + " $" + e.PostAction.Amount;
					if (e.PostAction.AllIn)
						msg += "(AllIn)";
					_playerUis[seatIdx].SetLastAction(msg);
				}
			}

			SetNeedRefresh();

		}

	}

	public class DevRoomMainUiParam : UiParam
	{
		public HandPreset Preset;

		public DevRoomMainUiParam(HandPreset preset)
		{
			this.Preset = preset;
		}
	}
}