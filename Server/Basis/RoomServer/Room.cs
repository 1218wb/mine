using Basis.CDB;
using Engine.Framework;
using Engine.Framework.Utils;
using Newtonsoft.Json;
using Protocol;
using Protocol.Entities;
using RoomServer.HoldemLogic;
using System;
using System.Collections.Concurrent;
using System.Collections.Generic;
using System.Diagnostics;
using System.Linq;
using System.Text;
using System.Threading;
using System.Threading.Tasks;

namespace RoomServer
{
	public enum RoomStates
	{
		None = 0,
		//StartBuffer = 1, // 방금 전 들어온 유저가 포함된 채로 경기를 시작했으면 Predeal전 1초 정도 여유를 준다.
		PredealShow = 2,
		WaitHandAction = 3,
		//CommunityOpening,
		WinnerShow = 4,
		WaitBuyIn = 5,
	}

	[System.Flags]
	public enum RoomDevOptionFlags
	{
		IgnoreActionTimeout = 1<<0,
		FastAI = 1<<1,
		LetFirstUserLose = 1<<2,
	}

	public partial class Room// : Engine.Framework.Task
    {
		public int RoomUid { get; private set; }
		StageConfig StageConfig;
		public RoomConfig Config { get; private set; }
		public RoomDevOptions DevOptions { get; private set; }
		public BlockingCollection<RoomRequest> Requests = new BlockingCollection<RoomRequest>();
		public bool NeedUpdate;
		public bool TaskRunning = false;
		internal enum TaskState
		{
			Idle = 0,
			Wait,
			Run,
		}
		int _taskState = (int)TaskState.Idle;

		internal TaskState SetTaskStateAnyToWait()
		{
			return (TaskState)Interlocked.Exchange(ref _taskState, (int)TaskState.Wait);
		}

		internal bool SetTaskStateIdleToWait()
		{
			if (Interlocked.CompareExchange(ref _taskState, (int)TaskState.Wait, (int)TaskState.Idle) == (int)TaskState.Idle)
				return true;
			return false;
		}
		internal bool SetTaskStateWaitToRun()
		{
			if (Interlocked.CompareExchange(ref _taskState, (int)TaskState.Run, (int)TaskState.Wait) == (int)TaskState.Wait)
				return true;
			return false;
		}
		internal bool SetTaskStateRunToWait()
		{
			if (Interlocked.CompareExchange(ref _taskState, (int)TaskState.Wait, (int)TaskState.Run) == (int)TaskState.Run)
				return true;
			return false;
		}
		internal bool SetTaskStateRunToIdle()
		{
			if (Interlocked.CompareExchange(ref _taskState, (int)TaskState.Idle, (int)TaskState.Run) == (int)TaskState.Run)
				return true;
			return false;
		}

		RoomStates _state;
		
		int _matchNo = -1;
		int _dealerIdx = -1;
		// 연습모드시 dealerIdx 백업됨.
		int _dealerIdxBackup;
		List<int> _practiceAiPortraitsIndices = new List<int>();

		HandEngine _engine;
		RoomUser[] _seats = new RoomUser[Const.MaxPlayerCnt];
		int _seatOccuCnt = 0;
		// 확정적으로 조인할 유저 수
		int _userCntWillJoin = 0;
		
		List<RoomUser> _roomUsers = new List<RoomUser>();

		float _localTime = 0;
		float _stateTime = 0;
		float _tenSecTimer = 0;
		float _stateStartTime = 0;
		float _stateTimeout = 0;
		float _comCardOpenDurTime = 0;
		bool _isComCardOpening = false;
		bool _needRefreshRoomState = false;
		bool _isPracticeMode = false;
		bool _isRealMode { get { return !_isPracticeMode; } }
		int _botNamingNo = 0;
		float _recentUserEnterLocalTime = 0;
		DateTime _prevTime;
		//public Protocol.Entities.RoomStatus _roomStatus = new Protocol.Entities.RoomStatus();

		public Room(int uid, StageConfig stageConfig, RoomConfig config, int seed = -1)// : base(Engine.Framework.Singleton<RoomLayer>.Instance)
		{
			long baseChips = calcBaseChips(config.SBlind);

			_engine = new HandEngine(baseChips);

			this.RoomUid = uid;
			this.StageConfig = stageConfig;
			this.Config = config;
			this.DevOptions = new RoomDevOptions();

			_prevTime = DateTime.Now;

			_state = RoomStates.None;
		}

		long calcBaseChips(long bb)
		{
			long baseChips = 100;
			const long max = 1000000000000000000;
			while (baseChips <= max)
			{
				long next = baseChips * 10;
				if (next > bb)
					return baseChips;
				baseChips = next;
			}
			return max;
		}

		public void SetRandomSeed(int seed)
		{
			_engine.HandRandom = new HandRandom(seed);
		}

		// 개발자용
		public void CreateAIs(int aiCnt, AIModes mode)
		{
			//this.AiType = aiRoomType;

			int aiPlayerId = -1;
			for (int i = 0; i < aiCnt; i++)
			{
				RoomUser aiUser = new RoomUser() {
					PlayerUid = aiPlayerId--,
					PlayerToken = RoomServer.Api.GetNextUserToken(),
					Nickname = "AI_" + i,
					Money = Config.MinBuyIn,
					SeatIdx = i,
					ai = new SmartAI(mode),
				};
				
				_roomUsers.Add(aiUser);
				_seats[i] = aiUser;
				_seatOccuCnt++;
			}

		}

		
		public bool CanEnter(RoomRequest_Enter rr)
		{
			if (rr.i_WantRoomUid > 0 && _roomUsers.Exists(u => u.PlayerUid == rr.i_PlayerUid))
				return true;

			if (_isPracticeMode)
				return (1 + _userCntWillJoin < Const.MaxPlayerCnt);

			return (_seatOccuCnt + _userCntWillJoin < Const.MaxPlayerCnt);
		}

		public void OnGetStatus(RoomRequest_GetStatus req)
		{
			req.o_RoomConfig = this.Config;
			req.o_RoomStatus = buildRoomStatus();
		}


		public void OnUserSit(RoomRequest_Sit rr)
		{
		}
		public Protocol.ErrorCode trySit(int playerUid, int userToken, out int o_SeatIdx, RoomRequest rr)
		{
			o_SeatIdx = -1;

			var roomUser = _roomUsers.Find(u => u.PlayerUid == playerUid && u.PlayerToken == userToken);
			if (roomUser == null)
			{
				return Protocol.ErrorCode.YouAreNotInTheRoom;
			}

			if (roomUser.Money < this.Config.MinBuyIn)
			{
				return Protocol.ErrorCode.NotEnoughMoney;
			}

			if (_isPracticeMode)
				endPracticeMode(true);

			int emptyIdx = _seats.FindIndex(seat => seat == null);
			if (emptyIdx == -1)
			{
				return Protocol.ErrorCode.RoomIsFull;
			}
			o_SeatIdx = emptyIdx;

			//if (rr.i_BuyInOptional != 0)
			//	roomUser.Money = rr.i_BuyInOptional;

			_seats[emptyIdx] = roomUser;
			roomUser.SeatIdx = emptyIdx;
			_seatOccuCnt++;
			_recentUserEnterLocalTime = _localTime;
			Console.WriteLine("_recentUserEnterLocalTime:" + _recentUserEnterLocalTime);
			boardcastUserEnterOrSit(roomUser, false, rr);
			return Protocol.ErrorCode.None;
		}

