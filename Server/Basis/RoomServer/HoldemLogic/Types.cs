using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;

namespace RoomServer.HoldemLogic
{
	public enum HandRankType
	{
		HighCard = 0,
		OnePair = 1,
		TwoPair = 2,
		Trips = 3,
		Straight = 4,
		Flush = 5,
		FullHouse = 6,
		FourOfAKind = 7,
		StraightFlush = 8,
		RoyalFlush = 9,
	}

	public enum CardRankType
	{
		Two = 0,
		Three = 1,
		Four = 2,
		Five = 3,
		Six = 4,
		Seven = 5,
		Eight = 6,
		Nine = 7,
		Ten = 8,
		Jack = 9,
		Queen = 10,
		King = 11,
		Ace = 12,
		NumOfTypes,
	}

	public enum CardSuitType
	{
		Club = 0,
		Diamond = 1,
		Heart = 2,
		Spade = 3,
		NumOfTypes,
	}

	public enum GameRoundType
	{
		PreFlop = 0,
		Flop = 1,
		Turn = 2,
		River = 3
	}

	public enum Round
	{
		Predeal,
		Preflop,
		Flop,
		Turn,
		River,
		Over
	}

	public enum HandActionTypes
	{
		None,
		PostAnte,
		PostSmallBlind,
		PostBigBlind,
		Fold,
		Check,
		Call,
		Bet,
		Raise
	}

	public enum BettingLimitType
	{
		None,
		Limit,
		PotLimit,
		NoLimit
	}
}
