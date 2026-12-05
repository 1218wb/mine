using Basis.CDB;
using Engine.Framework;
using Engine.Framework.Utils;
using Newtonsoft.Json;
using RoomServer.HoldemLogic;
using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace RoomServer
{
	public partial class Room
	{
		// [Enter State] None
		void onEnterState_None()
		{
			foreach(var seat in _seats)
			{
				if (seat == null)
					continue;
				
				seat.Worker = null;
				seat.MatchNo = 0;

				kickoutifAutoFoldIsMax(seat);
			}
		}

		void kickoutifAutoFoldIsMax(RoomUser seat)
		{
			if (seat.AutoFoldCount >= MiscCDB.Instance.AutoFoldMaxCount)
			{
				seat.AutoFoldCount = 0;

				if (_isPracticeMode)
				{
					endPracticeMode();
				}
				else
				{
					onUserExitOrStand(seat, true);
					Api.RoomKickOut(seat.PlayerUid, seat.PlayerToken, false);
				}

			}
		}

		// [Update State] None
		void onUpdateState_None()
		{
			int total, canStart;
			countUsersCanStart(out total, out canStart);

			// 모두가 칩이 있으면 바로 시작.
			if (total >= 2 && total == canStart && !IsBufferTimeForUserEntering())
			{
				startNewHand();
				//if (IsBufferTimeForUserEntering())
				//	changeState(RoomStates.StartBuffer);
				//else
					changeState(RoomStates.PredealShow);
			}
		}
		void onEnterState_StartBuffer()
		{
			_stateTimeout = Const.StartBufferDT;
		}

		void onUpdateState_StartBuffer()
		{
			if (_stateTime > _stateTimeout)
			{
				changeState(RoomStates.PredealShow);
			}
		}

		// [Enter State] PredealShow
		void onEnterState_PredealShow()
		{
			_stateTimeout = Const.PredealShowBufferDT + Const.PredealShowPerPlayerDT * 2 * _engine.Workers.Length; // 두장씩 돌리므로 x2

			// predealMsg 모두에게 전송. 단 HoleCard는 본인것만 채워준다.
			Protocol.Sync.RoomPredeal predealMsg = new Protocol.Sync.RoomPredeal();
			predealMsg.RoomStatus = buildRoomStatus();
			
			var history = _engine.History;
			// E7: HistoryInfo(전원 홀카드 포함)는 클라이언트로 보내지 않는다.

			foreach (RoomUser user in _roomUsers)
			{
				if (user.IsAI)
					continue;

				// 연습모드시엔 타유저(Stand상태로 남아있는 유저)에게는 진행상태를 보내지 않는다.
				if (_isPracticeMode && user.SeatIdx == -1)
					continue;

				int card0 = -1;
				int card1 = -1;
				if (user.Worker != null) {
					card0 = Util.ExtractCardIds(history.HoleCards[user.Worker.WorkerIdx], 0);
					card1 = Util.ExtractCardIds(history.HoleCards[user.Worker.WorkerIdx], 1);
				}
				Room.SetRoomStatusHoleCards(predealMsg.RoomStatus, user.SeatIdx, card0, card1);
				NotifyMessage(user.PlayerUid, predealMsg, true);
				
			}
			// 오용을 방지하기 위해 모두 지운다.
			Room.SetRoomStatusHoleCards(predealMsg.RoomStatus, -1, -1,-1);
		}

		void onUpdateState_PredealShow()
		{
			if (_stateTime > _stateTimeout)
			{
				if (_engine.History.Winners != null)
					changeState(RoomStates.WinnerShow);
				else
					changeState(RoomStates.WaitHandAction);
			}
		}

		void changeState(RoomStates nextState)
		{
			Debug.WriteLine("<color=blue>SvRoom change state [" + _state + "] to [" + nextState + "]</color>");

			if (_state == nextState)
			{
				if (_state != RoomStates.WaitHandAction)
				{
					Debug.WriteLine("Invalid state transition [" + _state + "] to [" + nextState + "]");
					_stateParam = default(StateParam);
					return;
				}
			}
			RoomStates oldState = _state;
			_state = nextState;
			_stateTime = 0;
			_stateStartTime = _localTime;

			switch (_state)
			{
				case RoomStates.None:
					onEnterState_None();
					break;
				//case RoomStates.StartBuffer:
				//	onEnterState_StartBuffer();
				//	break;
				case RoomStates.PredealShow:
					onEnterState_PredealShow();
					break;
				case RoomStates.WaitHandAction:
					bool isFirst = oldState == RoomStates.PredealShow;
					onEnterState_WaitHandAction(isFirst);
					break;
				case RoomStates.WinnerShow:
					onEnterState_WinnerShow();
					break;
				default:
					break;
			}
			_stateParam = default(StateParam);
		}

		void onUpdateState_WaitHandAction()
		{
			// changeState가 있을 수 있으니 Timeout여부를 미리 얻음.
			bool isTimeout = _stateTime > _stateTimeout;

			if (_isComCardOpening)
			{
				// 커뮤니티 카드 뒤집는 동안엔 아무일도 벌이지 않는다. (플로우가 복잡해짐)
				if (_stateTime < _comCardOpenDurTime)
					return;

				// 커뮤니티 카드 뒤집는 시간이 지남
				_isComCardOpening = false;

				// 카드 뒤집는 동안 Hero가 퇴장했으면 RoomState를 변경.
				if(_needRefreshRoomState)
				{
					if (_engine.History.Winners != null)
						changeState(RoomStates.WinnerShow);
					else
						changeState(RoomStates.WaitHandAction);
					return;
				}
			}

			// AI의 액션 시도
			if (updateAiPlayerAction())
				return;

			//#if !DEBUG
			// 최대 허용시간이 지나면 서버가 대신 행동한다(R9).
			// 체크할 수 있으면 체크, 아니면 폴드. 즉시 강퇴하지 않고 연속 자동 액션 횟수(AutoFoldCount)만 올린다.
			// 횟수가 MiscCDB.AutoFoldMaxCount 이상이면 핸드 종료 시 kickoutifAutoFoldIsMax에서 퇴장(R10).
			// (기존: 무조건 폴드 + 즉시 강퇴·연결 종료)
			// 임시 가정: 권장안 — sit-out 기능이 생기면 퇴장 대신 sit-out으로 바꾼다.
			if (isTimeout && !this.DevOptions.Flags.HasFlag(RoomDevOptionFlags.IgnoreActionTimeout))
			{
				Worker hero = _engine.HeroWorker;
				long toCall = _engine.BetMgr.MostCommitted - _engine.BetMgr.committedTotal[hero.WorkerIdx];
				HandActionTypes timeoutAction = (toCall <= 0) ? HandActionTypes.Check : HandActionTypes.Fold;

				RoomUser heroUser = null;
				if (!hero.HasExitOrStand)
				{
					heroUser = _seats[hero.SeatIdx];
					if (heroUser != null && heroUser.PlayerToken != hero.PlayerToken)
						heroUser = null;
				}
				if (heroUser != null)
				{
					heroUser.AutoFoldCount++;
					Logger.Instance.WriteInfo($"Room[{RoomUid}] ActionTimeout: {heroUser.Nickname}({heroUser.PlayerUid}) auto {timeoutAction}, consecutive={heroUser.AutoFoldCount}/{MiscCDB.Instance.AutoFoldMaxCount}");
				}

				onHandAction(hero, timeoutAction, 0);
				return;
			}
			//#endif

		}

		void onEnterState_WaitHandAction(bool isFirst)
		{
			// Predeal에서 첫 HandAction상태로 진입
			if (isFirst)
			{
				_engine.EnterPreflop();
				sendSyncPreflop();
			}

			// ActionTimeout 지정
			_stateTimeout = Const.ActionTimeoutForSv;
			_comCardOpenDurTime = 0;
			_isComCardOpening = false;
			_needRefreshRoomState = false;

			// 카드 오픈 시간까지 포함한다.
			if (_engine.History.CurrentActions.Count == 0 && _engine.History.CurrentRound >= Round.Flop)
			{
				_isComCardOpening = true;
				_comCardOpenDurTime = (_engine.History.CurrentRound == Round.Flop) ? Const.FlopCardShowDT : Const.OneCardShowDT;
				_stateTimeout += _comCardOpenDurTime;
			}
		}

		void onEnterState_WinnerShow()
		{
			_stateTimeout = _engine.History.MergedWinners.Count * Const.WinnerShowPerPlayerDT + Const.WinnerShowBufferDT;
			Debug.WriteLine("WinnerShow StateTimeout:" + _stateTimeout + " winnerCnt:" + _engine.History.MergedWinners.Count + " curTime:" + DateTime.Now);

			// 베팅가능하지 않아 Round를 스킵한 경우, 카드 오픈시간을 부여.
			if (_stateParam.RoundSkipForWinnerShow > 0)
				_stateTimeout += _stateParam.RoundSkipForWinnerShow * 0.1f + 1;

			Debug.WriteLine("WinnerShow StateTimeout Final:" + _stateTimeout + " SkipRounds:" + _stateParam.RoundSkipForWinnerShow);

			// 승리 보상, 패배 보상
			foreach (Worker worker in _engine.Workers)
			{
				RoomUser roomUser = _seats[worker.SeatIdx];
				bool isSameUser = roomUser != null && roomUser.MatchNo == _matchNo && roomUser.PlayerToken == worker.PlayerToken;

				// R3: 테이블 칩은 Worker.Money(베팅 차감·상금·언콜드 반환이 모두 반영된 값)로 한 번만 맞춘다.
				// (기존: 액션 때 roomUser.Money = hero.Money로 상금까지 반영된 뒤 여기서 winner.Amount를 또 더해 이중 가산)
				if (isSameUser)
					roomUser.Money = worker.Money;

				// 폴드 경우는 이미 지급됨.
				if (_engine.History.Folded[worker.WorkerIdx])
					continue;

				long refund = _engine.GetUncalledReturn(worker.WorkerIdx);

				ulong candiCardBits = 0;
				uint handScore = 0;
				if (_engine.History.ShowDown)
				{
					candiCardBits = _engine.History.Board | _engine.History.HoleCards[worker.WorkerIdx];
					Debug.Assert(HoldemHand.Hand.BitCount(candiCardBits) == 7);

					handScore = _engine.History.Scores[worker.WorkerIdx];
				}
					
				long totalCommit = _engine.BetMgr.committedTotal[worker.WorkerIdx];

				bool saveToDb = !worker.IsAI && !_isPracticeMode;
				bool refundCbReady = Api.OnRoomRefund != null;

				var winner = _engine.History.MergedWinners.Find(w => w.WorkerIdx == worker.WorkerIdx);
				if(winner != null)
				{
					if (isSameUser)
						roomUser.PlayerMoney += winner.Amount + refund;
					if (saveToDb)
					{
						// 언콜드 반환은 계정 머니로 돌려줘야 한다(베팅 때 이미 DB에서 차감됨).
						// OnRoomRefund가 없으면 기존처럼 승리 금액에 합쳐 지급한다(기존 동작도 반환분이 승리 금액에 포함돼 있었다).
						long winChips = winner.Amount + (refundCbReady ? 0 : refund);
						var ctx = new RoomResultSaveContext() { PlayerUid = worker.PlayerUid, StageId = this.RoomUid / 10000, TotalSpent = totalCommit, WinChips=winChips, HandScore = handScore, HandCardBits = candiCardBits };
						Api.OnRoomWin(ctx);
						if (refund > 0 && refundCbReady)
							Api.OnRoomRefund(new RoomResultSaveContext() { PlayerUid = worker.PlayerUid, StageId = this.RoomUid / 10000, RefundChips = refund });
					}
				}
				else
				{
					if (isSameUser)
						roomUser.PlayerMoney += refund;
					if (saveToDb)
					{
						var ctx = new RoomResultSaveContext() { PlayerUid = worker.PlayerUid, StageId = this.RoomUid / 10000, TotalSpent = totalCommit, HandScore = handScore, HandCardBits = candiCardBits };
						Api.OnRoomLose(ctx);
						if (refund > 0)
						{
							if (refundCbReady)
							{
								Api.OnRoomRefund(new RoomResultSaveContext() { PlayerUid = worker.PlayerUid, StageId = this.RoomUid / 10000, RefundChips = refund });
							}
							else
							{
								// 임시 가정: OnRoomRefund 미연결 시 머니가 사라지지 않도록 OnRoomWin으로 반환분만 지급한다.
								// (승리 횟수·리그 획득 머니에 반환분이 들어가는 부작용 있음 → Application에서 OnRoomRefund 연결 필요)
								Logger.Instance.WriteWarning($"Room[{RoomUid}]", "UncalledRefund", $"OnRoomRefund not wired. pid={worker.PlayerUid} refund={refund} paid via OnRoomWin");
								Api.OnRoomWin(new RoomResultSaveContext() { PlayerUid = worker.PlayerUid, StageId = this.RoomUid / 10000, TotalSpent = 0, WinChips = refund });
							}
						}
					}
				}
			}

			if (_engine.ChipDelta != 0)
				Logger.Instance.WriteError($"Room[{RoomUid}] match={_matchNo} chip conservation failed: delta={_engine.ChipDelta}");
#if DEBUG
			string json = JsonConvert.SerializeObject(_engine.History, Formatting.Indented);
			DirectoryInfo dirInfo = new DirectoryInfo(Path.Combine(Directory.GetCurrentDirectory(), "../Log"));
			if(!dirInfo.Exists)
				dirInfo.Create();
			var logPath = dirInfo.FullName + "/Room_" + RoomUid + "_" + Engine.Framework.ServerClock.Time.ToString("yyyy-MM-dd hh-mm-ss") + ".log";
			File.WriteAllText(logPath, json);
#endif
			// 테스트
			//foreach(var roomUser in _roomUsers)
			//	if(!roomUser.IsAI)
			//	Api.StartUpParams.RoomPayMoney(roomUser.PlayerUid, 1000*100);

			
		}

		void onUpdateState_WinnerShow()
		{
			if (_stateTime >= _stateTimeout)
			{
				//Debug.WriteLine("WinnerShow Timeout!" + " curTime:" + DateTime.Now);

				if (_isRealMode)
				{
					autoBuyIn(_matchNo);
				}

				if(_isPracticeMode)
				{
					// 칩부족 Bot이 물러나고 다음 Bot이 들어온것 처럼.
					foreach (var seat in _seats)
					{
						if (seat != null && seat.IsAI && seat.Money < Config.MinBuyIn * 2)
						{
							seat.Nickname = formatBotName(++_botNamingNo);
							seat.Money = StageConfig.ChipsInPractice;
							seat.PortraitEx = _practiceAiPortraitsIndices[(_botNamingNo - 1) % _practiceAiPortraitsIndices.Count];
						}
					}

					// 유저가 칩이 떨어지면 연습모드 중단.
					int userCnt = _seats.Count(u => u != null && !u.IsAI && u.SeatIdx != -1 && u.Money >= Config.MinBuyIn * 2);
					if(userCnt == 0)
					{
						endPracticeMode(true);
						
						
						return;
					}
				}

				foreach (var seat in _seats)
				{
					if (seat != null)
					{
						seat.Worker = null;
						seat.MatchNo = 0;

						kickoutifAutoFoldIsMax(seat);
					}
				}

				//autoBuyIn();

				//changeState(RoomStates.None);

				//List<int> playerIds = new List<int>();
				//foreach (RoomUser user in _roomUsers)
				//	if (!user.IsAI)
				//		playerIds.Add(user.PlayerUid);

				//if (playerIds.Count > 0)
				//{
				//	Protocol.Sync.RoomUpdateState msg = new Protocol.Sync.RoomUpdateState();
				//	msg.RoomStatus = buildRoomStatus();
				//	NotifyMessageAll(playerIds.ToArray(), msg);
				//}

				//return;
				
				

				int totalCnt, startableCnt;
				countUsersCanStart(out totalCnt, out startableCnt);

				if (totalCnt >= 2)
				{
					// 같으면 바로 다음 게임 시작
					if (totalCnt == startableCnt)
					{
						if (IsBufferTimeForUserEntering())
						{
							changeState(RoomStates.None);
						}
						else
						{
							startNewHand();
							changeState(RoomStates.PredealShow);
						}
					}
					else // 다르면 BuyIn 타이머
					{
						changeState(RoomStates.WaitBuyIn);

						List<int> playerIds = new List<int>();
						foreach (RoomUser user in _roomUsers)
						{
							if (!user.IsAI)
								playerIds.Add(user.PlayerUid);
						}
						if (playerIds.Count == 0)
							return;

						Protocol.Sync.RoomUpdateState msg = new Protocol.Sync.RoomUpdateState();
						msg.RoomStatus = buildRoomStatus();

						NotifyMessageAll(playerIds.ToArray(), msg);
					}
				}
				else // 인원부족
				{
					changeState(RoomStates.None);

					List<int> playerIds = new List<int>();
					foreach (RoomUser user in _roomUsers)
						if (!user.IsAI)
							playerIds.Add(user.PlayerUid);

					if (playerIds.Count > 0)
					{
						Protocol.Sync.RoomUpdateState msg = new Protocol.Sync.RoomUpdateState();
						msg.RoomStatus = buildRoomStatus();
						NotifyMessageAll(playerIds.ToArray(), msg);
					}
				}
				
			}
		}

		void onUpdateState_WaitBuyIn()
		{
			if (_stateTime > Const.ActionTimeoutForSv)
			{
				// 'None'상태로 진입시엔 칩 부족하면 자리에서 일어서게 한다.
				for (int i=0; i<_seats.Length; i++)
				{
					if (_seats[i] != null && _seats[i].Money < Config.SBlind * 2)
					{
						_seats[i] = null;
						_seatOccuCnt--;
					}
				}
				foreach (var user in _roomUsers)
				{
					if (user.SeatIdx != -1 && user.Money < Config.SBlind * 2)
					{
						user.SeatIdx = -1;
						user.kickTime = DateTime.Now + TimeSpan.FromSeconds(MiscCDB.Instance.RoomStandingTimeoutSec);
					}
				}

				int total, canStart;
				countUsersCanStart(out total, out canStart);
				
				if(canStart >= 2 && !IsBufferTimeForUserEntering())
				{
					startNewHand();
					changeState(RoomStates.PredealShow);
				}
				else
				{
					// 1명밖에 없어서 게임을 시작 못함.
					// 또는 유저입장으로 인한 버퍼타임.
					changeState(RoomStates.None);

					List<int> playerIds = new List<int>();
					foreach (RoomUser user in _roomUsers)
						if (!user.IsAI)
							playerIds.Add(user.PlayerUid);

					if (playerIds.Count > 0)
					{
						Protocol.Sync.RoomUpdateState msg = new Protocol.Sync.RoomUpdateState();
						msg.RoomStatus = buildRoomStatus();
						NotifyMessageAll(playerIds.ToArray(), msg);
					}
				}
			}
			else // 타이머중
			{
				int total, canStart;
				countUsersCanStart(out total, out canStart);

				// 모두가 칩이 있으면 바로 시작.
				if(total >= 2 && total==canStart && !IsBufferTimeForUserEntering())
				{
					startNewHand();
					changeState(RoomStates.PredealShow);
				}
			}
		}

	}

	
}
