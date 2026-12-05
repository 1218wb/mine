using Basis.Data.Models;
using Engine.Database;
using Engine.Framework;
using Protocol.Entities;
using Protocol.Actions;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using RoomServer;
using League;
using Application.Game.Queries;
using Newtonsoft.Json;
using Basis.CDB;
using Basis.Data;
using Protocol.Enums;

namespace Application.Game.Entities
{
	public partial class UserTask
	{
		const int CLI_VER_BOT = -1;

		public void OnMessage(INotifier notifier, Login msg)
		{
			if (msg.DebugClient)
			{
				(Client as TcpAgent).DebugClient = true;
			}
			var maint = SnippetsContainer.Instance.MaintStatus;
			if (maint != null && maint.State == 1)
			{
				if (!SnippetsContainer.Instance.WhiteUsers.TryGetValue(msg.DeviceId, out WhiteUser whiteUser) || !whiteUser.Enabled)
				{
					msg.ErrorCode = Protocol.ErrorCode.InspectingServer;
					msg.MaintenanceStatus = new Protocol.Entities.MaintenanceStatus() { State = 1, Msg = maint.Msg, BeginTime = maint.BeginTime.Ticks, EndTime = maint.EndTime.Ticks };
					notifier.Response(msg);
					return;
				}
			}
			// 봇(ClientVer == -1)의 버전·ID 형식 검사 우회는 Live가 아닐 때만 허용한다.
			bool isBotBypass = msg.ClientVer == CLI_VER_BOT && Engine.Framework.Api.ServiceType != ServiceTypes.Live;

			if (SnippetsContainer.Instance.VersionDefs.Find(v => v.ClientVer <= msg.ClientVer && v.MarketType == msg.MarketType) == null && !isBotBypass)
			{
				msg.ErrorCode = Protocol.ErrorCode.InvalidVersion;
				notifier.Response(msg);
				return;
			}

			if(msg.ProtoVer != Protocol.Api.ProtocolVersion)
			{
				msg.ErrorCode = Protocol.ErrorCode.ProtocolMismatch;
				notifier.Response(msg);
				return;
			}

			if ((string.IsNullOrEmpty(msg.Id) || !isValidLoginIdString(msg.Id)) && !isBotBypass)
			{
				msg.ErrorCode = Protocol.ErrorCode.BadIdFormat;
				notifier.Response(msg);
				return;
			}

			// 잘못된 Type으로 배열 범위 예외가 나지 않도록 검사.
			if (msg.Type < 0 || msg.Type >= Const.AccountIdPrefixes.Length)
			{
				msg.ErrorCode = Protocol.ErrorCode.InvalidRequest;
				notifier.Response(msg);
				return;
			}

			// Facebook ID는 숫자여야 한다. (기존 long.Parse 예외 방지)
			long fbUserId = 0;
			if ((Const.AccountTypes)msg.Type == Const.AccountTypes.Facebook && !long.TryParse(msg.Id, out fbUserId))
			{
				msg.ErrorCode = Protocol.ErrorCode.BadIdFormat;
				notifier.Response(msg);
				return;
			}

			this.AccountKey = Const.AccountIdPrefixes[msg.Type] + msg.Id;

			//void sendLoginError(int code, string desc)
			//{
			//	Protocol.Sync.Error errorMsg = new Protocol.Sync.Error() { ErrorCode = (Protocol.ErrorCode)code };
			//	if (desc != null)
			//		errorMsg.ErrorDesc = desc;

			//	notifier.Response(msg);
			//}

			// 전체 트랜젝션은 끄고 필요한 부분 (LoginQuery 등)만 따로 건다.
			Engine.Database.Driver.Query query = new Engine.Database.Driver.Query("Login", Driver.QueryFlags.NoTransaction);

			query.OverrideExecute = () =>
			{
				Queries.LoginQuery loginQ = new Queries.LoginQuery();
				loginQ.i_AccountKey = AccountKey;
				loginQ.i_AccountType = (Const.AccountTypes)msg.Type;
				loginQ.i_AccountId = msg.Id;
				loginQ.i_DeviceId = msg.DeviceId;
				loginQ.i_Country = msg.Country;
				loginQ.i_Lang = msg.Lang;

				if (loginQ.i_AccountType == Const.AccountTypes.Facebook)
				{
					loginQ.i_FbUserId = fbUserId;
					loginQ.i_SocialNickname = msg.Nickname;
					loginQ.i_CreateAccountOp = (Const.CreateAccountOps)msg.CreateAccountOp;
				}
				else if (loginQ.i_AccountType == Const.AccountTypes.Google)
				{
					loginQ.i_SocialNickname = msg.Nickname;
					loginQ.i_CreateAccountOp = (Const.CreateAccountOps)msg.CreateAccountOp;
				}

				try
				{
					Driver.BeginTransaction();
					loginQ.Execute();
					Driver.CommitSessions();
				}
				catch(Exception e)
				{
					Driver.RollbackSessions();
					query.SetException(e);
					return;
				}

				if (loginQ.o_Error != 0)
				{
					query.SetError(loginQ.o_Error);
					return;
				}
				this.Player = loginQ.o_Player;
				msg.AccountModified = loginQ.o_AccountModified;

				if(!Engine.Network.Api.IsListening)
				{
					var tcp = Client as TcpAgent;
					tcp.Disconnect();
					loginQ.SetError((int)Protocol.ErrorCode.ServerIsClosing);
					return;
				}

				// 중복 로그인 발생. 이전 연결은 해제하고 재 Login을 유도.
				if (!RegLoginUsers(this.Player.Id, this))
				{
					Console.WriteLine("RegLogin실패");

					TcpAgent agent = FindLoginUser(this.Player.Id);
					if (agent != null)
					{
						
						// (재시도에 의한 로그인이 아니면) 혹시라도 룸에 있다면 퇴장시킨다.
						if (agent._userTask != null && msg.EnterRoom == null)
						{
							agent._userTask.ExitRoom();
						}
						//{
						//	RoomRequest rr = new RoomRequest(RoomRequest.Types.Exit);
						//	rr.PlayerId = this.Player.Id;
						//	rr.Nickname = this.Player.Nickname;
						//	rr.RoomId = this.RoomUid;

						//	rr.DoRequest(() =>
						//	{
						//		this.RoomUid = 0;
						//		agent.Disconnect();
						//	});
						//}
						//else
						//{
							Protocol.Sync.KickOut kickout = new Protocol.Sync.KickOut();
							kickout.Reason = KickOutReasons.LoggedFromAnother;
							agent.NotifyKickOut(kickout);
							//agent.Disconnect();
							//UnregLoginUsers(this.Player.Id, agent);
						//}
					}
					query.SetError((int)Protocol.ErrorCode.AlreadyLoggedIn);
				}

				// 개별 메일 갯수. 정확한 수량은 다시 측정한다)
				if(Player.MailNoti > 0)
				{
					DateTime mailTimeFrom = ServerClock.Time - TimeSpan.FromDays(MiscCDB.Instance.MailExpirationDays);
					GetPersonalMailsCountQuery mailCountQuery = new GetPersonalMailsCountQuery() { i_PlayerId = Player.Id, i_TimeFrom = mailTimeFrom };
					// 기존: Execute()를 호출하지 않아 o_Count(0)가 그대로 들어가 개별 메일 수가 항상 0이었다.
					// 메일 수 재계산 실패가 로그인 전체를 막지 않도록 예외는 기록만 하고 기존 값을 유지한다.
					try
					{
						mailCountQuery.Execute();
						if (!mailCountQuery.HasError)
							Player.MailNoti = mailCountQuery.o_Count;
					}
					catch (Exception e)
					{
						Console.WriteLine("GetPersonalMailsCountQuery failed: " + e.Message);
					}
				}
			};

			// query 에러 직접 처리.
			query.ExecuteAsync(null, () =>
			{
				if (query.Error == (int)Protocol.ErrorCode.ServerIsClosing)
				{ 
					return;
				}

				if (query.Error != 0)
				{
					msg.ErrorCode = (Protocol.ErrorCode)query.Error;
					if(query.ErrorDesc != null)
						msg.ErrorDesc = query.ErrorDesc;
					notifier.Response(msg);
					return;
				}

				msg.FriendsStatus = new FriendsStatus();
				msg.FriendsStatus.GiftsRecv = this.Player.FrGiftsRecv;
				msg.FriendsStatus.GiftsRecvDay = this.Player.FrGiftsRecvDay;
				msg.FriendsStatus.NotiCnt = Player.FriendsNoti;

				// GlobalMail 수량 파악
				msg.GlobalMailCnt = CalcGlobalMailCount();
				msg.PersonalMailCnt = Player.MailNoti;

				// 진행중인 구매ID들
				msg.PurchasingId = Player.PurchasingId;

				msg.AdRewards = MiscCDB.Instance.AdRewards;

				// Ticker
				var tickerStatus = SnippetsContainer.Instance.TickerStatus;
				if (tickerStatus != null)
				{
					msg.TickerStatus = new Protocol.Entities.TickerStatus();
					msg.TickerStatus.Message = tickerStatus.Message;
					msg.TickerStatus.TimeFrom = tickerStatus.TimeFrom.Ticks;
					msg.TickerStatus.TimeTo = tickerStatus.TimeTo.Ticks;
				}

				// 이벤트
				foreach (var e in SnippetsContainer.Instance.Eventplans)
				{
					msg.Events.Add(new Protocol.Entities.Eventplan() { EventType = (int)e.EventType, TimeFrom = e.TimeFrom.Ticks, TimeTo = e.TimeTo.Ticks, ContentJ = e.ContentJ });
				}

				// RemoteConfig
				msg.RemoteConfig = Const.RemoteConfig;

				// 룸 내에서의 재연결을 위한 로그인인 경우
				if (msg.EnterRoom != null)
				{
					// 재접속 입력(RoomUid, StageId) 검증. 잘못되면 룸 레이어로 보내지 않고 로그인만 완료한다.
					Protocol.ErrorCode reenterValidation = ValidateReEnterRoom(msg.EnterRoom, out StageDef reenterStageDef);
					if (reenterValidation != Protocol.ErrorCode.None)
					{
						msg.EnterRoom.ErrorCode = reenterValidation;
						fn_LeagueLoginAndResponse();
						return;
					}

					BeginResponse();
					ReEnterRoom(msg.EnterRoom, reenterStageDef, (rr) => {
						// 기존: msg.ErrorCode(로그인 결과)를 그대로 써서 룸 입장 실패를 성공으로 처리했다.
						Protocol.ErrorCode reenterErr = rr.ErrorCode != Protocol.ErrorCode.None ? rr.ErrorCode : rr.o_ErrorCode;
						msg.EnterRoom.ErrorCode = reenterErr;
						bool reenterOk = reenterErr == Protocol.ErrorCode.None;
						if (reenterOk)
						{
							this.RoomUid = rr.o_RoomUid;
							this.RoomUserToken = rr.o_RoomUserToken;
							msg.EnterRoom.RoomStatus = rr.o_RoomStatus;
							msg.EnterRoom.RoomConfig = rr.o_RoomConfig;
							msg.EnterRoom.DevOptions = rr.o_DevOptions;
							msg.EnterRoom.IsPracticeMode = rr.o_IsPracticeMode;
							fn_LeagueLoginAndResponse(reenterOk);
						}
						else
						{
							fn_LeagueLoginAndResponse();
						}
					});
				}
				else
				{
					fn_LeagueLoginAndResponse();
				}

				void fn_LeagueLoginAndResponse(bool reenterOk = false)
				{
					PlayerProfile profile = JsonConvert.DeserializeObject<PlayerProfile>(Player.ProfileJ);

					LeagueRequest_Login leagueReq = new LeagueRequest_Login()
					{
						i_PlayerUid = Player.Id,
						i_Nickname = Player.Nickname,
						i_PortraitNo = profile.PortraitNo,
						i_FbUserId = profile.FbUserId,
						i_Tier = Player.LgTier,
						i_Score = Player.LgScore,
						i_ScoreTime = Player.LgScoreTime,
						i_Tier2 = Player.LgTier2,
						i_Score2 = Player.LgScore2,
						i_ScoreTime2 = Player.LgScoreTime2
					};

					leagueReq.Send(() =>
					{
						_resolveState = (leagueReq.o_IsSettleMode || Player.LgTier2 != 0) ? LgDataResolveState.NeedResolve : LgDataResolveState.Normal;

						if (leagueReq.o_DoResolve/* && !reenterOk*/)
						{
							TryResolveLeagueData(leagueReq.o_DayNo, (leagueResult) => {
								DoLoginResponse(notifier, msg, leagueReq, leagueResult);
							});
						}
						else
							DoLoginResponse(notifier, msg, leagueReq, null);
					});
				}
				
			});

			
		}

