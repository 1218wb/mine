using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;

namespace HoldemLogic
{
	public class HandAction : IEquatable<HandAction>
	{
		#region Member Variables
		public int PlayerNo { get; private set; }
		string playerName;
		HandActionTypes type;
		long amount;
		bool allIn = false;
		#endregion

		public string PlayerName
		{
			get
			{
				return playerName;
			}
			set
			{
				playerName = value;
			}
		}

		public HandActionTypes ActionType
		{
			get
			{
				return type;
			}
			set
			{
				type = value;
			}
		}

		public long Amount
		{
			get
			{
				return amount;
			}
			set
			{
				amount = value;
			}
		}


		public bool AllIn
		{
			get { return allIn; }
			set { allIn = value; }
		}

		public HandAction()
		{
			playerName = "";
			type = HandActionTypes.None;
			amount = 0;
		}

		public HandAction(int playerNo, string name, HandActionTypes type)
		{
			this.PlayerNo = playerNo;
			this.playerName = name;
			this.type = type;
			amount = 0;
		}

		public HandAction(int playerNo, string name, HandActionTypes type, long amount)
		{
			this.PlayerNo = playerNo;
			this.playerName = name;
			this.type = type;
			this.amount = amount;
		}

		public HandAction(int playerNo, string name, HandActionTypes type, long amount, bool allIn)
		{
			this.PlayerNo = playerNo;
			this.playerName = name;
			this.type = type;
			this.amount = amount;
			this.allIn = allIn;
		}

		public bool Equals(HandAction a)
		{
			return ActionType == a.ActionType && PlayerName.CompareTo(a.PlayerName) == 0;
		}

		public override string ToString()
		{
			StringBuilder result = new StringBuilder();
			result.Append(playerName + ": ");
			switch (type)
			{
				case HandActionTypes.PostAnte:
					result.Append("posts the ante $" + amount);
					break;
				case HandActionTypes.PostSmallBlind:
					result.Append("posts small blind [$" + amount + "]");
					break;
				case HandActionTypes.PostBigBlind:
					result.Append("posts big blind [$" + amount + "]");
					break;
				case HandActionTypes.Fold:
					result.Append("folds");
					break;
				case HandActionTypes.Check:
					result.Append("checks");
					break;
				case HandActionTypes.Call:
					result.Append("calls [$" + amount + "]");
					break;
				case HandActionTypes.Bet:
					result.Append("bets [$" + amount + "]");
					break;
				case HandActionTypes.Raise:
					result.Append("raises [$" + amount + "]");
					break;
			}

			if (allIn)
				result.Append(" and is all-In.");

			return result.ToString();
		}

		public string ToNoDollarSignString()
		{
			StringBuilder result = new StringBuilder();
			result.Append(playerName + ": ");
			switch (type)
			{
				case HandActionTypes.PostAnte:
					result.Append("posts the ante " + amount);
					break;
				case HandActionTypes.PostSmallBlind:
					result.Append("posts small blind [" + amount + "]");
					break;
				case HandActionTypes.PostBigBlind:
					result.Append("posts big blind [" + amount + "]");
					break;
				case HandActionTypes.Fold:
					result.Append("folds");
					break;
				case HandActionTypes.Check:
					result.Append("checks");
					break;
				case HandActionTypes.Call:
					result.Append("calls [" + amount + "]");
					break;
				case HandActionTypes.Bet:
					result.Append("bets [" + amount + "]");
					break;
				case HandActionTypes.Raise:
					result.Append("raises [" + amount + "]");
					break;
			}

			if (allIn)
				result.Append(" and is all-In.");

			return result.ToString();
		}
	}
}
