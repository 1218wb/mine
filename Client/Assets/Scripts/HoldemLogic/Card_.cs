using HoldemLogic;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;

class Hand_ : Object, IComparable
{
	public override bool Equals(Object obj)
	{
		// Check for null values and compare run-time types.
		if (obj == null || GetType() != obj.GetType())
			return false;

		Hand_ h = (Hand_)obj;
		if (h.GetHashCode() != this.GetHashCode())
			return false;
		return (this.Quick.SequenceEqual(h.Quick));
	}
	public override int GetHashCode()
	{
		return Cards[0].Value ^ Cards[1].Value ^ Cards[2].Value ^ Cards[3].Value ^ Cards[4].Value;
	}
	public int CompareTo(Object obj)
	{
		if (obj == null) return 1;

		Hand_ other = obj as Hand_;
		if (other != null)
			return this.Score.CompareTo(other.Score);
		else
			throw new ArgumentException("Object is not a Hand");
	}
	public IEnumerable<int> Quick { get { return Cards.OrderBy(x => x.Value).Select(x => x.Value); } }
	public Int64 Score { get; private set; }
	//public String ScoreStr
	//{
	//	get { return Score.ToString("N0", new NumberFormatInfo { NumberGroupSizes = new[] { 2, }, }); }
	//}
	// x-55-44-33-22-11
	public List<CardId> Cards { get; private set; } // this is best 5 ONLY
	public HandRankType HandRank { get; private set; }
	public Hand_(List<CardId> cards, Int64 score, HandRankType handRank)
	{
		if (cards.Count != 5)
			throw new IndexOutOfRangeException("Must pass 5 cards");
		HashSet<CardId> hsCards = new HashSet<CardId>(cards);
		if (hsCards.Count != cards.Count)
			throw new IndexOutOfRangeException("Cards not unique");
		Score = score;
		Cards = cards;
		HandRank = handRank;
	}
	public Hand_(CardId[] CardArray, int counter)
	{
		// pass in 7 cards - get best 5 and score
		// all 7 should be unique

		if (CardArray.Length != 7)
			throw new IndexOutOfRangeException("Must pass 7 cards");
		HashSet<CardId> hsCards = new HashSet<CardId>(CardArray);
		if (hsCards.Count != CardArray.Length)
			throw new IndexOutOfRangeException("Cards not unique");

		if (counter == 0 || counter == 1)
		{
			//foreach (Card c in CardArray)
			//    Debug.WriteLine("rank {0}  suit {1}", c.Rank, c.Suit);
			//Debug.WriteLine("counter " + counter);
		}

		Score = 0;
		//Score r-55-44-33-22-11
		List<CardId> cards5 = new List<CardId>();
		HandRank = HandRankType.HighCard;

		bool haveStraight = false;
		bool haveFlush = false;
		bool haveStraightFlush = false;
		bool haveRoyalFlush = false;
		bool haveBoat = false;
		bool haveQuad = false;
		byte[] rankArray = new byte[13];
		byte[] rankCount = new byte[5];
		byte flushSuit;
		byte flushCount;
		//int counterStraightAndFlush = 0;
		//int straightCount = 0;
		bool haveAce = false;
		int straightCount2 = 0;
		byte? lastRank = null;
		CardId firstCard = null;

		foreach (CardId c in CardArray)
		{
			if (c.RankInt == -1 || c.RankInt > 13)
			{
				FrDebug.Log("Error");
			}

			rankArray[c.RankInt]++;
		}
		// this will build up the rank count 
		rankCount[0] = 0;  // none   - not used but it needs to be here to make this work
		rankCount[1] = 0;  // single - not used but it needs to be here to make this work
		rankCount[2] = 0;  // pair
		rankCount[3] = 0;  // trips
		rankCount[4] = 0;  // quad
		for (int c = 0; c <= 12; c++)
			rankCount[rankArray[c]]++;

		if (rankCount[4] == 1)
		{
			haveQuad = true;
			//need to get the quads and the largest 
			int highest = -1;
			for (byte i = 0; i < 13; i++)
			{
				if (rankArray[i] == 4)
				{
					foreach (CardId c in CardArray.Where(x => x.RankInt == i))
						cards5.Add(c);
				}
				else if (highest < i && rankArray[i] > 0)
					highest = i;
			}
			cards5.Add(CardArray.FirstOrDefault(x => x.RankInt == highest));
		}
		else if (rankCount[3] == 2 || (rankCount[3] == 1 && rankCount[2] > 0))  // with 7 could have two trips
		{
			haveBoat = true;
			byte highest = 0;
			for (byte i = 0; i < 13; i++)
			{
				if (rankArray[i] == 3 && highest < i)
					highest = i;
			}
			foreach (CardId c in CardArray.Where(x => x.RankInt == highest))
				cards5.Add(c);
			highest = 0;
			for (byte i = 0; i < 13; i++)
			{
				if (i == cards5[0].RankInt)
					continue;
				if (rankArray[i] >= 2 && highest < i)
					highest = i;
			}
			foreach (CardId c in CardArray.Where(x => x.RankInt == highest))
			{
				cards5.Add(c);
				if (cards5.Count == 5)
					break;
			}
		}

		if (!haveQuad && !haveBoat && rankCount[2] != 3)  // cannot make a straight or flush with a quad, boat, or 3 pair
		{
			// flush
			flushSuit = 0;
			for (byte f = 0; f <= 3; f++)
			{   // can only have one flush in 7 cards 
				if (haveFlush)
					break;
				flushCount = 0;
				for (int c = 0; c < 7; c++)
				{
					if (CardArray[c].SuitInt == f)
					{
						flushCount++;
						if (flushCount >= 5)
						{
							flushSuit = f;
							haveFlush = true;
							break;
						}
					}
				}
			}

			//straight
			//first ace high
			int highCard = -1;

			for (int s = 12; s >= 4; s--)
			{
				highCard = s;
				haveStraight = rankArray[s] > 0 &&
								rankArray[s - 1] > 0 &&
								rankArray[s - 2] > 0 &&
								rankArray[s - 3] > 0 &&
								rankArray[s - 4] > 0;
				if (haveStraight)
					break;
			}
			if (!haveStraight)
			{   /// ace as low
				haveStraight = rankArray[3] > 0 &&
								rankArray[2] > 0 &&
								rankArray[1] > 0 &&
								rankArray[0] > 0 &&
								rankArray[12] > 0;
				highCard = 3;
			}
			//if(haveStraight)
			//{
			//    cards5.Clear();
			//    cards5.Add(new Card(highCard));
			//}

			if (haveStraight && haveFlush)
			{   // now for the difficult task of straightFlush 
				// this is kind of expensive but at least it does hot happen a lot
				// note in 7 you could have gap and still have a straight xyxxxxx

				haveAce = false;
				straightCount2 = 0;
				lastRank = null;
				firstCard = null;
				cards5.Clear();
				foreach (CardId c in CardArray.Where(x => x.SuitInt == flushSuit).OrderByDescending(x => x.Rank))
				{
					if (c.RankInt == 12)
						haveAce = true;
					//Debug.WriteLine(c.Rank + " " + c.Suit);
					if (lastRank == null)
					{
						firstCard = c;
						cards5.Add(c);
					}
					else
					{
						if (c.RankInt == lastRank - 1)
						{
							cards5.Add(c);
							straightCount2++;
							if (straightCount2 == 4)  //the first card is not in the straightCount
							{
								if (firstCard.RankInt == 12)
									haveRoyalFlush = true;
								else
									haveStraightFlush = true;
								haveFlush = false;
								haveStraight = false;
								break;
							}
							else if (haveAce && straightCount2 == 3 && firstCard.RankInt == 3)
							{
								haveRoyalFlush = false;
								haveStraightFlush = true;
								haveStraight = false;
								haveFlush = false;
								cards5.Add(firstCard);
								break;
							}
						}
						else
						{
							//if (straightCount < 6)
							//    break;
							straightCount2 = 0;
							firstCard = c;
							cards5.Clear();
							cards5.Add(c);
						}
					}
					lastRank = (byte)c.RankInt;
				}
			}
			if (haveStraight && !haveFlush && !haveStraightFlush)
			{
				cards5.Clear();
				byte sLastRank = 0;
				foreach (CardId c in CardArray.Where(x => x.RankInt <= highCard).OrderByDescending(x => x.Rank))
				{
					if (c.RankInt != sLastRank)
						cards5.Add(c);
					sLastRank = (byte)c.RankInt;
					if (cards5.Count == 5)
						break;
				}
				if (highCard == 3)
					cards5.Add(CardArray.FirstOrDefault(x => x.RankInt == 12));
			}
			else if (haveFlush && !haveStraightFlush)
			{
				cards5.Clear();
				foreach (CardId c in CardArray.Where(x => x.SuitInt == flushSuit).OrderByDescending(x => x.Rank))
				{
					cards5.Add(c);
					if (cards5.Count == 5)
						break;
				}
			}
		}

		if (haveRoyalFlush)
		{
			HandRank = HandRankType.StraightFlush;
		}
		else if (haveStraightFlush)
		{
			HandRank = HandRankType.StraightFlush;
		}
		else if (haveQuad)
		{
			HandRank = HandRankType.FourOfAKind;
			//(I18N.Translate("HANDRANK_8"));
		}
		else if (haveBoat)
		{
			HandRank = HandRankType.FullHouse;
		}
		else if (haveFlush)
		{
			HandRank = HandRankType.Flush;
		}
		else if (haveStraight)
		{
			HandRank = HandRankType.Straight;
		}
		else if (rankCount[3] == 1)
		{
			HandRank = HandRankType.Trips;
			cards5.Clear();
			int pr = -1;
			for (int i = 0; i < 13; i++)
			{
				if (rankArray[i] == 3)
				{
					if (pr < i)
						pr = i;
				}
			}
			foreach (CardId c in CardArray.Where(x => x.RankInt == pr))
			{
				cards5.Add(c);
			}
			foreach (CardId c in CardArray.Where(x => x.RankInt != pr).OrderByDescending(x => x.RankInt))
			{
				cards5.Add(c);
				if (cards5.Count == 5)
					break;
			}
		}
		else if (rankCount[2] >= 2)  // with 7 could have 3 pairs
		{
			HandRank = HandRankType.TwoPair;
			cards5.Clear();
			int high = -1;
			int pr = -1;
			for (byte i = 0; i < 13; i++)
			{
				if (rankArray[i] == 2)
				{
					if (pr < i)
						pr = i;
				}
			}
			foreach (CardId c in CardArray.Where(x => x.RankInt == pr))
			{
				cards5.Add(c);
			}
			pr = -1;
			for (byte i = 0; i < 13; i++)
			{
				if (i == cards5[0].RankInt)
					continue;
				if (rankArray[i] == 2)
				{
					if (pr < i)
						pr = i;
				}
				else if (high < i && rankArray[i] > 0)
					high = i;
			}
			foreach (CardId c in CardArray.Where(x => x.RankInt == pr))
			{
				cards5.Add(c);
			}
			CardId last = CardArray.FirstOrDefault(x => x.RankInt == high);
			if (last == null)
				FrDebug.Error("twopr null");
			else
				cards5.Add(CardArray.FirstOrDefault(x => x.RankInt == high));
		}
		else if (rankCount[2] == 1)
		{
			HandRank = HandRankType.OnePair;
			int pr = -1;
			for (byte i = 0; i < 13; i++)
			{
				if (rankArray[i] == 2)
				{
					pr = i;
					foreach (CardId c in CardArray.Where(x => x.RankInt == i))
						cards5.Add(c);
				}
			}
			foreach (CardId c in CardArray.Where(x => x.RankInt != pr).OrderByDescending(x => x.Rank))
			{
				cards5.Add(c);
				if (cards5.Count == 5)
					break;
			}
		}
		else
		{
			HandRank = HandRankType.HighCard;
			foreach (CardId c in CardArray.OrderByDescending(x => x.Rank))
			{
				cards5.Add(c);
				if (cards5.Count == 5)
					break;
			}
		}
		Int64 int10zero = 10000000000;
		Score = int10zero * (int)HandRank;
		foreach (CardId c in cards5)
		{
			int10zero /= 100;
			if (c == null)
				FrDebug.Error("Error. counter=" + counter);
			else
				Score += int10zero * c.RankInt;
		}
		Cards = cards5;
	}
}