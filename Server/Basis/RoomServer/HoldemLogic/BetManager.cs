using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Linq;
using System.Text;

namespace RoomServer.HoldemLogic
{
	public class BetManager
	{
		long minimumRaise;
		long mostCommitted;
		long smallBlind;
		long bigBlind;
		long ante;

		public List<long> committedTotal { get; private set; }
		public List<long> committedThisRound { get; private set; }
		public long TotalCommitedThisRound { get; private set; }
		public long TotalCommitedUpToLastRound { get; private set; }
		public List<HandActionTypes> lastActionThisRound { get; private set; }
		List<long> startingChips;
		BettingLimitType bs;

		int numberBlindsPosted;
		int numberAntesPosted;
		int numberPlayersIn;
		public int NumberCalls { get; private set; }
		int numberAllIns;
		int numberPlayersCanStillBet;
		int betLevel;
		int round;

		// 라운드별 사람 단위 상태 (R4: 모자란 올인 레이즈는 이미 행동한 사람에게 레이즈 권한을 다시 주지 않는다)
		// hasActed: 이번 라운드에 자발적 액션(블라인드 포스트 제외)을 했나
		// matchedLevel: 그 사람이 마지막으로 행동했을 때의 mostCommitted(맞춘 금액)
		bool[] hasActed;
		long[] matchedLevel;
		bool[] folded;
		bool[] allIn;

		public long MostCommitted {  get { return mostCommitted;  } }