		// 바로 방금전 들어온 유저가 있나
		bool IsBufferTimeForUserEntering()
		{
			return _recentUserEnterLocalTime + Const.StartBufferDT  > _localTime;
		}

		public void OnUserPreEnter()
		{
			// 참가예정 카운트만 올려놓는다.
			Interlocked.Increment(ref _userCntWillJoin);
		}

		int getPracticeModePlayer()
		{
			if (!_isPracticeMode)
				return 0;
			RoomUser user = null;
			foreach (var seat in _seats)
				if (seat != null && !seat.IsAI)
				{
					user = seat;
					break;
				}
			if (user == null)
				return 0;
			if (_roomUsers.IndexOf(user) == -1)
				return 0;
			return user.PlayerUid;
		}

		public void OnUserEnter(RoomRequest_Enter req)
		{
			Debug.WriteLine($"Room[{RoomUid}] OnUserEnter. " + req.i_Nickname);

			//if (!CanEnter())
			//{
			//	throw new Engine.Framework.GameException((int)Protocol.ErrorCode.LogicError);
			//}
			Interlocked.Decrement(ref _userCntWillJoin);

			if (CanEnter(req))
			{
				if (_isPracticeMode && (getPracticeModePlayer() != req.i_PlayerUid || req.i_WantRoomUid == 0))
				{
					endPracticeMode(true);
				}

				addNewUser(req);
			}
			else
			{
				// 선체크(Room을 결정하기 위한 CanEnter()호출)시는 허용이 되었더라도
				// 짧은 시간 동안 'Stand'상태에서 'Sit'상태로 바꾼 유저가 있는 경우엔 방이 채워졌을 수 있다.

				req.RetryCnt++;
				if (req.RetryCnt == 10)
				{
					req.o_ErrorCode = Protocol.ErrorCode.RoomIsFull;
				}
				else
				{
					req.NeedRetry = true;
				}
				return;
			}

			
		}

		void addNewUser(RoomRequest_Enter req, bool isPracticeAi = false)
		{
			_recentUserEnterLocalTime = _localTime;

			int userToken = RoomServer.Api.GetNextUserToken();
			req.o_RoomUserToken = userToken;

			// 만약 기존에 내가 있었다면 해당자리를 대체한다.

			RoomUser roomUser = _roomUsers.Find(u => u.PlayerUid == req.i_PlayerUid);
			if (roomUser != null)
			{
				roomUser.PlayerToken = userToken;
				roomUser.HasSemiExit = false;
				// '룸 내 재연결'로 진입했다면 연습모드가 아직 진행중인지 여부를 클라에게 확실히 해준다.
				if (req.i_WantRoomUid > 0)
					req.o_IsPracticeMode = _isPracticeMode;
			}
			else
			{
				long buyIn = req.i_BuyIn;
				if (req.i_PlayerUid > 0 && !isPracticeAi)
				{
					// R12: 새로 앉는 유저(재접속 i_WantRoomUid > 0인데 기존 RoomUser가 없는 경우 포함)의 바이인은
					// 서버 값(스테이지 Min/Max, 서버가 넘긴 계정 머니 i_PlayerMoney)으로 검증하고, 벗어나면 입장을 거부한다.
					Protocol.ErrorCode buyInError = validateBuyIn(req.i_BuyIn, req.i_PlayerMoney);
					if (buyInError != Protocol.ErrorCode.None)
					{
						Logger.Instance.WriteInfo($"Room[{RoomUid}] Enter rejected (buy-in {buyInError}): pid={req.i_PlayerUid} wantRoom={req.i_WantRoomUid} req={req.i_BuyIn} playerMoney={req.i_PlayerMoney} min={Config.MinBuyIn} max={Config.MaxBuyIn}");
						req.o_ErrorCode = buyInError;
						return;
					}
				}

				// RoomUser 생성
				roomUser = new RoomUser()
				{
					PlayerUid = req.i_PlayerUid,
					PlayerToken = userToken,
					Nickname = req.i_Nickname,
					PortraitEx = req.i_PortraitEx,
					PlayerMoney = req.i_PlayerMoney,
					BuyIn = buyIn,
					Money = buyIn
				};
				roomUser.AutoReBuy = req.i_AutoReBuy;
				roomUser.AutoTopOff = req.i_AutoTopOff;

				if (req.i_PlayerUid < 0) //AI
					roomUser.ai = new SmartAI((AIModes)req.i_AiMode);

				_roomUsers.Add(roomUser);
			}

			int seatIdx = _seats.FindIndex(u => u != null && u.PlayerUid == req.i_PlayerUid);
			if (seatIdx != -1)
				_seats[seatIdx] = roomUser;
			else
			{
				seatIdx = _seats.IndexOf(null);
				//if (seatIdx == -1)
				//	throw new Engine.Framework.GameException((int)Protocol.ErrorCode.LogicError);
				if (seatIdx != -1)
				{
					_seats[seatIdx] = roomUser;
					_seatOccuCnt++;
				}
			}

			roomUser.SeatIdx = seatIdx;
			if (seatIdx == -1)
				roomUser.kickTime = DateTime.Now + TimeSpan.FromSeconds(MiscCDB.Instance.RoomStandingTimeoutSec);

			RoomStatus roomStatus = buildRoomStatus();
			req.o_RoomStatus = roomStatus;
			req.o_RoomUid = RoomUid;
			req.o_RoomConfig = Config;
			req.o_DevOptions = DevOptions;
			if(req.i_RoomUid > 0 && roomUser.Worker != null)
			{
				int card0 = Util.ExtractCardIds(_engine.History.HoleCards[roomUser.Worker.WorkerIdx], 0);
				int card1 = Util.ExtractCardIds(_engine.History.HoleCards[roomUser.Worker.WorkerIdx], 1);
				SetRoomStatusHoleCards(roomStatus, seatIdx, card0, card1);
			}
			if (seatIdx != -1)
				boardcastUserEnterOrSit(roomUser, isPracticeAi, req);
		}