		void DoLoginResponse(INotifier notifier, Login msg, LeagueRequest_Login lgReq, LeagueResult leagueResult)
		{
			msg.ErrorCode = Protocol.ErrorCode.None;
			msg.UtcTime = DateTime.UtcNow.Ticks;
			msg.PlayerStatus = BuildPlayerStatus();
			msg.ZoneStatus = lgReq.o_ZoneStatus;
			msg.LeagueBeginTime = lgReq.o_LeagueBeginTime.Ticks;
			msg.LeagueEndTime = lgReq.o_LeagueEndTime.Ticks;
			
			if (leagueResult != null)
			{
				msg.LeagueResult = leagueResult;
			}
			notifier.Response(msg);
			EndResponse();

			if (lgReq.o_ZoneModified)
			{
				Protocol.Sync.LeaguePartialInfo msg2 = new Protocol.Sync.LeaguePartialInfo();
				msg2.ZoneStatus = lgReq.o_ZoneStatusPartial;
				// zone참가자들에게 모두 발송
				foreach (var zonePlayer in msg.ZoneStatus.ZonePlayers)
				{
					if (zonePlayer.PlayerUid == lgReq.i_PlayerUid)
						continue;
					Entities.UserTask userTask = Entities.UserTask.FindLoginUser(zonePlayer.PlayerUid)?._userTask;
					if (userTask != null)
						userTask.Client.Notify(msg2);
				}
			}
		}

