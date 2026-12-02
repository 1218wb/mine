using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;

namespace HoldemLogic
{
	public class BetManager
	{
		long minimumRaise;
		long mostCommitted;
		long smallBlind;
		long bigBlind;
		long ante;

		public Dictionary<string, long> committedTotal { get; private set; }
		public Dictionary<string, long> committedThisRound { get; private set; }
		public long TotalCommitedThisRound { get; private set; }
		public long TotalCommitedUpToLastRound { get; private set; }
		public Dictionary<string, HandActionTypes> lastActionThisRound { get; private set; }
		Dictionary<string, long> startingChips;
		BettingLimitType bs;

		int numberBlindsPosted;
		int numberAntesPosted;
		int numberPlayersIn;
		public int NumberCalls { get; private set; }
		int numberAllIns;
		int numberPlayersCanStillBet;
		int betLevel;
		int round;

		public long MostCommitted {  get { return mostCommitted;  } }

		public bool CheckRoundOver()
		{
			if ((numberPlayersCanStillBet <= 1 && numberAllIns == 0)
			|| (numberPlayersCanStillBet == NumberCalls && (NumberCalls > 0 || numberAllIns > 0)))
			{
				NumberCalls = 0;
				round++;
				string[] keys = committedThisRound.Keys.ToArray();
				foreach (var key in keys)
				{
					committedThisRound[key] = 0;
					lastActionThisRound[key] = HandActionTypes.None;
				}
				TotalCommitedUpToLastRound += TotalCommitedThisRound;
				TotalCommitedThisRound = 0;

				if (round == 1 || bs != BettingLimitType.Limit)
					minimumRaise = bigBlind;
				else
					minimumRaise = 2 * bigBlind;
				betLevel = 0;
				return true;
			}
			return false;
		}

		public int BetLevel
		{
			get { return betLevel; }
			set { betLevel = value; }
		}

		public long MinRaise
		{
			get { return minimumRaise; }
			set { minimumRaise = value; }
		}

		public int In
		{
			get { return numberPlayersIn; }
		}

		public int CanStillBet
		{
			get { return numberPlayersCanStillBet; }
		}

		public BetManager(Dictionary<string, long> namesToChips, BettingLimitType limitType,
		   long[] blinds, long ante)
		{
			round = 0;
			bs = limitType;
			numberBlindsPosted = 0;
			this.smallBlind = blinds.Length > 1 ? blinds[0] : -1;
			this.bigBlind = blinds.Length > 1 ? blinds[1] : blinds[0];
			this.ante = ante;
			this.minimumRaise = bigBlind;
			numberPlayersIn = namesToChips.Keys.Count;
			numberPlayersCanStillBet = numberPlayersIn;
			NumberCalls = 0;
			betLevel = 0;

			lastActionThisRound = new Dictionary<string, HandActionTypes>();
			committedThisRound = new Dictionary<string, long>();
			committedTotal = new Dictionary<string, long>();
			startingChips = new Dictionary<string, long>();

			foreach (string name in namesToChips.Keys)
			{
				lastActionThisRound[name] = HandActionTypes.None;
				committedTotal[name] = 0;
				committedThisRound[name] = 0;
				startingChips[name] = namesToChips[name];
			}
		}

		public HandAction GetValidatedAction(HandAction action)
		{
			switch (action.ActionType)
			{
				case HandActionTypes.PostAnte: return validatePostAnte(action);
				case HandActionTypes.PostSmallBlind: return validatePostSmallBlind(action);
				case HandActionTypes.PostBigBlind: return validatePostBigBlind(action);
				case HandActionTypes.Fold: return validateFold(action);
				case HandActionTypes.Check: return validateCheck(action);
				case HandActionTypes.Call: return validateCall(action);
				case HandActionTypes.Bet: return validateBet(action);
				case HandActionTypes.Raise: return validateRaise(action);
				default: return validateFold(action);
			}
		}

		private HandAction validatePostAnte(HandAction action)
		{
			if (ante <= 0 || numberAntesPosted > startingChips.Count)
				return validateFold(action);

			action.Amount = Math.Min(startingChips[action.PlayerName], ante);

			if (action.Amount + committedTotal[action.PlayerName] >= startingChips[action.PlayerName])
				return validateAllIn(action);

			return action;
		}