		void boardcastUserEnterOrSit(RoomUser userEnter, bool isPracticeAi, RoomRequest rr)
		{
			// 모두에게 전송
			List<int> playerIds = new List<int>();
			foreach (RoomUser user in _roomUsers)
			{
				if (user.IsAI || user == userEnter)
					continue;
				// 연습모드시엔 타유저(Stand상태로 남아있는 유저)에게는 진행상태를 보내지 않는다.
				if (isPracticeAi && user.SeatIdx == -1)
					return;
				playerIds.Add(user.PlayerUid);
			}

			if (playerIds.Count > 0)
			{
				Protocol.Sync.RoomUserEnter msg = new Protocol.Sync.RoomUserEnter();
				msg.PlayerUid = userEnter.PlayerUid;
				msg.PlayerToken = userEnter.PlayerToken;
				msg.Nickname = userEnter.Nickname;
				msg.PortraitEx = userEnter.PortraitEx;
				msg.SeatIdx = userEnter.SeatIdx;
				msg.Money = userEnter.Money;
				Debug.WriteLine("Portrait:" + userEnter.PortraitEx);
				NotifyMessageAll(playerIds.ToArray(), msg);
			}
		}

		public void OnUserExit(RoomRequest_Exit req)
		{
			Debug.WriteLine($"Room[{RoomUid}] OnUserExit: {req.i_Nickname}(pid:{req.i_PlayerUid},token={req.i_UserToken})");

			var roomUser = _roomUsers.Find(u => u.PlayerUid == req.i_PlayerUid && (req.i_PlayerUid<0 || u.PlayerToken == req.i_UserToken));

			if (roomUser == null)
			{
				// CHECK: 진입사유 - Action Timeout으로 Kick시킨후, 소켓닫을 때 UserLayer에서는 Room으로 해당 유저 제거시도를 한다.
				// 이 비효율성은 수정이 필요.
				//Debug.WriteLine($"..Not found this player.");
				return;
			}
			req.o_ChipLeft = roomUser.Money;

			bool isSitting = roomUser.SeatIdx != -1;

			onUserExitOrStand(roomUser, true, req);

			if(_isPracticeMode && isSitting)
			{
				endPracticeMode();
			}
		}

		public void OnUserSemiExit(RoomRequest_SemiExit req)
		{
			Debug.WriteLine($"Room[{RoomUid}] OnUserSemiExit: {req.i_Nickname}(pid:{req.i_PlayerUid},token={req.i_UserToken})");

			var roomUser = _roomUsers.Find(u => u.PlayerUid == req.i_PlayerUid && (req.i_PlayerUid < 0 || u.PlayerToken == req.i_UserToken));

			if (roomUser == null)
			{
				// CHECK: 진입사유 - Action Timeout으로 Kick시킨후, 소켓닫을 때 UserLayer에서는 Room으로 해당 유저 제거시도를 한다.
				// 이 비효율성은 수정이 필요.
				//Debug.WriteLine($"..Not found this player.");
				return;
			}

			bool isSitting = roomUser.SeatIdx != -1;

			roomUser.HasSemiExit = true;
			roomUser.kickTime = DateTime.Now + TimeSpan.FromSeconds(10);
			//onUserExitOrStand(roomUser, true, req);

			if (_isPracticeMode && isSitting)
			{
				endPracticeMode();
			}
		}

		void onUserExitOrStand(RoomUser roomUser, bool isExit, RoomRequest_Exit rr = null)
		{
			bool heroExit = false;
			bool changeRoomStateNow = false;

			if (roomUser.Worker != null)
				roomUser.Worker.HasExitOrStand = true;

			if (_state == RoomStates.PredealShow || _state == RoomStates.WaitHandAction)
			{
				if (roomUser.Worker != null)
				{
					//onHandAction(roomUser.Actor, HandActionTypes.Fold, 0);

					// 현재 턴인 유저라면 자연스럽게 Fold처리 할 수 있다.
					if (roomUser.Worker.WorkerIdx == _engine.Hero && _state == RoomStates.WaitHandAction)
					{
						heroExit = true;
						if (_isComCardOpening)
							_needRefreshRoomState = true;

						changeRoomStateNow = !_isComCardOpening;
						bool sendSync = false;
						onHandAction(_engine.HeroWorker, HandActionTypes.Fold, 0, changeRoomStateNow, sendSync);
					}
					else // 그렇지 않으면 
					{
						_engine.OnNonHeroExit(roomUser.Worker.WorkerIdx);

						if (_engine.History.Winners != null)
							changeState(RoomStates.WinnerShow);

						// 자동으로 남은 유저가 승리?
						//if(_engine.BetMgr.In == 1 && _state == RoomStates.WaitHandAction)
						//	onHandAction(_engine.HeroActor, HandActionTypes.None, 0, changeRoomStateNow, false);
					}
				}
			}

			int seatIdx = roomUser.SeatIdx;

			if (isExit)
			{
				roomUser.Worker = null;
				roomUser.SeatIdx = -1;
				_roomUsers.Remove(roomUser);
			}
			else
			{
				roomUser.Worker = null;
				roomUser.SeatIdx = -1;
				roomUser.kickTime = DateTime.Now + TimeSpan.FromSeconds(MiscCDB.Instance.RoomStandingTimeoutSec);
			}

			for (int i = 0; i < _seats.Length; i++)
			{
				if (_seats[i] == roomUser)
				{
					_seats[i] = null;
					_seatOccuCnt--;
				}
			}

			// 모두에게 전송 (당사자는 이미 제외되어 있다)
			
			{
				List<int> playerIds = new List<int>();
				foreach (RoomUser user in _roomUsers)
				{
					if (user.IsAI)
						continue;
					playerIds.Add(user.PlayerUid);
				}
				//Debug.WriteLine("PlayerId:" + JsonConvert.SerializeObject(playerIds));
				if (playerIds.Count > 0)
				{
					Protocol.Sync.RoomUserExit msg = new Protocol.Sync.RoomUserExit();
					msg.SeatIdx = seatIdx;
					msg.PlayerUid = roomUser.PlayerUid;
					msg.PlayerToken = roomUser.PlayerToken;
					msg.IsHero = heroExit;
					msg.RoomStateChanged = changeRoomStateNow;
					//if (!_isComCardOpening)
					{
						RoomStatus roomStatus = buildRoomStatus();
						msg.RoomStatus = roomStatus;
					}

					NotifyMessageAll(playerIds.ToArray(), msg, 1);
				}
			}
		}

		public void OnDevCmd(RoomRequest_DevCmd rr)
		{
			switch (rr.i_Cmd)
			{
				case "Toggle_IgnoreActionTimeout":
					this.DevOptions.Flags ^= (int)RoomDevOptionFlags.IgnoreActionTimeout;
					break;
				case "Toggle_FastAI":
					this.DevOptions.Flags ^= (int)RoomDevOptionFlags.FastAI;
					break;
				case "Stand":
					{
						var roomUser = _roomUsers.Find(u => u.PlayerUid == rr.i_PlayerUid);
						if (roomUser == null)
						{
							Debug.WriteLine($"..Not found this player.");
							return;
						}
						onUserExitOrStand(roomUser, false);
						if (_isPracticeMode)
						{
							endPracticeMode();
						}
					}
					
					break;
				case "LetFirstUserLose":
					this.DevOptions.Flags ^= (int)RoomDevOptionFlags.LetFirstUserLose;
					_engine.LetFirstUserLose = this.DevOptions.Flags.HasFlag(RoomDevOptionFlags.LetFirstUserLose);
					break;
				default:
					break;
			}

		}

