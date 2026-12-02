using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;

namespace RoomServer.HoldemLogic
{
	public class HandHistory : IComparable<HandHistory>
	{
		private ulong handNumber;
		private uint button;
		private long stakes;
		private long smallBlind;
		private long bigBlind;
		private long[] allBlinds;
		private long ante;
		private long pot;
		private string tableName;
		private string site;
		private ulong[] hc;
		public int[] _BoardCardIds = { -1, -1, -1, -1, -1 };
		public int[][] _HandCardIds = new int[5][];
		private ulong flop;
		private ulong turn;
		private ulong river;
		private BettingLimitType bs;
		private List<Action> predealActions;
		private List<Action> preflopActions;
		private List<Action> flopActions;
		private List<Action> turnActions;
		private List<Action> riverActions;
		private List<Winner> winners;
		private List<Winner> mergedWinners;
		private Worker[] players;
		private long[] startingChips;
		private int maxPlayersPerTable;
		private ulong dealtCards;

		#region Properties
		public int CurrentBetLevel { get; set; }
		public Round CurrentRound { get; set; }

		public List<Action> CurrentActions
		{
			get
			{
				switch (CurrentRound)
				{
					case Round.Predeal: return PredealActions;
					case Round.Preflop: return PreflopActions;
					case Round.Flop: return FlopActions;
					case Round.Turn: return TurnActions;
					case Round.River: return RiverActions;
					default: break;
				}
				return null;
			}
		}

		public ulong Board
		{
			get { return flop | turn | river; }
		}

		public long[] AllBlinds
		{
			get { return allBlinds; }
			set { allBlinds = value; }
		}


		public ulong DealtCards
		{
			get { return dealtCards; }
			set { dealtCards = value; }
		}


		public ulong Flop
		{
			get { return flop; }
			set { flop = value;
				if (value > 0)
				{
					var array = Util.CardBitsToArray(value);
					_BoardCardIds[0] = array[0];
					_BoardCardIds[1] = array[1];
					_BoardCardIds[2] = array[2];
				}
			}
		}
		
		public ulong Turn
		{
			get { return turn; }
			set { turn = value; if(value > 0) _BoardCardIds[3] = Util.ExtractCardIds(value, 0);  }
		}

		public ulong River
		{
			get { return river; }
			set { river = value; if (value > 0) _BoardCardIds[4] = Util.ExtractCardIds(value, 0); }
		}

		public List<Winner> Winners
		{
			get { return winners; }
			set { winners = value; }
		}

		public List<Winner> MergedWinners
		{
			get { return mergedWinners; }
			set { mergedWinners = value; }
		}

		public List<Action> PredealActions
		{
			get { return predealActions; }
			set { predealActions = value; }
		}

		public List<Action> PreflopActions
		{
			get { return preflopActions; }
			set { preflopActions = value; }
		}
		public List<Action> FlopActions
		{
			get { return flopActions; }
			set { flopActions = value; }
		}

		public List<Action> TurnActions
		{
			get { return turnActions; }
			set { turnActions = value; }
		}

		public List<Action> RiverActions
		{
			get { return riverActions; }
			set { riverActions = value; }
		}

		public long[] StartingChips
		{
			get { return startingChips; }
			set { startingChips = value; }
		}

		public Worker[] Workers
		{
			get { return players; }
			set { players = value; }
		}

		public int MaxPlayersPerTable
		{
			get { return maxPlayersPerTable; }
			set { maxPlayersPerTable = value; }
		}

		public string Site
		{
			get { return site; }
			set { site = value; }
		}

		public string TableName
		{
			get { return tableName; }
			set { tableName = value; }
		}

		public long Stakes
		{
			get { return stakes; }
			set { stakes = value; }
		}

		public long Pot
		{
			get { return pot; }
			set { pot = value; }
		}

		public BettingLimitType BettingStructure
		{
			get { return bs; }
			set { bs = value; }
		}

		public ulong[] HoleCards
		{
			get { return hc; }
			set
			{
				hc = value;
				for (int i = 0; i < value.Length; i++)
					_HandCardIds[i] = Util.CardBitsToArray(value[i]);

			}
		}

		public long Ante
		{
			get { return ante; }
			set { ante = value; }
		}

		public long BigBlind
		{
			get { return bigBlind; }
			set { bigBlind = value; }
		}


		public long SmallBlind
		{
			get { return smallBlind; }
			set { smallBlind = value; }
		}

		public uint Button
		{
			get { return button; }
			set { button = value; }
		}


		public ulong HandNumber
		{
			get { return handNumber; }
			set { handNumber = value; }
		}
		public bool[] Folded { get; set; }
		public bool[] AllIn { get; set; }
		public uint[] Scores { get; set; }
		public bool ShowDown { get; set; }

		/// <summary>
		/// The index of the player who has to act currently
		/// </summary>
		public int Hero { get; set; }
		#endregion

		#region Constructors
		public HandHistory(Worker[] players, ulong handNumber, uint button, long[] blinds, long ante, BettingLimitType bs)
		{
			this.button = button;
			predealActions = new List<Action>();
			preflopActions = new List<Action>();
			flopActions = new List<Action>();
			turnActions = new List<Action>();
			riverActions = new List<Action>();
			Folded = new bool[players.Length];
			AllIn = new bool[players.Length];
			Scores = new uint[players.Length];
			this.players = players;
			hc = new ulong[players.Length];
			startingChips = new long[players.Length];
			for (int i = 0; i < startingChips.Length; i++)
				startingChips[i] = players[i].Money;

			this.handNumber = handNumber;
			switch (blinds.Length)
			{
				case 1:
					this.bigBlind = blinds[0];
					break;

				case 2:
					this.smallBlind = blinds[0];
					this.bigBlind = blinds[1];
					break;
				default:
					break;
			}

			this.ante = ante;
			BettingStructure = bs;
			allBlinds = blinds;
			site = "SimulatedPokerSite";
			CurrentRound = Round.Predeal;
			CurrentBetLevel = 1;
		}
		#endregion

		public int CompareTo(HandHistory hand)
		{
			if (handNumber > hand.handNumber)
			{
				return 1;
			}
			if (handNumber < hand.handNumber)
			{
				return -1;
			}
			return 0;
		}
	}
}
