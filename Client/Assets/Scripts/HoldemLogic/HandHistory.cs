using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;

namespace HoldemLogic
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
		private ulong flop;
		private ulong turn;
		private ulong river;
		private BettingLimitType bs;
		private List<HandAction> predealActions;
		private List<HandAction> preflopActions;
		private List<HandAction> flopActions;
		private List<HandAction> turnActions;
		private List<HandAction> riverActions;
		private List<Winner> winners;
		private Player[] players;
		private long[] startingChips;
		private int maxPlayersPerTable;
		private ulong dealtCards;

		#region Properties
		public int CurrentBetLevel { get; set; }
		public Round CurrentRound { get; set; }

		public List<HandAction> CurrentActions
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
			set { flop = value; }
		}

		public ulong Turn
		{
			get { return turn; }
			set { turn = value; }
		}

		public ulong River
		{
			get { return river; }
			set { river = value; }
		}

		public List<Winner> Winners
		{
			get { return winners; }
			set { winners = value; }
		}

		public List<HandAction> PredealActions
		{
			get { return predealActions; }
			set { predealActions = value; }
		}

		public List<HandAction> PreflopActions
		{
			get { return preflopActions; }
			set { preflopActions = value; }
		}
		public List<HandAction> FlopActions
		{
			get { return flopActions; }
			set { flopActions = value; }
		}

		public List<HandAction> TurnActions
		{
			get { return turnActions; }
			set { turnActions = value; }
		}

		public List<HandAction> RiverActions
		{
			get { return riverActions; }
			set { riverActions = value; }
		}

		public long[] StartingChips
		{
			get { return startingChips; }
			set { startingChips = value; }
		}

		public Player[] Players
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
			set { hc = value; }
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
		public bool ShowDown { get; set; }

		/// <summary>
		/// The index of the player who has to act currently
		/// </summary>
		public int Hero { get; set; }
		#endregion

		#region Constructors
		public HandHistory(Player[] players, ulong handNumber, uint button, long[] blinds, long ante, BettingLimitType bs)
		{
			this.button = button;
			predealActions = new List<HandAction>();
			preflopActions = new List<HandAction>();
			flopActions = new List<HandAction>();
			turnActions = new List<HandAction>();
			riverActions = new List<HandAction>();
			Folded = new bool[players.Length];
			AllIn = new bool[players.Length];
			this.players = players;
			hc = new ulong[players.Length];
			startingChips = new long[players.Length];
			for (int i = 0; i < startingChips.Length; i++)
				startingChips[i] = players[i].Chips;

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