		public void OnUpdatePlayerMoney(RoomRequest_UpdatePlayerMoney rr)
		{
			var roomUser = _roomUsers.Find(u => u.PlayerUid == rr.i_PlayerUid && u.PlayerToken == rr.i_UserToken);
			if (roomUser == null)
			{
				Debug.Assert(false);
				rr.o_Error = (int)Protocol.ErrorCode.Fail;
				return;
			}
			roomUser.PlayerMoney = rr.i_PlayerMoney;
		}

		public void GetPlayerHoleCards(RoomRequest_GetHoleCards rr)
		{
			var roomUser = _roomUsers.Find(u => u.PlayerUid == rr.i_PlayerUid && u.PlayerToken == rr.i_UserToken);
			if (roomUser == null)
			{
				Debug.Assert(false);
				rr.o_ErrorCode = (int)Protocol.ErrorCode.Fail;
				return;
			}

			// 아마 WinnerShow일때 요청되었느나 이미 새 경기가 시작된 상황 (에러는 아님)
			if (_engine.History.CurrentRound < Round.Flop)
			{
				rr.o_ErrorCode = (int)Protocol.ErrorCode.HandActionNoEffect;
				return;
			}

			// roomUser.Worker는 WinnerShow상태에서는 이미 null로 변경되기 때문에 사용할 수 없다. 대신 History.Workers에서 찾는다.
			Worker worker = _engine.History.Workers.Find(w => w.PlayerUid == rr.i_PlayerUid && w.PlayerToken == rr.i_UserToken);
			if (worker == null)
			{
				Debug.Assert(false);
				rr.o_ErrorCode = (int)Protocol.ErrorCode.Fail;
				return;
			}
			if(!_engine.History.Folded[worker.WorkerIdx])
			{
				Debug.Assert(false);
				rr.o_ErrorCode = (int)Protocol.ErrorCode.Fail;
				return;
			}
			int[] cards = Util.CardBitsToArray(_engine.History.HoleCards[worker.WorkerIdx]);
			rr.o_HoleCard0 = cards[0];
			rr.o_HoleCard1 = cards[1];

			foreach (var user in _roomUsers)
				rr.o_UidList.Add(user.PlayerUid);
		}

		/// <summary>
		/// 연습모드 시작
		/// </summary>
		/// <param name="rr"></param>
		public void OnRequest_BeginPractice(RoomRequest_BeginPractice rr)
		{
			if(_seatOccuCnt != 1 || _seats[0] == null || _seats[0].PlayerUid != rr.i_PlayerUid)
			{
				rr.o_ErrorCode = ErrorCode.HandActionNoEffect;
				return;
			}

			if(_isPracticeMode || _state != RoomStates.None)
			{
				Debug.Assert(false);
				rr.o_ErrorCode = ErrorCode.HandActionNoEffect;
				return;
			}
			RoomUser user = _roomUsers.Find(u => u.PlayerUid == rr.i_PlayerUid);
			if(user == null)
			{
				Debug.Assert(false);
				rr.o_ErrorCode = ErrorCode.HandActionNoEffect;
				return;
			}

			beginPracticeMode();

			
			rr.o_RoomStatus = buildRoomStatus();
		}

		void beginPracticeMode()
		{
			RoomUser user = _seats[0];
			user.MoneyBackup = user.Money;
			user.Money = StageConfig.ChipsInPractice;

			//CreateAIs(4, AIModes.Smart);
			RoomRequest_Enter reqEnter = new RoomRequest_Enter()
			{
				i_WantRoomUid = this.RoomUid,
				//i_PlayerUid = -(seatIdx + 1),
				//i_Nickname = "AI_" + seatIdx,
				i_StageId = this.RoomUid / 10000,
				i_BuyIn = this.StageConfig.ChipsInPractice,
				i_AiMode = (int)AIModes.Smart,
			};

			_botNamingNo = 0;

			shuffleAiPortraitIndices();

			for (int i = 0; i < 4; i++)
			{
				++_botNamingNo;
				reqEnter.i_PlayerUid = -(i + 1);
				reqEnter.i_Nickname = formatBotName(_botNamingNo);
				reqEnter.i_PortraitEx = _practiceAiPortraitsIndices[(_botNamingNo - 1) % _practiceAiPortraitsIndices.Count];
				
				addNewUser(reqEnter, true);
			}

			_dealerIdxBackup = _dealerIdx;
			
			_isPracticeMode = true;
		}

		void shuffleAiPortraitIndices()
		{
			if (_practiceAiPortraitsIndices.Count != MiscCDB.Instance.NumOfPortraits)
			{
				_practiceAiPortraitsIndices.Clear();
				for (int i = 0; i < MiscCDB.Instance.NumOfPortraits; i++)
					_practiceAiPortraitsIndices.Add(i+1);
			}
			_practiceAiPortraitsIndices.Shuffle();
		}
		string formatBotName(int no)
		{
			return "BOT_" + no;
		}

		void endPracticeMode(bool sendSync = false)
		{
			changeState(RoomStates.None);

			// AI 모두 제거
			for (int i = _roomUsers.Count - 1; i >= 0; --i)
			{
				if (_roomUsers[i].IsAI)
				{
					_roomUsers.RemoveAt(i);
					_seatOccuCnt--;
				}
			}
			for (int i = 0; i < _seats.Length; i++)
			{
				if (_seats[i] != null && _seats[i].IsAI)
					_seats[i] = null;
			}

			// 백업된 칩으로 되돌린다.
			{
				RoomUser user = _seats[0]; // 연습모드했던 유저가 아닐 수도 있다.
				if (user != null && user.MoneyBackup > 0)
				{
					user.Money = user.MoneyBackup;
					user.MoneyBackup = 0;
				}
			}

			_dealerIdx = _dealerIdxBackup;

			_isPracticeMode = false;
			
			if(sendSync)
			{
				List<int> playerIds = new List<int>();
				foreach (RoomUser user in _roomUsers)
					if (!user.IsAI && user.SeatIdx != -1)
						playerIds.Add(user.PlayerUid);

				if (playerIds.Count > 0)
				{
					Protocol.Sync.RoomUpdateState msg = new Protocol.Sync.RoomUpdateState();
					msg.RoomStatus = buildRoomStatus();
					NotifyMessageAll(playerIds.ToArray(), msg);
				}
			}
		}

		public void OnRequest_EndPractice(RoomRequest_EndPractice rr)
		{
			if(!_isPracticeMode)
			{
				Debug.Assert(false);
				rr.o_ErrorCode = ErrorCode.HandActionNoEffect;
				return;
			}

			endPracticeMode();

			rr.o_RoomStatus = buildRoomStatus();
		}

