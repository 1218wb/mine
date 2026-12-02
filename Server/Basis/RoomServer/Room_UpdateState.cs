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
#if DEBUG
			if (Engine.Framework.Api.ServiceType != ServiceTypes.Live)
				predealMsg.HistoryInfo = JsonConvert.SerializeObject(history, Formatting.Indented);
#endif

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
			// 최대 허용시간이 지나면 통신 장애임.
			// 폴드시키고 연결을 끊어야 한다.
			if (isTimeout && !this.DevOptions.Flags.HasFlag(RoomDevOptionFlags.IgnoreActionTimeout))
			{
				RoomUser roomUserToKick = null;
				if (!_engine.HeroWorker.HasExitOrStand)
					roomUserToKick = _seats[_engine.HeroWorker.SeatIdx];

				onHandAction(_engine.HeroWorker, HandActionTypes.Fold, 0);

				if (roomUserToKick != null)
				{
					Logger.Instance.WriteInfo($"Room[{RoomUid}] OnUserExit By ActionTimeout: {roomUserToKick.Nickname}({roomUserToKick.PlayerUid})");
					Debug.WriteLine($"Room[{RoomUid}] OnUserExit By ActionTimeout: {roomUserToKick.Nickname}({roomUserToKick.PlayerUid})");
					onUserExitOrStand(roomUserToKick, true);
					Api.RoomKickOut(roomUserToKick.PlayerUid, roomUserToKick.PlayerToken, true);
					if (_isPracticeMode)
					{
						endPracticeMode();
					}
				}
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
				// 폴드 경우는 이미 지급됨.
				if (_engine.History.Folded[worker.WorkerIdx])
					continue;

				ulong candiCardBits = 0;
				uint handScore = 0;
				if (_engine.History.ShowDown)
				{
					candiCardBits = _engine.History.Board | _engine.History.HoleCards[worker.WorkerIdx];
					Debug.Assert(HoldemHand.Hand.BitCount(candiCardBits) == 7);

					handScore = _engine.History.Scores[worker.WorkerIdx];
				}
					
				long totalCommit = _engine.BetMgr.committedTotal[worker.WorkerIdx];

				var winner = _engine.History.MergedWinners.Find(w => w.WorkerIdx == worker.WorkerIdx);
				if(winner != null)
				{
					RoomUser roomUser = _seats[worker.SeatIdx];
					if (roomUser != null && roomUser.MatchNo == _matchNo)
					{
						if(roomUser.PlayerToken == worker.PlayerToken)
						roomUser.PlayerMoney += winner.Amount;
						roomUser.Money += winner.Amount;
					}
					if (!worker.IsAI && !_isPracticeMode)
					{
						var ctx = new RoomResultSaveContext() { PlayerUid = worker.PlayerUid, StageId = this.RoomUid / 10000, TotalSpent = totalCommit, WinChips=winner.Amount, HandScore = handScore, HandCardBits = candiCardBits };
						Api.OnRoomWin(ctx);
					}
				}
				else
				{
					if (!worker.IsAI && !_isPracticeMode)
					{
						var ctx = new RoomResultSaveContext() { PlayerUid = worker.PlayerUid, StageId = this.RoomUid / 10000, TotalSpent = totalCommit, HandScore = handScore, HandCardBits = candiCardBits };
						Api.OnRoomLose(ctx);
					}
				}
			}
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