		bool isValidLoginIdString(string s)
		{
			foreach (char c in s)
			{
				if (Char.IsLetter(c) && !Char.IsLower(c))
					return false;
				if (!Char.IsLetterOrDigit(c) && c != '_')
					return false;
			}
			return true;
		}

		//void ResolveLeagueData(int leagueDayNo, Action<bool, int> callback)
		//{
		//	ResolveLeagueDataQuery resolveLeagueDataQuery = new ResolveLeagueDataQuery() { i_playerUid = Player.Id, i_leagueDayNo = leagueDayNo };
		//	resolveLeagueDataQuery.ExecuteAsync(() =>
		//	{
		//		if (resolveLeagueDataQuery.o_error == (int)Protocol.ErrorCode.AlreadyProcess)
		//		{
		//			callback(false, 0);
		//			return;
		//		}
		//		Player.Money = resolveLeagueDataQuery.o_moneyResult;
		//		Player.LgScore = resolveLeagueDataQuery.o_lgScore;
		//		Player.LgScore2 = 0;
		//		Player.LgScoreTime = resolveLeagueDataQuery.o_lgScoreTime;
		//		//task.Player.LgScoreTime2 = ? 
		//		Player.LgTier = resolveLeagueDataQuery.o_lgNewTier;
		//		Player.LgTier2 = 0;
		//		Player.LgReward = 0;

		//		callback(true, Player.LgTier - resolveLeagueDataQuery.o_lgOldTier);
		//	});
			
		//}

	}
}