		public void OnBuyIn(RoomRequest_BuyIn rr)
		{
			var roomUser = _roomUsers.Find(u => u.PlayerUid == rr.i_PlayerUid && u.PlayerToken == rr.i_UserToken);
			if (roomUser == null)
			{
				Debug.Assert(false);
				rr.o_Error = (int)Protocol.ErrorCode.Fail;
				return;
			}
			if (roomUser.IsWorker)
			{
				Debug.Assert(false);
				rr.o_Error = (int)Protocol.ErrorCode.Fail;
				return;
			}

			roomUser.PlayerMoney = rr.i_PlayerCurMoney;
			if (rr.i_Chips == 0) // Auto바이인이 켜져 있어 서버에게 BuyIn을 요청한 경우
			{
				if (roomUser.AutoReBuy || roomUser.AutoTopOff)
				{
					if (autoBuyIn(roomUser))
						rr.o_ResultChips = roomUser.Money;
				}
			}
			else
			{
				// R12: 재바이인도 서버 값(스테이지 Min/Max, 서버 계정 머니 i_PlayerCurMoney)으로 검증하고, 벗어나면 거부한다.
				// (기존: Math.Max(Money, i_Chips)만 해서 최대 바이인·보유 머니 검증이 없었다.)
				Protocol.ErrorCode buyInError = validateBuyIn(rr.i_Chips, roomUser.PlayerMoney);
				if (buyInError != Protocol.ErrorCode.None)
				{
					Logger.Instance.WriteInfo($"Room[{RoomUid}] BuyIn rejected ({buyInError}): pid={rr.i_PlayerUid} req={rr.i_Chips} playerMoney={roomUser.PlayerMoney} min={Config.MinBuyIn} max={Config.MaxBuyIn}");
					rr.o_Error = (int)buyInError;
					rr.o_ResultChips = roomUser.Money;
					return;
				}
				roomUser.Money = Math.Max(roomUser.Money, rr.i_Chips);
				rr.o_ResultChips = roomUser.Money;
			}

			if (rr.i_IsSitting)
			{
				var errorCode = trySit(rr.i_PlayerUid, rr.i_UserToken, out rr.o_SeatIdx, rr);
				if (errorCode != Protocol.ErrorCode.None)
					rr.o_Error = (int)errorCode;
			}
		}

		/// <summary>스테이지 최대 바이인(0 이하이거나 최소보다 작으면 제한 없음).</summary>
		long maxBuyIn
		{
			get { return (Config.MaxBuyIn > 0 && Config.MaxBuyIn >= Config.MinBuyIn) ? Config.MaxBuyIn : long.MaxValue; }
		}

		/// <summary>
		/// R12 바이인 검증(서버 값 기준). MinBuyIn <= requested <= MaxBuyIn 이고 requested <= 보유 머니여야 한다.
		/// 보유 머니 부족이면 NotEnoughMoney, 범위 밖이면 InvalidValue.
		/// </summary>
		Protocol.ErrorCode validateBuyIn(long requested, long playerMoney)
		{
			if (requested <= 0 || requested < Config.MinBuyIn || requested > maxBuyIn)
				return Protocol.ErrorCode.InvalidValue;
			if (requested > playerMoney)
				return Protocol.ErrorCode.NotEnoughMoney;
			return Protocol.ErrorCode.None;
		}

		bool autoBuyIn(RoomUser roomUser)
		{
			// 연습모드중엔 BuyIn금지
			if (_isPracticeMode)
				return false;

			if (roomUser.Worker != null) // 경기중은 BuyIn금지
				return false;

			if (roomUser.IsAI && roomUser.Money < Config.SBlind * 2)
			{
				roomUser.Money = Config.MinBuyIn * 4;
				return true;
			}

			if (roomUser.AutoTopOff && roomUser.Money < roomUser.BuyIn)
			{
				// BuyIn으로 채운다. (R12: 최대 바이인을 넘지 않게)
				if (roomUser.PlayerMoney >= roomUser.BuyIn)
				{
					roomUser.Money = Math.Min(roomUser.BuyIn, maxBuyIn);
					return true;
				}
				// 부족하면 Min이상으로 채운다.
				if (roomUser.PlayerMoney >= Config.MinBuyIn)
				{
					roomUser.Money = roomUser.PlayerMoney;
					return true;
				}
			}
			// 돈 없어지면 BuyIn세팅만큼 채운다.
			if(roomUser.AutoReBuy && roomUser.Money < Config.SBlind * 2)
			{
				long userBuyIn = Math.Min(Math.Max(roomUser.BuyIn, Config.MinBuyIn), maxBuyIn);
				if(roomUser.PlayerMoney >= userBuyIn)
				{
					roomUser.Money = userBuyIn;
					return true;
				}
			}
			return false;
		}

		public void OnHandAction(LayerUpdateTP tp, RoomRequest_Action rr)
		{
			if (_isPracticeMode)
				rr.o_IsPracticeMode = true;

			var roomUser = _roomUsers.Find(u => u.PlayerUid == rr.i_PlayerUid && u.PlayerToken == rr.i_UserToken);
			if(roomUser == null)
			{
				// 만약 진입하면 이 에러라도 보낸다.
				rr.o_ErrorCode = Protocol.ErrorCode.CannotFind;
				Debug.Assert(false);
				return;
			}

			if (roomUser.Worker == null)
			{
				// 남은 베팅 플레이어가 룸을 떠난 경우, 폴드처리되면서 승리하고 WaitBuyIn 또는 None상태가 된 경우
				rr.o_ErrorCode = Protocol.ErrorCode.HandActionNoEffect;
				return;
			}

			// 검증
			if (_engine.HeroWorker == null || !isHandActionPossibleRound(_engine.History.CurrentRound))
			{
				rr.o_ErrorCode = Protocol.ErrorCode.HandActionNotAllowed;
				return;
			}
			if(_engine.HeroWorker != roomUser.Worker)
			{
				rr.o_ErrorCode = Protocol.ErrorCode.IsNotYourTurn;
				return;
			}

			// 이미 끝났음. 남은 베팅 플레이어(다음 턴 예정자)가 룸을 떠난 경우, 폴드처리되면서 자동 승리하는 경우
			if(_engine.BetMgr.In <= 1)
			{
				Debug.Assert(false);
				rr.o_ErrorCode = Protocol.ErrorCode.HandActionNoEffect;
				return;
			}

			// R10: 연속 자동 액션 카운팅 (무한 참가 방지). 클라 자동 체크·폴드는 +1, 직접 액션은 리셋.
			// 임시 가정: 권장안 — 자동 체크도 미응답으로 센다(연속 기준). sit-out 도입 전까지는 기준 초과 시 핸드 종료 후 퇴장.
			if (rr.i_IsAuto && (rr.i_HandActionType == HandActionTypes.Fold || rr.i_HandActionType == HandActionTypes.Check))
				roomUser.AutoFoldCount++;
			else
				roomUser.AutoFoldCount = 0;

			bool hadSpent = roomUser.HasSpentSinceMatchStart; // 통계를 위한

			onHandAction(roomUser.Worker, rr.i_HandActionType, rr.i_Money, true, true, rr);

			if (!hadSpent && roomUser.HasSpentSinceMatchStart)
				rr.o_IsFirstSpent = true;
		}