		private HandAction validatePostSmallBlind(HandAction action)
		{
			if (numberBlindsPosted > 0)
				return validateFold(action);

			if (smallBlind <= 0)
				return validatePostBigBlind(action);

			action.Amount = Math.Min(startingChips[action.PlayerName], smallBlind);
			action.ActionType = HandActionTypes.PostSmallBlind;

			if (action.Amount + committedTotal[action.PlayerName] >= startingChips[action.PlayerName])
				return validateAllIn(action);


			return action;
		}

		private HandAction validatePostBigBlind(HandAction action)
		{
			// if sb and bb have been posted
			if ((numberBlindsPosted >= 2)
				//if there is only 1 blind this hand, and it's already been posted
				|| (smallBlind <= 0 && numberBlindsPosted >= 1)
				//if there are 2 blinds this hand and sb hasn't posted yet
				|| (smallBlind > 0 && numberBlindsPosted < 1))
			{
				return validateFold(action);
			}
			action.ActionType = HandActionTypes.PostBigBlind;

			action.Amount = Math.Min(startingChips[action.PlayerName], bigBlind);

			if (action.Amount + committedTotal[action.PlayerName] >= startingChips[action.PlayerName])
				return validateAllIn(action);


			numberBlindsPosted++;
			return action;
		}

		private HandAction validateFold(HandAction action)
		{
			//We don't test if the player can check, that's up to the player to notice.
			//If you want to fold when you could check, that's your right.
			//
			//CORRECTION: I changed my mind. I think it's easier for a neural network
			//to learn if it doesn't have to worry about knowing that it should check
			//because no one has bet
			//if (committedTotal[action.PlayerName] >= mostCommitted)
			//	return validateCheck(action);

			action.Amount = 0;
			action.ActionType = HandActionTypes.Fold;
			return action;
		}

		private HandAction validateCheck(HandAction action)
		{
			if (committedTotal[action.PlayerName] < mostCommitted)//fold if you can't check
				return validateFold(action);

			action.ActionType = HandActionTypes.Check;
			action.Amount = 0;//just in case it's not set to 0 already.
			return action;
		}

		private HandAction validateCall(HandAction action)
		{
			if (committedTotal[action.PlayerName] >= mostCommitted)//check if you don't have to call anything
				return validateCheck(action);

			action.Amount = mostCommitted - committedTotal[action.PlayerName];

			if (action.Amount + committedTotal[action.PlayerName] >= startingChips[action.PlayerName])
				return validateAllIn(action);

			return action;
		}

		private HandAction validateAllIn(HandAction action)
		{
			//if (ActionType != ActionTypes.AllIn)
			//ActionType = ActionTypes.AllIn;
			if (!action.AllIn)
				action.AllIn = true;

			action.Amount = startingChips[action.PlayerName] - committedTotal[action.PlayerName];
			return action;
		}

		private HandAction validateBet(HandAction action)
		{
			//if someone has already bet, we have to raise.
			if (betLevel > 0)
				return validateRaise(action);

			if (action.ActionType != HandActionTypes.Bet)
				action.ActionType = HandActionTypes.Bet;

			//make sure a player is betting the minimum.
			long amt = Math.Max(action.Amount, MinRaise);

			//if the bet is larger than the player's remaining chips, change him to all-in.
			if (amt + mostCommitted >= startingChips[action.PlayerName])
			{
				//ActionType = ActionTypes.AllIn;
				action.AllIn = true;
				action.Amount = startingChips[action.PlayerName] - committedTotal[action.PlayerName];
				return action;
			}

			//if we're playing limit and the hand has been capped, we can only call.
			if (bs == BettingLimitType.Limit && betLevel >= 4)
			{
				action.ActionType = HandActionTypes.Call;
				action.Amount = mostCommitted - committedTotal[action.PlayerName];
				return action;
			}

			//if the bet's legit, just make sure the amount is legit, and return it.
			action.Amount = amt;
			return action;
		}

