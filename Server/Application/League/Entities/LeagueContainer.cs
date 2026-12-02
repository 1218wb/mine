using Basis.CDB;
using Basis.Data.Models;
using Engine.Framework;
using Engine.Framework.Utils;
using Newtonsoft.Json;
using Protocol.Entities;
using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace League.Entities
{
	public partial class LeagueContainer : IErrorHandler
	{
		public static LeagueContainer Instance;

		int _dayNo;
		int _dayNoForSettle;
		//bool _isOddDay;


		public class Tier
		{
			public List<Zone> Zones = new List<Zone>();

			public int TierNo;
			public int MaxPlayers;

			public Zone AddPlayer(ZPlayer player)
			{
				Zone zone = (Zones.Count == 0) ? null : Zones[Zones.Count - 1];
				if (zone == null || zone.Players.Count >= MaxPlayers)
				{
					zone = new Zone(TierNo, Zones.Count, MaxPlayers);
					Zones.Add(zone);
				}
				zone.Players.Add(player);
				player.ZoneIdx = zone.ZoneIdx;

				return zone;
			}
			public Zone RestorePlayer(ZPlayer player)
			{
				if (player.ZoneIdx > 10000 || player.ZoneIdx < 0)
					throw new Exception("[LeagueServer] Restore Player Error - Invalid ZoneIdx:" + player.ZoneIdx);
				if (Zones.Count < player.ZoneIdx + 1)
				{
					for (int i = Zones.Count; i < player.ZoneIdx + 1; i++)
						Zones.Add(new Zone(TierNo, i, MaxPlayers));
				}
				Zone zone = Zones[player.ZoneIdx];
				zone.Players.Add(player);
				if (zone.Players.Count > 50)
					throw new Exception("[LeagueServer] Restore Player Error - Too many players. ");
				return zone;
			}
		}
		public List<Tier> _tiers = new List<Tier>();

		Dictionary<int, ZPlayer> _allPlayers = new Dictionary<int, ZPlayer>();
		Dictionary<int, ZPlayer> _allPlayersPrevDay;
		//정산기간중 획득한 스코어들
		Dictionary<int, KeyValuePair<DateTime, long>> _scoresOnSettlement = new Dictionary<int, KeyValuePair<DateTime, long>>();

		public enum States
		{
			Normal,
			PayReward,
			PrepareZone,
		}
		States _state;
		public States State { get { return _state; } }

		int _reqSeq;

		public LeagueContainer()
		{
			Instance = this;
		}
		public void Init(int dayNo)
		{
			_dayNo = dayNo;
			_dayNoForSettle = dayNo;

			var leagueDefs = LeagueCDB.Instance.GetAllDefs();

			foreach(var leagueDef in leagueDefs)
			{
				Tier tier = new Tier() { TierNo = leagueDef.Id, MaxPlayers = leagueDef.GroupCnt };
				_tiers.Add(tier);
			}
		}

		public void OnError(int errorCode, string errorDesc, string stackInfo)
		{
			Protocol.ErrorCode code = (Protocol.ErrorCode)errorCode;
			Console.WriteLine($"Error[{code.ToString()}] {errorDesc} \r\n{stackInfo}");
		}

		public void IncReqSeq()
		{
			_reqSeq++;
		}

		public void OnRequest_WinMoney(LeagueRequest_WinMoney req)
		{
			DateTime currTime = ServerClock.Time;

			req.o_IsSettleMode = _state != States.Normal;
			req.o_DayNo = _dayNo;
			req.o_TimeStamp = currTime;
			req.o_ErrorCode = Protocol.ErrorCode.None;

			switch (_state)
			{
				case States.Normal:
					{
						ZPlayer zonePlayer;
						bool exists = _allPlayers.TryGetValue(req.i_PlayerUid, out zonePlayer);
						Debug.Assert(exists);
						// 로그인 상태가 아니라서 allPlayers엔 없으나, 로그인 유저들(UserTask._loginUsers)에서 삭제된 직후
						// 잠깐동안 좀비로 룸에 남아있거나, 테스트 또는 정책상 일부러 RoomUser를 남겨놓는 경우
						if (!exists)
						{
							req.o_ErrorCode = Protocol.ErrorCode.PlayerNotFound;
							return;
						}
						Zone zone = findZone(zonePlayer.TierNo, zonePlayer.ZoneIdx);
						Debug.Assert(zone != null);
						if (zone == null)
						{
							req.o_ErrorCode = Protocol.ErrorCode.Fail;
							return;
						}
						long addScore = Math.Max(1, req.i_WinMoney * LeagueCDB.Instance.GetDef(zonePlayer.TierNo).RewardsSavingPercent / 10000);
						zonePlayer.Score += addScore;
						zonePlayer.ScoreTime = currTime.Ticks;
						req.o_FinalScore = zonePlayer.Score;
						req.o_currTierNo = zonePlayer.TierNo;
						req.o_ZoneStatus = buildZoneStatus(zone);
						req.o_ZoneStatusPartial = buildZoneStatusPartial(zone, zonePlayer);
						break;
					}
				case States.PayReward:
					{
						saveScoreOnSettlement(req, currTime);

						req.o_ZoneStatus = new LeagueZoneStatus() { IsSettlement = 1 };
						
						break;
					}
				case States.PrepareZone:
					{
						saveScoreOnSettlement(req, currTime);

						// _allPlayers가 재구축중인 상태
						ZPlayer zonePlayer;
						if (_allPlayers.TryGetValue(req.i_PlayerUid, out zonePlayer))
						{
							zonePlayer.Score += req.i_WinMoney * LeagueCDB.Instance.GetDef(zonePlayer.TierNo).RewardsSavingPercent / 10000;
							zonePlayer.ScoreTime = currTime.Ticks;
						}
						req.o_ZoneStatus = new LeagueZoneStatus() { IsSettlement = 1 };

						
						break;
					}
			}
		}

		void saveScoreOnSettlement(LeagueRequest_WinMoney req, DateTime currTime)
		{
			ZPlayer playerPrevDay;
			if(!_allPlayersPrevDay.TryGetValue(req.i_PlayerUid, out playerPrevDay))
			{
				Debug.Assert(false);
				return;
			}
			int tierNo = MathUtil.Clamp(playerPrevDay.TierNo, 1, _tiers.Count);
			long addScore = Math.Max(1, req.i_WinMoney * LeagueCDB.Instance.GetDef(playerPrevDay.TierNo).RewardsSavingPercent / 10000);
			long finalScore;
			KeyValuePair<DateTime, long> scoreAndTime;
			if (_scoresOnSettlement.TryGetValue(req.i_PlayerUid, out scoreAndTime))
			{
				finalScore = scoreAndTime.Value + addScore;
				_scoresOnSettlement[req.i_PlayerUid] = new KeyValuePair<DateTime, long>(ServerClock.Time, finalScore);
			}
			else
			{
				finalScore = addScore;
				_scoresOnSettlement.Add(req.i_PlayerUid, new KeyValuePair<DateTime, long>(ServerClock.Time, finalScore));
			}
			req.o_FinalScore = finalScore;
		}

		public void OnRequest_Login(LeagueRequest_Login req)
		{
			if (_state != States.Normal)
				req.o_IsSettleMode = true;
			req.o_DayNo = _dayNo;
			req.o_LeagueBeginTime = League.Api.LeagueDayNoToDate(_dayNo);
			req.o_LeagueEndTime = League.Api.LeagueEndTime(_dayNo);

			if (req.i_Tier2 > _tiers.Count)
				req.i_Tier2 = _tiers.Count;
			if (req.i_Tier > _tiers.Count)
				req.i_Tier = _tiers.Count;

			switch (_state)
			{
				case States.Normal: // 정상 운영중
					{
						// 입력으로 들어온 DB리그데이터가 Resolve가 필요한지 결정해줘야 한다.
						bool needResolve = (req.i_Tier2 > 0);
						if (needResolve)
						{
							req.o_DoResolve = true; // 게임서버측에서 Resolve하게 유도한다. 'Normal'상태일 때만 가능.
						}
						int tierNo = needResolve ? req.i_Tier2 : req.i_Tier;
						long score = needResolve ? req.i_Score2 : req.i_Score;
						DateTime time = needResolve ? req.i_ScoreTime2 : req.i_ScoreTime;
						Debug.Assert(tierNo > 0);
						tierNo = MathUtil.Clamp(tierNo, 1, _tiers.Count);

						if (tierNo > _tiers.Count)
							tierNo = _tiers.Count;

						// 오늘 두번째 로그인이라면 이미 등록되어 있다. 점수를 갱신한다.
						ZPlayer zonePlayer;
						if (_allPlayers.TryGetValue(req.i_PlayerUid, out zonePlayer))
						{
							if (zonePlayer.PortraitNo != req.i_PortraitNo)
							{
								zonePlayer.PortraitNo = req.i_PortraitNo;
								req.o_ZoneModified = true;
							}
							if (zonePlayer.Score != score)
							{
								zonePlayer.Score = score;
								zonePlayer.ScoreTime = time.Ticks;
								req.o_ZoneModified = true;
							}
						}
						else
						{
							zonePlayer = new ZPlayer() { PlayerUid = req.i_PlayerUid, Nickname = req.i_Nickname, PortraitNo = req.i_PortraitNo, FbUserId = req.i_FbUserId,
																							Score = score, ScoreTime = time.Ticks, TierNo = tierNo, ZoneIdx = -1 };
							if (zonePlayer.TierNo > _tiers.Count)
								zonePlayer.TierNo = _tiers.Count;

							_allPlayers.Add(req.i_PlayerUid, zonePlayer);
							_tiers[tierNo - 1].AddPlayer(zonePlayer);
							req.o_ZoneModified = true;

							Queries.BackupLeaguePlayerQuery backupLeaguePlayer = new Queries.BackupLeaguePlayerQuery() { i_zonePlayer = zonePlayer };
							backupLeaguePlayer.ExecuteAsync(this);
						}
						Zone zone = findZone(zonePlayer.TierNo, zonePlayer.ZoneIdx);
						req.o_ZoneStatus = buildZoneStatus(zone);
						req.o_ZoneStatusPartial = buildZoneStatusPartial(zone, zonePlayer);
						return;
					}
				case States.PayReward: // 정산중 - 보상처리
					{
						// 정산중 점수획득하는 유저들을 위해 정보저장. 사실 Tier정보만 필요함.
						if (!_allPlayersPrevDay.ContainsKey(req.i_PlayerUid))
						{
							var prevDayPlayer = new ZPlayer() { PlayerUid = req.i_PlayerUid, Nickname = req.i_Nickname, PortraitNo = req.i_PortraitNo, FbUserId = req.i_FbUserId,
																							Score = req.i_Score, ScoreTime = req.i_ScoreTime.Ticks, TierNo = req.i_Tier, ZoneIdx = -1 };
							_allPlayersPrevDay.Add(req.i_PlayerUid, prevDayPlayer);
						}
							
						req.o_ZoneStatus = new LeagueZoneStatus() { IsSettlement = 1, TierNo = req.i_Tier }; // 티어는 정산전 티어를 돌려준다.
						return;
					}
				case States.PrepareZone: // 정산중 - 새 Zone구성중
					{
						// 정산중 점수획득하는 유저들을 위해 정보저장. 사실 Tier정보만 필요함.
						if (!_allPlayersPrevDay.ContainsKey(req.i_PlayerUid))
						{
							var prevDayPlayer = new ZPlayer() { PlayerUid = req.i_PlayerUid, Nickname = req.i_Nickname, PortraitNo = req.i_PortraitNo, FbUserId = req.i_FbUserId,
																							Score = req.i_Score, ScoreTime = req.i_ScoreTime.Ticks, TierNo = req.i_Tier, ZoneIdx = -1};

							if (prevDayPlayer.TierNo > _tiers.Count)
								prevDayPlayer.TierNo = _tiers.Count;

							_allPlayersPrevDay.Add(req.i_PlayerUid, prevDayPlayer);
						}

						// Player의 DB리그데이터가 Resolve안된 상황이므로 무조건 Score2를 사용한다.
						int tierNo = req.i_Tier2;
						long score = req.i_Score2;
						DateTime time = score==0 ? League.Api.LeagueDayNoToDate(_dayNo) : req.i_ScoreTime2;
						Debug.Assert(tierNo > 0);
						tierNo = MathUtil.Clamp(tierNo, 1, _tiers.Count);

						// League서버가 Live유저들로 Zone을 구성하고 있지만, 그 와중에 로그인한 유저는 직접 넣어준다.
						// 이때 이미 등록된 값보다 Score가 더 클 수 있는데, 첫 등록이 되기전 Score를 획득했을 경우이다.
						ZPlayer zonePlayer;
						
						if (_allPlayers.TryGetValue(req.i_PlayerUid, out zonePlayer))
						{
							if (zonePlayer.Score < score)
							{
								zonePlayer.Score = score;
								zonePlayer.ScoreTime = time.Ticks;
							}
						}
						else
						{
							// 정산된 Tier얻기 시도. 가장 믿을 수 있는 TierNo
							ZPlayer settledPlayer;
							if (_allPlayersPrevDay.TryGetValue(req.i_PlayerUid, out settledPlayer) && settledPlayer.Settle_NextTier != 0)
								tierNo = settledPlayer.Settle_NextTier;

							if (tierNo > _tiers.Count)
								tierNo = _tiers.Count;

							zonePlayer = new ZPlayer() { PlayerUid = req.i_PlayerUid, Nickname = req.i_Nickname, PortraitNo = req.i_PortraitNo, FbUserId = req.i_FbUserId,
																							Score = score, ScoreTime = time.Ticks, TierNo = tierNo, ZoneIdx = -1};
							_allPlayers.Add(req.i_PlayerUid, zonePlayer);
							_tiers[tierNo - 1].AddPlayer(zonePlayer);

							Queries.BackupLeaguePlayerQuery backupLeaguePlayer = new Queries.BackupLeaguePlayerQuery() { i_zonePlayer = zonePlayer };
							backupLeaguePlayer.ExecuteAsync(this);
						}
						req.o_ZoneStatus = new LeagueZoneStatus() { IsSettlement = 1, TierNo = req.i_Tier };// 티어는 정산전 티어를 돌려준다.
						return;
					}
			}
		}

		
		LeagueZoneStatus buildZoneStatus(Zone zone)
		{
			LeagueZoneStatus status = new LeagueZoneStatus();
			status.LgSeqNo = _reqSeq;
			status.IsSettlement = (_state != States.Normal) ? 1 : 0;
			status.TierNo = zone.TierNo;
			foreach (var player in zone.Players)
				status.ZonePlayers.Add(player.ToZonePlayer());
			return status;
		}
		LeagueZoneStatus buildZoneStatusPartial(Zone zone, ZPlayer player)
		{
			LeagueZoneStatus status = new LeagueZoneStatus();
			status.LgSeqNo = _reqSeq;
			status.IsSettlement = (_state != States.Normal) ? 1 : 0;
			status.TierNo = zone.TierNo;
			status.ZonePlayers.Add(player.ToZonePlayer());
			return status;
		}

		Zone findZone(int tierNo, int zoneIdx)
		{
			if (tierNo == 0 || tierNo > _tiers.Count)
				return null;
			Tier tier = _tiers[tierNo - 1];
			if (zoneIdx >= tier.Zones.Count)
				return null;
			return tier.Zones[zoneIdx];
		}

		void changeState(States newState)
		{
			if (_state == newState)
				return;
			Console.WriteLine("League State Changed. " + _state + " -> " + newState); ;
			_state = newState;
			switch (newState)
			{
				case States.Normal:
					onEnterState_Normal();
					break;
				case States.PayReward:
					onEnterState_PayReward();
					break;
				case States.PrepareZone:
					onEnterState_PrepareZone();
					break;
			}

			// 상태를 DB로 저장
			if (!_isRestoring)
			{
				Engine.Database.Driver.Query query = new Engine.Database.Driver.Query();
				query.OverrideExecute = () =>
				{
					var mySql = Engine.Database.Driver.GetSession("Game") as Engine.Database.Sessions.MySql;
					var command = mySql.CreateCommand();
					int dayNo = _state == States.Normal ? _dayNo : _dayNoForSettle;
					command.CommandText = $"UPDATE LeagueState SET State = {(int)_state}, DayNo = {dayNo};";
					command.ExecuteNonQuery();
				};
				query.ExecuteAsync(this);
			}
		}
		void onEnterState_Normal()
		{
			_dayNoForSettle = _dayNo;
			// 로그온 유저들에게 정산이 끝났음을 알린다.
			League.Api.NotifyPlayersSettlementBeginEnd(false, _dayNo);
		}

		public void StartFrom_PayRewardState(int dayNoForSettle)
		{
			_state = States.PayReward;
			_dayNoForSettle = dayNoForSettle;

			onEnterState_PayReward();
		}
		//public void StartFrom_PrepareZoneState()
		//{
		//	_state = States.PrepareZone;
		//	onEnterState_PrepareZone();
		//}
		void onEnterState_PayReward()
		{
			// 로그온 유저들에게 정산이 시작됨을 알린다.
			League.Api.NotifyPlayersSettlementBeginEnd(true, _dayNo);

			_scoresOnSettlement.Clear();
			_allPlayersPrevDay = _allPlayers;
			LeagueRequest_PayReward req = new LeagueRequest_PayReward();
			req.Send();
		}
		void onEnterState_PrepareZone()
		{
			foreach (var tier in _tiers)
				foreach (var zone in tier.Zones)
					if (!zone.hasPaid)
						throw new Exception("zone payment error");

			_allPlayers = new Dictionary<int, ZPlayer>();
			
			foreach (var tier in _tiers)
				tier.Zones.Clear();

			Queries.ClearLeaguePlayerQuery clearLeaguePlayers = new Queries.ClearLeaguePlayerQuery();
			clearLeaguePlayers.ExecuteAsync(this);

			// Zone에 추가할 모든 Logon유저들 목록을 얻는다. 응답은 OnRequest_InsertPlayers()로 돌아온다.
			League.Api.LeagueCollectPlayers(_dayNo);
		}


		public void OnRequest_ChangeProfile(LeagueRequest_ChangeProfile req)
		{
			ZPlayer zonePlayer;
			if (!_allPlayers.TryGetValue(req.i_PlayerUid, out zonePlayer) || zonePlayer.ZoneIdx == -1)
			{
				Debug.Assert(false);
				return;
			}
			if (req.i_PortraitNo != -1)
				zonePlayer.PortraitNo = req.i_PortraitNo;
			if (req.i_Nickname != null)
				zonePlayer.Nickname = req.i_Nickname;
		}


		public void OnRequest_ZoneStatus(LeagueRequest_ZoneStatus req)
		{
			ZPlayer zonePlayer;
			if(!_allPlayers.TryGetValue(req.i_PlayerUid, out zonePlayer) || zonePlayer.ZoneIdx == -1)
			{
				Debug.Assert(false);
				req.o_Error = (int)Protocol.ErrorCode.LeaguePlayerNotFound;
				return;
			}
			Zone zone = findZone(zonePlayer.TierNo, zonePlayer.ZoneIdx);
			req.o_ZoneStatus = buildZoneStatus(zone);
			req.o_LeagueDayNo = _dayNo;
		}

		public void OnRequest_InsertPlayers(LeagueRequest_InsertPlayers req)
		{
			// 추후 양이 많을 경우, 비동기로~

			foreach (var player in req.i_players)
			{
				
				// 목록얻는 과정중에 로그인이나 Score를 획득해서 이미 allPlayers에 추가되어 있을 수 있으므로 점수 갱신 가능성이 있다.
				// 단지 더 높은 걸 선택하면 된다.

				ZPlayer prevPlayer;
				if (_allPlayers.TryGetValue(player.PlayerUid, out prevPlayer))
				{
					if (prevPlayer.Score < player.Score)
					{
						prevPlayer.Score = player.Score; // 무조건 믿어도 되나
						prevPlayer.ScoreTime = player.ScoreTime;
					}
					
				}
				else
				{
					int tierNo = player.TierNo;
					// 정산 Tier얻기 시도. 가장 믿을 수 있는 TierNo
					ZPlayer settledPlayer;
					if (_allPlayersPrevDay.TryGetValue(player.PlayerUid, out settledPlayer) && settledPlayer.Settle_NextTier != 0)
						tierNo = settledPlayer.Settle_NextTier;

					tierNo = MathUtil.Clamp(tierNo, 1, _tiers.Count);
					player.TierNo = tierNo;

					_allPlayers.Add(player.PlayerUid, player);
					Zone zone = _tiers[tierNo - 1].AddPlayer(player);
					player.ZoneIdx = zone.ZoneIdx;
				}
			}

			// 복구가능성을 위해 DB에 플레이어목록 백업
			Queries.BackupLeaguePlayerQuery backupLeaguePlayer = new Queries.BackupLeaguePlayerQuery() { i_zonePlayers = req.i_players };
			backupLeaguePlayer.ExecuteAsync(this, () =>
			{
				LeagueRequest request = new LeagueRequest();
				request.Send(() =>
				{
					// 정산모드 해제 직전. 정산중 점수획득한 유저들 처리.
					foreach(var entry in _scoresOnSettlement)
					{
						ZPlayer zonePlayer;
						if(!_allPlayers.TryGetValue(entry.Key, out zonePlayer))
						{
							Debug.Assert(false); // 없을리가 없다.
							continue;
						}
						long score = entry.Value.Value;
						DateTime scoreTime = entry.Value.Key;
						if(zonePlayer.Score < score)
						{
							zonePlayer.Score = score;
							zonePlayer.ScoreTime = scoreTime.Ticks;
						}
					}
					_scoresOnSettlement.Clear();
					_allPlayersPrevDay = null;
					// 로그온 유저들을 Zone에 전부 넣었다. 정산모드를 해제한다.
					changeState(States.Normal);
				});
				
			});
			
		}

		public void RestorePlayer(ZPlayer player)
		{
			if (player.TierNo > _tiers.Count)
				player.TierNo = _tiers.Count;

			int tierNo = MathUtil.Clamp(player.TierNo, 1, _tiers.Count);
			
			Tier tier = _tiers[tierNo - 1];
			tier.RestorePlayer(player);
			_allPlayers.Add(player.PlayerUid, player);
		}

		public void StartSettlement(int dayNo)
		{
			_dayNoForSettle = _dayNo;
			_dayNo = dayNo;
			changeState(States.PayReward);
		}

		public void OnRequest_PayReward(LeagueRequest_PayReward req)
		{
			int quota = 1;
			int iZone = req.i_StartZoneIdx;
			int iTier = req.i_StartTierIdx;
			for(; iTier < _tiers.Count; iTier++, iZone = 0)
			{
				Tier tier = _tiers[iTier];
				for(; iZone < tier.Zones.Count; iZone++)
				{
					payRewardForZone(tier.Zones[iZone]);
					if(--quota == 0)
					{
						if(iTier == _tiers.Count-1 && iZone == tier.Zones.Count - 1)
						{
							changeState(States.PrepareZone);
							return;
						}
						LeagueRequest_PayReward req2 = new LeagueRequest_PayReward();
						req2.i_StartTierIdx = iTier;
						req2.i_StartZoneIdx = iZone + 1;
						req2.Send();
						return;
					}
				}
			}
			// 더이상 발견되지 않고 모든 루프 마침.
			changeState(States.PrepareZone);
		}

		void payRewardForZone(Zone zone)
		{
			Debug.WriteLine($"PayRewardForZone. tier:{zone.TierNo} zoneIdx:{zone.ZoneIdx}");
			if(zone.hasPaid)
			{
				Debug.Assert(false, "Already paid.");
				return;
			}
			if(zone.Players.Count == 0)
			{
				Debug.Assert(false, "No players.");
				return;
			}
			//// 정렬
			List<ZPlayer> players = zone.Players;
			players.Sort((A, B) =>
			{
				// 1차 Score정렬 (역순)
				int n = B.Score.CompareTo(A.Score);
				if (n != 0)
					return n;
				// 2차 시간순
				n = A.ScoreTime.CompareTo(B.ScoreTime);
				if (n != 0)
					return n;
				// 3차 PlayerUid순
				return A.PlayerUid.CompareTo(B.PlayerUid);
			});
			//// 보상
			LeagueDef def = LeagueCDB.Instance.GetDef(zone.TierNo);
			long totalMoney = 0;
			//float totalRatio = 0;
			foreach (var player in players)
				totalMoney += player.Score;

			// 시간 보상 (없애기로 함)
			//totalMoney += def.TimeRewardsTotal;

			totalMoney = MathUtil.Clamp(totalMoney, def.MinMaxRewards[0], def.MinMaxRewards[1]);

			//for (int i = 0; i < players.Count; i++)
			//	totalRatio += def.RewardsRatio[i];


			long remainMoney = totalMoney;

			// 1등은 2~50등이 빼가고 남은 돈을 가져감.
			for(int i= players.Count-1; i>=0; i--)
			{
				var player = players[i];
				long reward = 0;
				if (i > 0)
				{
					float ratio = def.RewardsRatio[i] / 100f;
					reward = (long)Math.Ceiling(totalMoney * ratio);
					remainMoney -= reward;
				}
				else
					reward = remainMoney;

				int nextTier = (i < def.Results[0] && player.Score > 0) ? (zone.TierNo + 1) : ((i < def.Results[1]) ? zone.TierNo : (zone.TierNo - 1));
				nextTier = MathUtil.Clamp(nextTier, 1, _tiers.Count);

				player.Settle_NextTier = nextTier;
				player.Settle_Reward = reward;
				var ctx = new LeagueResultSaveContext();
				ctx.playerUid = player.PlayerUid;
				ctx.reward = reward;
				ctx.rewardDayNo = _dayNoForSettle;
				ctx.oldTier = zone.TierNo;
				ctx.nextTier = nextTier;
				ctx.rank = i + 1;
				League.Api.SaveLeagueReward(ctx);
			}
			zone.hasPaid = true;
		}
	}


}