		public void OnRoomRequest_PlayerUidList(RoomRequest_RoomUserList rr)
		{
			foreach (var user in _roomUsers)
				rr.o_UidList.Add(user.PlayerUid);
		}

		bool isHandActionPossibleRound(Round round)
		{
			return Round.Preflop <= round && round <= Round.River;
		}

		
		public void ExecuteAllRequests()
		{
			int max = Requests.Count;
			for(int i=0; i<max; i++)
			{
				RoomRequest req;
				if (!Requests.TryTake(out req))
					break;

				// 요청 단위 예외 격리: 한 요청의 예외가 방의 나머지 요청 처리를 막거나 콜백을 잃지 않게 한다.
				// (RoomLayer는 방 단위로만 잡는다.) 예외 난 요청은 오류를 채워 콜백을 반드시 돌려준다.
				try
				{
					req.OnExecute(this);
				}
				catch (Exception e)
				{
					Logger.Instance.WriteError($"Room[{RoomUid}] request {req.GetType().Name} failed: {e}");
					req.SetError(e);
					req.NeedRetry = false;
					var enterReq = req as RoomRequest_Enter;
					if (enterReq != null && enterReq.o_ErrorCode == Protocol.ErrorCode.None)
						enterReq.o_ErrorCode = req.ErrorCode;
				}
				if (req.NeedRetry)
				{
					req.NeedRetry = false;
					Singleton<RoomLayer>.Instance.Request(req);
				}
				else
				{
					req.UserTask.PostMessage(req.Callback);
				}
			}
			
		}

		//int intStateTime = 0;

		public void OnUpdate()
        {
			NeedUpdate = false;

			DateTime nowTime = DateTime.Now;
			float deltaTime = (float)(nowTime - _prevTime).TotalSeconds;
			_prevTime = nowTime;
#if DEBUG
			if (deltaTime > 0.1f)
				deltaTime = 0.1f;
#endif

			_localTime += deltaTime;
			_stateTime += deltaTime;
			_tenSecTimer += deltaTime;

			//if (intStateTime != (int)_stateTime)
			//{
			//	intStateTime = (int)_stateTime;
			//	Console.WriteLine("StateTime:" + intStateTime);
			//}
			if (_tenSecTimer > 10)
			{
				_tenSecTimer = 0;

				if (tryKickSemiExitUser())
					return;

				onEvery10Sec();
			}
			

			if (_state == RoomStates.None)
				onUpdateState_None();

			//if (_state == RoomStates.StartBuffer)
			//	onUpdateState_StartBuffer();
			//else
			if (_state == RoomStates.PredealShow)
				onUpdateState_PredealShow();
			else if (_state == RoomStates.WaitHandAction)
				onUpdateState_WaitHandAction();
			else if (_state == RoomStates.WinnerShow)
				onUpdateState_WinnerShow();
			else if (_state == RoomStates.WaitBuyIn)
				onUpdateState_WaitBuyIn();
		}

		bool tryKickSemiExitUser()
		{
			foreach(var roomUser in _roomUsers)
			{
				if (roomUser.HasSemiExit && roomUser.kickTime < DateTime.Now)
				{
					onUserExitOrStand(roomUser, true, null);
					return true;
				}
			}
			return false;
		}

		void onEvery10Sec()
		{
			DateTime curTime = DateTime.Now;

			for(int i=_roomUsers.Count-1; i>=0; --i)
			{
				var user = _roomUsers[i];
				
				if (user.SeatIdx == -1 && user.kickTime < curTime)
				{
					Logger.Instance.WriteInfo($"Room[{RoomUid}] OnUserExit By kickTime: {user.Nickname}({user.PlayerUid})");
					_roomUsers.RemoveAt(i);
					Api.RoomKickOut(user.PlayerUid, user.PlayerToken, false);
				}
			}
		}

		// AI 액션 여부 결정
		bool updateAiPlayerAction()
		{
			if (_state == RoomStates.WaitHandAction
				&& _engine.HeroWorker.IsAI)
			{
				float aiTimeout = _isPracticeMode ? Engine.Framework.Api.Random.Next(2000,3000)/1000.0f : 7;
				if (this.DevOptions.Flags.HasFlag(RoomDevOptionFlags.FastAI))
					aiTimeout = 0.5f;
				if (_engine.History.CurrentActions.Count == 0 && _engine.History.CurrentRound >= Round.Flop)
				{
					aiTimeout += (_engine.History.CurrentRound == Round.Flop) ? Const.FlopCardShowDT : Const.OneCardShowDT;
				}

				if (_engine.History.Folded[_engine.Hero])
				{
					return true;
				}

				if (_stateTime > aiTimeout/* || this.FinishQuick*/)
				{
					HandActionTypes actionType;
					long amount;
					_seats[_engine.HeroWorker.SeatIdx].ai.GetAction(_engine, _engine.HeroWorker, out actionType, out amount);
					if (actionType == HandActionTypes.Call && amount == 0)
						actionType = HandActionTypes.Check;
					onHandAction(_engine.HeroWorker, actionType, amount);

					return true;
					//refreshState();

				}
			}
			return false;
		}

		struct StateParam
		{
			public int RoundSkipForWinnerShow;
		}
		StateParam _stateParam;

		// HandAction을 처리하고 boardcast
		void onHandAction(Worker hero, HandActionTypes actionType, long amount, bool changeRoomState = true, bool sendSync = true, RoomRequest_Action rr = null)
		{
			HoldemLogic.Action action = new HoldemLogic.Action(hero.WorkerIdx, hero.Name, actionType, amount);

			ulong prevBoard = _engine.History.Board;

			_engine.AddAction(action);

			ulong nowBoard = _engine.History.Board;

			if (rr != null)
			{
				rr.o_FixedMoney = action.Amount;
				rr.o_TotalSpent = _engine.BetMgr.committedTotal[hero.WorkerIdx];
			}
			// 테이블 칩의 단일 출처는 Worker.Money다. 핸드 중에는 표시용으로 따라가기만 하고,
			// 핸드 종료 정산은 onEnterState_WinnerShow에서 roomUser.Money = worker.Money로 한 번만 반영한다(R3).
			RoomUser roomUser = _seats[hero.SeatIdx];
			if (roomUser != null && roomUser.PlayerToken == hero.PlayerToken)
				roomUser.Money = hero.Money;

			//refreshRoomState();

			if (_engine.History.Winners != null && prevBoard != nowBoard)
				_stateParam.RoundSkipForWinnerShow = HoldemHand.Hand.BitCount(prevBoard ^ nowBoard);

			if (changeRoomState)
			{
				if (_engine.History.Winners != null)
					changeState(RoomStates.WinnerShow);
				else
					changeState(RoomStates.WaitHandAction);
			}

			bool roundChanged = (_engine.History.CurrentRound == Round.Flop
				|| _engine.History.CurrentRound == Round.Turn
				|| _engine.History.CurrentRound == Round.River)
				&& _engine.History.CurrentActions.Count == 0;
			long betMoneyThisRound = _engine.BetMgr.committedThisRound[hero.WorkerIdx];

			if (sendSync)
			{
				RoomStatus roomStatus = buildRoomStatus();
				if (rr != null)
				{
					rr.o_RoomStatus = roomStatus;
					// E7: HistoryInfo(전원 홀카드 포함)는 클라이언트로 보내지 않는다. 디버깅은 서버 로그(WinnerShow 시 파일)로만.
				}
				sendSyncHandAction(hero, actionType, roundChanged, action.Amount, betMoneyThisRound, roomStatus, rr);
			}

			if (_engine.History.Winners != null)
			{
				foreach (var seat in _seats)
				{
					if (seat != null)
					{
						seat.Worker = null;
						//seat.MatchNo = 0;
					}
				}
			}
		}