		private HandAction validateRaise(HandAction action)
		{
			//if someone has already bet, we have to raise.
			if (betLevel == 0)
				return validateBet(action);

			if (action.ActionType != HandActionTypes.Raise)
				action.ActionType = HandActionTypes.Raise;

			//make sure a player is raising the minimum.
			long amt = Math.Max(action.Amount,
								  mostCommitted - committedTotal[action.PlayerName] + minimumRaise);

			//if the bet is larger than the player's remaining chips, change him to all-in.
			if (amt + committedTotal[action.PlayerName] >= startingChips[action.PlayerName])
			{
				//ActionType = ActionTypes.AllIn;
				action.AllIn = true;
				action.Amount = startingChips[action.PlayerName] - committedTotal[action.PlayerName];
				return action;
			}

			//if we're playing limit and the hand has been capped, we can only call.
			if (bs == BettingLimitType.Limit && betLevel >= 4)
			{
				action.ActionType = HandActionTypes.Call;
				action.Amount = mostCommitted - committedTotal[action.PlayerName];
				return action;
			}

			//if the raise is legit, just make sure the amount is legit, and return it.
			action.Amount = amt;
			return action;
		}

		/// <summary>
		/// Updates the information about the current betting scenario.
		/// </summary>
		/// <param name="action">The validated action the player is taking</param>
		public void Commit(HandAction action)
		{
			long amt = action.Amount;
			string name = action.PlayerName;

			lastActionThisRound[name] = action.ActionType;

			//Handle all-in cases
			if (action.AllIn)
			{
				committedTotal[name] += amt;
				committedThisRound[name] += amt;
				TotalCommitedThisRound += amt;
				long total = committedTotal[name];
				if (total > mostCommitted)//if the all-in is a raise
				{
					mostCommitted = committedTotal[name];
					betLevel++;
					minimumRaise = Math.Max(committedTotal[name] - mostCommitted, minimumRaise);
					NumberCalls = 0;
					numberAllIns++;
					numberPlayersCanStillBet--;
				}
				else//else the all-in is a short stack who just calls off his stack
				{
					numberAllIns++;
					numberPlayersCanStillBet--;
				}
				return;
			}

			switch (action.ActionType)
			{
				case HandActionTypes.PostAnte:
					{
						committedTotal[name] += amt;
						committedThisRound[name] += amt;
						TotalCommitedThisRound += amt;
						long total = committedTotal[name];
						numberAntesPosted++;
						if (mostCommitted < total)
						{
							mostCommitted = total;
						}
					}
					break;
				case HandActionTypes.PostSmallBlind:
					{
						committedTotal[name] += amt;
						committedThisRound[name] += amt;
						TotalCommitedThisRound += amt;
						long total = committedTotal[name];
						numberBlindsPosted++;
						if (mostCommitted < total)
						{
							mostCommitted = total;
						}
					}
					break;
				case HandActionTypes.PostBigBlind:
					{
						committedTotal[name] += amt;
						committedThisRound[name] += amt;
						TotalCommitedThisRound += amt;
						long total = committedTotal[name];
						numberBlindsPosted++;
						if (mostCommitted < total)
						{
							mostCommitted = total;
						}
						betLevel++;
					}
					break;
				case HandActionTypes.Fold:
					{
						numberPlayersIn--;
						numberPlayersCanStillBet--;
					}
					break;
				case HandActionTypes.Check:
					{
						NumberCalls++;
					}
					break;
				case HandActionTypes.Call:
					{
						committedTotal[name] += amt;
						committedThisRound[name] += amt;
						TotalCommitedThisRound += amt;
						NumberCalls++;

					}
					break;
				case HandActionTypes.Bet:
					{
						committedTotal[name] += amt;
						committedThisRound[name] += amt;
						TotalCommitedThisRound += amt;
						mostCommitted = committedTotal[name];
						betLevel++;
						minimumRaise = amt;
						NumberCalls = 1;//technically, the player has called his own bet.
					}
					break;
				case HandActionTypes.Raise:
					{
						committedTotal[name] += amt;
						committedThisRound[name] += amt;
						TotalCommitedThisRound += amt;
						minimumRaise = committedTotal[name] - mostCommitted;
						mostCommitted = committedTotal[name];
						betLevel++;
						NumberCalls = 1;//technically, the player has called his own bet.
					}
					break;
				default:
					break;
			}
		}

		//public int GetPlayerMoneyToCall(string name)
		//{
		//		var temp = this.CurrentMaxBet - this.MyMoneyInTheRound;
		//		if (temp >= this.MoneyLeft)
		//		{
		//			// The player does not have enough money to make a full call
		//			return this.MoneyLeft;
		//		}
		//		else
		//		{
		//			return temp;
		//		}
		//}
	}


}