		/// <summary>
		/// 라운드 종료 판정.
		/// - 생존자 1명 이하면 종료
		/// - 베팅 가능한 사람(폴드·올인 아님) 전원이 이번 라운드에 행동했고 최고 금액을 맞췄으면 종료
		/// - 베팅 가능한 사람이 1명뿐이고 이미 최고 금액을 맞췄으면(상대할 사람이 없음) 종료
		/// (기존: NumberCalls 카운트 방식. 모자란 올인 레이즈가 카운트를 0으로 되돌려 이미 행동한 사람에게 다시 레이즈 기회를 줬다.)
		/// </summary>
		public bool CheckRoundOver()
		{
			if (isRoundOver())
			{
				NumberCalls = 0;
				round++;
				for(int i= 0; i < committedThisRound.Count; i++)
				{
					committedThisRound[i] = 0;
					lastActionThisRound[i] = HandActionTypes.None;
					hasActed[i] = false;
					matchedLevel[i] = 0;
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

		bool isRoundOver()
		{
			if (numberPlayersIn <= 1)
				return true;

			int activeCnt = 0;
			bool allMatched = true;
			bool allActedAndMatched = true;
			for (int i = 0; i < committedTotal.Count; i++)
			{
				if (folded[i] || allIn[i])
					continue;
				activeCnt++;
				bool matched = committedTotal[i] >= mostCommitted;
				if (!matched)
					allMatched = false;
				if (!(hasActed[i] && matched))
					allActedAndMatched = false;
			}

			if (activeCnt == 0)
				return true;
			if (activeCnt == 1 && allMatched)
				return true;
			return allActedAndMatched;
		}

		/// <summary>
		/// 이 사람이 지금 레이즈(베팅)할 수 있나.
		/// - 베팅 가능한 다른 사람이 없으면 불가(콜·폴드만)
		/// - 콜하면 남는 칩이 없으면 불가(올인 콜)
		/// - 이번 라운드에 아직 행동하지 않았으면 가능
		/// - 이미 행동했으면, 그 뒤 누적 인상액이 최소 레이즈 이상(풀 레이즈)일 때만 가능.
		///   모자란 올인 레이즈만 있었다면 콜·폴드만 가능(모자란 올인이 쌓여 풀 레이즈 이상이 되면 다시 열림).
		/// 임시 가정: 권장안(표준 규칙 적용) — 홀덤 규칙 적합성 점검 R4.
		/// </summary>
		public bool CanRaise(int workerIdx)
		{
			if (folded[workerIdx] || allIn[workerIdx])
				return false;
			if (numberPlayersCanStillBet <= 1)
				return false;
			long toCall = mostCommitted - committedTotal[workerIdx];
			if (startingChips[workerIdx] - committedTotal[workerIdx] <= toCall)
				return false;
			if (!hasActed[workerIdx])
				return true;
			return (mostCommitted - matchedLevel[workerIdx]) >= minimumRaise;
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

		public BetManager(List<long> workerChips, BettingLimitType limitType,
		   long[] blinds, long ante)
		{
			round = 0;
			bs = limitType;
			numberBlindsPosted = 0;
			this.smallBlind = blinds.Length > 1 ? blinds[0] : -1;
			this.bigBlind = blinds.Length > 1 ? blinds[1] : blinds[0];
			this.ante = ante;
			this.minimumRaise = bigBlind;
			numberPlayersIn = workerChips.Count;
			numberPlayersCanStillBet = numberPlayersIn;
			NumberCalls = 0;
			betLevel = 0;

			lastActionThisRound = new List<HandActionTypes>();
			committedThisRound = new List<long>();
			committedTotal = new List<long>();
			startingChips = new List<long>();
			hasActed = new bool[workerChips.Count];
			matchedLevel = new long[workerChips.Count];
			folded = new bool[workerChips.Count];
			allIn = new bool[workerChips.Count];

			for(int i=0; i<workerChips.Count; i++)
			{
				lastActionThisRound.Add(HandActionTypes.None);
				committedTotal.Add(0);
				committedThisRound.Add(0);
				startingChips.Add(workerChips[i]);
			}
		}

		public Action GetValidatedAction(Action action)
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

		private Action validatePostAnte(Action action)
		{
			if (ante <= 0 || numberAntesPosted > startingChips.Count)
				return validateFold(action);
			
			action.Amount = Math.Min(startingChips[action.WorkerIdx], ante);

			if (action.Amount + committedTotal[action.WorkerIdx] >= startingChips[action.WorkerIdx])
				return validateAllIn(action);

			return action;
		}

		private Action validatePostSmallBlind(Action action)
		{
			if (numberBlindsPosted > 0)
				return validateFold(action);

			if (smallBlind <= 0)
				return validatePostBigBlind(action);

			action.Amount = Math.Min(startingChips[action.WorkerIdx], smallBlind);
			action.ActionType = HandActionTypes.PostSmallBlind;

			if (action.Amount + committedTotal[action.WorkerIdx] >= startingChips[action.WorkerIdx])
				return validateAllIn(action);


			return action;
		}

		private Action validatePostBigBlind(Action action)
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

			action.Amount = Math.Min(startingChips[action.WorkerIdx], bigBlind);

			if (action.Amount + committedTotal[action.WorkerIdx] >= startingChips[action.WorkerIdx])
				return validateAllIn(action);


			numberBlindsPosted++;
			return action;
		}

		private Action validateFold(Action action)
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

		private Action validateCheck(Action action)
		{
			if (committedTotal[action.WorkerIdx] < mostCommitted)//fold if you can't check
				return validateFold(action);

			action.ActionType = HandActionTypes.Check;
			action.Amount = 0;//just in case it's not set to 0 already.
			return action;
		}

		private Action validateCall(Action action)
		{
			if (committedTotal[action.WorkerIdx] >= mostCommitted)//check if you don't have to call anything
				return validateCheck(action);

			// Raise/Bet을 콜로 보정하는 경우(R4)에도 Commit이 콜로 처리하도록 액션 종류를 확정한다.
			action.ActionType = HandActionTypes.Call;
			action.Amount = mostCommitted - committedTotal[action.WorkerIdx];

			if (action.Amount + committedTotal[action.WorkerIdx] >= startingChips[action.WorkerIdx])
				return validateAllIn(action);

			return action;
		}

		private Action validateAllIn(Action action)
		{
			//if (ActionType != ActionTypes.AllIn)
			//ActionType = ActionTypes.AllIn;
			if (!action.AllIn)
				action.AllIn = true;

			action.Amount = startingChips[action.WorkerIdx] - committedTotal[action.WorkerIdx];
			return action;
		}

		private Action validateBet(Action action)
		{
			//if someone has already bet, we have to raise.
			if (betLevel > 0)
				return validateRaise(action);

			if (!CanRaise(action.WorkerIdx))
				return validateCall(action);

			if (action.ActionType != HandActionTypes.Bet)
				action.ActionType = HandActionTypes.Bet;

			//make sure a player is betting the minimum.
			long amt = Math.Max(action.Amount, MinRaise);

			//if the bet is larger than the player's remaining chips, change him to all-in.
			if (amt + mostCommitted >= startingChips[action.WorkerIdx])
			{
				//ActionType = ActionTypes.AllIn;
				action.AllIn = true;
				action.Amount = startingChips[action.WorkerIdx] - committedTotal[action.WorkerIdx];
				return action;
			}

			//if we're playing limit and the hand has been capped, we can only call.
			if (bs == BettingLimitType.Limit && betLevel >= 4)
			{
				action.ActionType = HandActionTypes.Call;
				action.Amount = mostCommitted - committedTotal[action.WorkerIdx];
				return action;
			}

			//if the bet's legit, just make sure the amount is legit, and return it.
			action.Amount = amt;
			return action;
		}

		private Action validateRaise(Action action)
		{
			//if someone has already bet, we have to raise.
			if (betLevel == 0)
				return validateBet(action);

			// R4: 레이즈 권한이 없으면 콜(콜할 금액이 없으면 체크)로 보정한다.
			// 보정 내역은 HandEngine이 "(Fixed: ...)" 이벤트로 알리고 Room이 서버 로그로 남긴다.
			if (!CanRaise(action.WorkerIdx))
				return validateCall(action);

			if (action.ActionType != HandActionTypes.Raise)
				action.ActionType = HandActionTypes.Raise;

			//make sure a player is raising the minimum.
			long amt = Math.Max(action.Amount,
								  mostCommitted - committedTotal[action.WorkerIdx] + minimumRaise);

			//if the bet is larger than the player's remaining chips, change him to all-in.
			if (amt + committedTotal[action.WorkerIdx] >= startingChips[action.WorkerIdx])
			{
				//ActionType = ActionTypes.AllIn;
				action.AllIn = true;
				action.Amount = startingChips[action.WorkerIdx] - committedTotal[action.WorkerIdx];
				return action;
			}

			//if we're playing limit and the hand has been capped, we can only call.
			if (bs == BettingLimitType.Limit && betLevel >= 4)
			{
				action.ActionType = HandActionTypes.Call;
				action.Amount = mostCommitted - committedTotal[action.WorkerIdx];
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
		public void Commit(Action action)
		{
			long amt = action.Amount;
			int workerIdx = action.WorkerIdx;

			lastActionThisRound[workerIdx] = action.ActionType;

			bool isForced = action.ActionType == HandActionTypes.PostAnte
				|| action.ActionType == HandActionTypes.PostSmallBlind
				|| action.ActionType == HandActionTypes.PostBigBlind;

			//Handle all-in cases
			if (action.AllIn)
			{
				committedTotal[workerIdx] += amt;
				committedThisRound[workerIdx] += amt;
				TotalCommitedThisRound += amt;
				long total = committedTotal[workerIdx];

				// R14: 블라인드·앤티를 내다 올인해도 포스트한 것으로 센다(기존: 세지 않아 BB가 자동 폴드됨)
				if (action.ActionType == HandActionTypes.PostSmallBlind || action.ActionType == HandActionTypes.PostBigBlind)
					numberBlindsPosted++;
				else if (action.ActionType == HandActionTypes.PostAnte)
					numberAntesPosted++;

				if (total > mostCommitted)//if the all-in is a raise
				{
					long increment = total - mostCommitted;
					// 풀 레이즈일 때만 최소 레이즈가 커진다. 모자란 올인은 최소 레이즈·레이즈 권한을 바꾸지 않는다(R4).
					if (!isForced && increment >= minimumRaise)
						minimumRaise = increment;
					mostCommitted = total;
					if (action.ActionType != HandActionTypes.PostSmallBlind && action.ActionType != HandActionTypes.PostAnte)
						betLevel++;
					NumberCalls = 0;
				}
				numberAllIns++;
				numberPlayersCanStillBet--;
				allIn[workerIdx] = true;
				if (!isForced)
				{
					hasActed[workerIdx] = true;
					matchedLevel[workerIdx] = mostCommitted;
				}
				return;
			}

			if (!isForced)
				hasActed[workerIdx] = true;

			switch (action.ActionType)
			{
				case HandActionTypes.PostAnte:
					{
						committedTotal[workerIdx] += amt;
						committedThisRound[workerIdx] += amt;
						TotalCommitedThisRound += amt;
						long total = committedTotal[workerIdx];
						numberAntesPosted++;
						if (mostCommitted < total)
						{
							mostCommitted = total;
						}
					}
					break;
				case HandActionTypes.PostSmallBlind:
					{
						committedTotal[workerIdx] += amt;
						committedThisRound[workerIdx] += amt;
						TotalCommitedThisRound += amt;
						long total = committedTotal[workerIdx];
						numberBlindsPosted++;
						if (mostCommitted < total)
						{
							mostCommitted = total;
						}
					}
					break;
				case HandActionTypes.PostBigBlind:
					{
						committedTotal[workerIdx] += amt;
						committedThisRound[workerIdx] += amt;
						TotalCommitedThisRound += amt;
						long total = committedTotal[workerIdx];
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
						Debug.Assert(numberPlayersIn > 0);
						Debug.Assert(numberPlayersCanStillBet > 0);

						numberPlayersIn--;
						numberPlayersCanStillBet--;
						folded[workerIdx] = true;
					}
					break;
				case HandActionTypes.Check:
					{
						NumberCalls++;
						matchedLevel[workerIdx] = mostCommitted;
					}
					break;
				case HandActionTypes.Call:
					{
						committedTotal[workerIdx] += amt;
						committedThisRound[workerIdx] += amt;
						TotalCommitedThisRound += amt;
						NumberCalls++;
						matchedLevel[workerIdx] = mostCommitted;
					}
					break;
				case HandActionTypes.Bet:
					{
						committedTotal[workerIdx] += amt;
						committedThisRound[workerIdx] += amt;
						TotalCommitedThisRound += amt;
						mostCommitted = committedTotal[workerIdx];
						betLevel++;
						minimumRaise = amt;
						NumberCalls = 1;//technically, the player has called his own bet.
						matchedLevel[workerIdx] = mostCommitted;
					}
					break;
				case HandActionTypes.Raise:
					{
						committedTotal[workerIdx] += amt;
						committedThisRound[workerIdx] += amt;
						TotalCommitedThisRound += amt;
						minimumRaise = committedTotal[workerIdx] - mostCommitted;
						mostCommitted = committedTotal[workerIdx];
						betLevel++;
						NumberCalls = 1;//technically, the player has called his own bet.
						matchedLevel[workerIdx] = mostCommitted;
					}
					break;
				default:
					break;
			}
		}

		/// <summary>
		/// 언콜드 벳 반환을 베팅 기록에 반영한다(R1). 칩 지급과 팟 차감은 HandEngine/PotManager가 한다.
		/// </summary>
		public void ReturnUncalled(int workerIdx, long amount)
		{
			if (amount <= 0)
				return;
			committedTotal[workerIdx] -= amount;
			if (committedThisRound[workerIdx] >= amount)
			{
				committedThisRound[workerIdx] -= amount;
				TotalCommitedThisRound -= amount;
			}
			else
			{
				TotalCommitedUpToLastRound -= amount;
			}
			long most = 0;
			for (int i = 0; i < committedTotal.Count; i++)
				most = Math.Max(most, committedTotal[i]);
			mostCommitted = most;
		}

		public bool HasActedThisRound(int workerIdx) { return hasActed[workerIdx]; }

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