		void sendSyncPreflop()
		{
			// Broardcast RoomPreflop
			List<int> playerIds = new List<int>();
			foreach (RoomUser user in _roomUsers)
			{
				if (user.IsAI)
					continue;

				// 연습모드시엔 타유저(Stand상태로 남아있는 유저)에게는 진행상태를 보내지 않는다.
				if (_isPracticeMode && user.SeatIdx == -1)
					continue;

				playerIds.Add(user.PlayerUid);
			}
			if (playerIds.Count == 0)
				return;

			Protocol.Sync.RoomPreflop msg = new Protocol.Sync.RoomPreflop();
			msg.HeroSeat = _engine.Workers[_engine.History.Hero].SeatIdx;

			// Preflop전에 승자가 있는 경우만 RoomStatus를 보낸다.
			if (_engine.History.Winners != null)
				msg.RoomStatusIfHasWinner = buildRoomStatus();

			// E7: HistoryInfo(전원 홀카드 포함) 전송 제거.

			NotifyMessageAll(playerIds.ToArray(), msg);
		}

		void sendSyncHandAction(Worker hero, HandActionTypes actionType, bool roundChanged, long betMoney, long betThisRound, RoomStatus roomStatus, RoomRequest_Action rr)
		{
			List<int> playerIds = new List<int>();
			foreach (RoomUser user in _roomUsers)
			{
				if (user.IsAI)
					continue;
				// 본인 것은 Response로 처리되니 스킵. 단 서버가 대신 한 액션(타임아웃, rr == null)은 본인도 받아야 한다(R9: 타임아웃 후에도 자리에 남음).
				if (rr != null && user.Worker == hero)
					continue;

				// 연습모드시엔 타유저(Stand상태로 남아있는 유저)에게는 진행상태를 보내지 않는다.
				if (_isPracticeMode && user.SeatIdx == -1)
					continue;

				playerIds.Add(user.PlayerUid);
			}
			if (playerIds.Count == 0)
				return;

			Protocol.Sync.RoomHandAction msg = new Protocol.Sync.RoomHandAction();
			msg.SeatIdx = hero.SeatIdx;
			msg.PlayerToken = hero.PlayerToken;
			msg.ActionType = (int)actionType;
			msg.BetMoney = betMoney;
			msg.RoomStatus = roomStatus;
			// E7: HistoryInfo(전원 홀카드 포함) 전송 제거.
			NotifyMessageAll(playerIds.ToArray(), msg);
			
		}

		void autoBuyIn(int matchNo)
		{
			for (int i = 0; i < _seats.Length; i++)
			{
				var seat = _seats[i];
				if (seat == null)
					continue;
				if (seat.MatchNo != matchNo)
					continue;
				autoBuyIn(seat);
			}
		}

		//bool allUsersHasMoney()
		//{
		//	for (int i = 0; i < _seats.Length; i++)
		//	{
		//		var seat = _seats[i];
		//		if (seat.Money < Config.SBlind * 2)
		//			return false;
		//	}
		//	return true;
		//}

		void countUsersCanStart(out int totalSitUsers, out int cntCanStart)
		{
			totalSitUsers = 0;
			cntCanStart = 0;
			for (int i = 0; i < _seats.Length; i++)
			{
				var seat = _seats[i];
				if (seat == null)
					continue;

				totalSitUsers++;

				//if (seat.IsAI)
				//{
				//	cntCanStart++;
				//	continue;
				//}
				// 칩이 충분한가
				if (seat.Money >= Config.SBlind * 2)
					cntCanStart++;
			}
		}

		void startNewHand()
		{
			_localTime = 0;
			_stateTime = 0;
			_recentUserEnterLocalTime = 0;

			// 경기 번호
			_matchNo++;

			// 딜러 위치: 다음 좌석 중 이번 핸드에 참가하는(칩이 BB 이상) 좌석.
			// (기존: 빈 좌석만 건너뛰어 참가하지 않는 좌석이 버튼이 될 수 있었고, 그러면 HandEngine의 버튼 인덱스가 이전 값으로 남았다.)
			for (int i = 0; i < _seats.Length; i++)
			{
				_dealerIdx = (_dealerIdx + 1) % _seats.Length;
				if (_seats[_dealerIdx] != null && _seats[_dealerIdx].Money >= Config.SBlind * 2)
					break;
			}

			
			// 포커 워커 생성
			List<Worker> workers = new List<Worker>();
			int workerIdx = 0;
			for (int i = 0; i < _seats.Length; i++)
			{
				var user = _seats[i];
				if (user == null)
					continue;

				// AI는 자동 buyin
				//if (user.IsAI && user.Money < Config.SBlind * 2)
				//	user.Money = Config.MinBuyIn;

				//if (user.Money < Config.SBlind * 2)
				//	autoBuyIn(user);

				if (user.Money < Config.SBlind * 2)
				{
					continue;
				}

				user.MatchNo = _matchNo;
				user.HasSpentSinceMatchStart = false;

				Worker worker = new Worker(workerIdx++, user.PlayerUid, user.PlayerToken, user.Nickname, i, user.Money, user.IsAI);
				workers.Add(worker);

				user.Worker = worker;
			}
			if (workers.Count < 2)
				throw new Exception("Worker cnt less then 2.");

			var handHistory = new HandHistory(workers.ToArray(), (ulong)_matchNo, (uint)_dealerIdx, new long[] { Config.SBlind, Config.SBlind * 2}, 0, BettingLimitType.NoLimit);

			_engine.IsPracticeMode = _isPracticeMode;

			_engine.StartHand(handHistory, onRoomEvent);

			// SB, BB는 별도 Action이 없으므로 User의 Money를 직접 까준다(Worker.Money는 이미 줄어들어 있다).
			foreach(var action in _engine.History.PredealActions)
			{
				var worker = _engine.Workers[action.WorkerIdx];
				var user = _seats[worker.SeatIdx];

				user.Money -= action.Amount;
				user.PlayerMoney -= action.Amount;

				if (user.PlayerUid > 0 && !_isPracticeMode) // AI는 제외
				{
					var ctx = new RoomSpentMoneySaveContext();
					ctx.PlayerUid = user.PlayerUid;
					ctx.SpentChips = action.Amount;
					if (!user.HasSpentSinceMatchStart)
					{
						ctx.isFirstSpent = true;
						user.HasSpentSinceMatchStart = true;
					}
					Api.RoomSpendMoney(ctx);
				}
			}
		}

