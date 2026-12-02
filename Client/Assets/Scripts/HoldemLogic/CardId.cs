using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;

namespace HoldemLogic
{

	public class CardId : IEquatable<CardId>, IFormattable
	{
		int _value;

		public int RankInt;
		public int SuitInt;

		public static readonly CardId Invalid = new CardId(-1);

		public CardId(int value)
		{
			_value = value;
			this.RankInt = (_value % 13);
			this.SuitInt = (_value / 13);
		}
		public CardId(int suit, int rank)
		{
			_value = suit * 13 + rank;
			this.RankInt = rank;
			this.SuitInt = suit;
		}
		public CardId(CardSuitType suit, CardRankType rank)
		{
			_value = (int)suit * 13 + (int)rank;
			this.RankInt = (int)rank;
			this.SuitInt = (int)suit;
		}

		public int Value { get { return _value; } }

		public CardRankType Rank  { get { return (CardRankType)this.RankInt; } }

		public CardSuitType Suit { get { return (CardSuitType)this.SuitInt; } }

		public ulong ToBit() { return HandUtil.CardArrayToBits(_value); }

		#region operators, overrides, interface implementations
		public static implicit operator CardId(int value)
		{
			return new CardId(value);
		}

		public static implicit operator int(CardId val)
		{
			return val._value;
		}

		public override bool Equals(object obj)
		{
			if (!(obj is CardId))
				return false;
			return Equals((CardId)obj);
		}

		public bool Equals(CardId obj)
		{
			return _value == obj._value;
		}

		public override int GetHashCode()
		{
			return _value;
		}

		public static bool operator ==(CardId a, CardId b)
		{
			return a.Equals(b);
		}
		public static bool operator !=(CardId a, CardId b)
		{
			return !a.Equals(b);
		}

		public override string ToString()
		{
			return _value.ToString();
		}

		public string ToString(string format)
		{
			return _value.ToString(format);
		}

		public string ToString(IFormatProvider provider)
		{
			return _value.ToString(provider);
		}

		public string ToString(string format, IFormatProvider provider)
		{
			return _value.ToString(format, provider);
		}

		//! @endcond
		#endregion

	}

}