		void onRoomEvent(RoomEvent e)
		{
			switch (e.Type)
			{
				case RoomEventTypes.ActionCorrected:
					// R13: 부적합 액션 보정 기록
					Logger.Instance.WriteInfo($"Room[{RoomUid}] match={_matchNo} ActionCorrected {e.DebugMsg}");
					break;
				case RoomEventTypes.ChipMismatch:
					// R2: 칩 보존 실패(로직 오류)
					Logger.Instance.WriteError($"Room[{RoomUid}] match={_matchNo} ChipMismatch {e.DebugMsg}");
					break;
			}
		}

		Protocol.Entities.RoomStatus buildRoomStatus()
		{
			Protocol.Entities.RoomStatus roomStatus = new Protocol.Entities.RoomStatus();
			var curTime = DateTime.Now;
			roomStatus.Time = $"{curTime.Minute}분{curTime.Second}초({curTime.Millisecond})";
			roomStatus.MatchNo = this._matchNo;
			roomStatus.RoomUid = this.RoomUid;
			roomStatus.Dealer = _dealerIdx;
			//for (int i = 0; i < Const.MaxPlayerCnt; i++)
			//	roomStatus.Seats.Add((Protocol.Entities.Seat)null);

			var history = _engine.History;
			var betMgr = _engine.BetMgr;


			roomStatus.RoomState = (int)_state;
			roomStatus.StateTime = _stateTime;
			roomStatus.Round = (_state == RoomStates.None) ? (int)Round.Over : (int)history.CurrentRound;

			// Seat목록
			for (int i = 0; i < _seats.Length; i++)
			{
				var seatFrom = _seats[i];
				var seatTo = new Protocol.Entities.Seat() { SeatIdx = i };

				if (seatFrom != null)
				{
					seatTo.PlayerUid = seatFrom.PlayerUid;
					seatTo.PlayerToken = seatFrom.PlayerToken;
					seatTo.Nickname = seatFrom.Nickname;
					seatTo.PortraitEx = seatFrom.PortraitEx;
					seatTo.IsWorker = seatFrom.IsWorker;

					if (seatFrom.IsWorker)
					{
						seatTo.HasFold = history.Folded[seatFrom.Worker.WorkerIdx];
						seatTo.Money = seatFrom.Worker.Money;
						seatTo.CallAmount = betMgr.MostCommitted - betMgr.committedTotal[seatFrom.Worker.WorkerIdx];
						seatTo.CommittedThisRound = betMgr.committedThisRound[seatFrom.Worker.WorkerIdx];
						seatTo.LastAction = (int)betMgr.lastActionThisRound[seatFrom.Worker.WorkerIdx];
					}
					else
					{
						seatTo.Money = seatFrom.Money;
						seatTo.CallAmount = 0;
						seatTo.CommittedThisRound = 0;
						seatTo.LastAction = (int)HandActionTypes.None;
					}
				}
				// 이후 해당 유저의 카드만 지정하여 보내야 한다.
				seatTo.HoleCard0 = seatTo.HoleCard1 = -1;
				roomStatus.Seats.Add(seatTo);
			}

			if (_state != RoomStates.None && _state != RoomStates.WaitBuyIn)
			{
				roomStatus.MinRaise = betMgr.MinRaise;

				// community cards
				if (history.Flop != 0)
					roomStatus.CommCards.AddRange(Util.CardBitsToArray(history.Flop).ToList());
				if (history.Turn != 0)
					roomStatus.CommCards.Add(Util.ExtractCardIds(history.Turn, 0));
				if (history.River != 0)
					roomStatus.CommCards.Add(Util.ExtractCardIds(history.River, 0));

				// 베팅 레벨
				roomStatus.BetLevel = history.CurrentBetLevel;
				// 현재 턴
				roomStatus.HeroSeat = _engine.Workers[history.Hero].SeatIdx;
				// 팟
				roomStatus.TotalPot = _engine.PotMgr.Total;
				roomStatus.PrevTotalPot = betMgr.TotalCommitedUpToLastRound;
				roomStatus.Pots.Clear();
				foreach (var pot in _engine.PotMgr.Pots)
					roomStatus.Pots.Add(pot.Size);
			}

			if (_state != RoomStates.None && _state != RoomStates.WaitBuyIn && history.Winners != null)
			{
				var judges = roomStatus.Judges;
				for (int iWorker = 0; iWorker < history.Workers.Length; iWorker++)
				{
					var worker = history.Workers[iWorker];

					var judge = new JudgeInfo() { SeatIdx = worker.SeatIdx, PlayerToken = worker.PlayerToken, HoleCard0 = -1, HoleCard1 = -1 };
					// ShowDown
					if (!history.Folded[worker.WorkerIdx])
					{
						// 쇼다운일 때만 공개(R6 일부). 폴드 승리 승자의 카드는 Const.HideFoldWinnerHoleCards가 true일 때 숨긴다.
						bool showCards = history.ShowDown;
						if (!showCards && !Const.HideFoldWinnerHoleCards && history.MergedWinners.FindIndex(w => w.WorkerIdx == iWorker) != -1)
							showCards = true;

						if (showCards)
						{
							ulong holeCardBits = history.HoleCards[iWorker];
							int[] holdCards = Util.CardBitsToArray(holeCardBits);
							judge.HoleCard0 = holdCards[0];
							judge.HoleCard1 = holdCards[1];
							judge.Score = history.Scores[iWorker];
							//int numCards = 2 + (history.Flop == 0 ? 0 : 3) + (history.Turn == 0 ? 0 : 1) + (history.River == 0 ? 0 : 1);
						}
					}
					judges.Add(judge);
				}
				foreach (var winner in history.MergedWinners)
				{
					var judge = roomStatus.Judges[winner.WorkerIdx];
					judge.IsWinner = true;
					judge.WinMoney = winner.Amount; // 언콜드 반환은 포함하지 않는다(반환분은 Seat.Money에 반영됨)
					if (judge.HoleCard0 != -1) // 카드를 공개하지 않은 승자는 족보 점수도 보내지 않는다
						judge.Score = winner.Score;
				}

			}
			return roomStatus;
		}

		static public void SetRoomStatusHoleCards(Protocol.Entities.RoomStatus status, int seatIdx, int card0, int card1)
		{
			for (int i = 0; i < status.Seats.Count; i++)
			{
				var seatTo = status.Seats[i];
				if (i == seatIdx && seatTo != null)
				{
					seatTo.HoleCard0 = card0;
					seatTo.HoleCard1 = card1;
				}
				else
				{
					seatTo.HoleCard0 = -1;
					seatTo.HoleCard1 = -1;
				}
			}
		}

		public void WriteRoomLog()
		{
		}
	}
}
