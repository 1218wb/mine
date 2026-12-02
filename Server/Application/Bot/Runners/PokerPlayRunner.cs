using Basis.CDB;
using Protocol.Entities;
using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Linq;
using System.Text;
using System.Threading;
using System.Threading.Tasks;

namespace Bot.Runners
{
	class PokerPlayRunner : TestRunner
	{
		[TestArg(Default = 1)]
		int StageIdFrom = 1;

		[TestArg(Default = 1)]
		int StageIdTo = 1;

		[TestArg(Default = 100)]
		int TurnCount = 100;

		Random _random = new Random();

		public override void InitClient(TaskEntry entry)
		{
			base.InitClient(entry);

		}

		public async override Task TestOnce(TaskEntry entry)
		{
			await entry.Client.LoginAsync();
			var client = entry.Client;

			await Delay(1000);

			int stageId = _random.Next(StageIdFrom, StageIdTo + 1);

			StageDef stageDef = StageCDB.Instance.GetDef(stageId);

			if (client.PlayerStatus.Money < stageDef.MinBuyIn)
			{
				await entry.Client.BuyChipAsync(1);

				
				await Delay(1000);
			}

			//for (int i = 0; i < 10; i++)
			//{
			//	await entry.Client.BuyChipAsync(1);

			//	await Task.Delay(1000);
			//}

			while (!await entry.Client.EnterRoomAsync(stageId, Math.Min(entry.Client.PlayerStatus.Money, stageDef.MinBuyIn*3)))
			{
				await Delay(1000);
			}

			for (int i = 0; i < TurnCount; i++)
			{
				// 내 턴이 되었거나 매치가 끝났다.
				await entry.Client.WaitMyTurnOrMatchEndAsync();

				var mySeat = client.RoomStatus.FindSeat(client.PlayerStatus.Uid);
				int seatIdx = mySeat == null ? -1 : mySeat.SeatIdx;
				Debug.WriteLine($"                              Runner mySeat[{seatIdx}] After wait");

				await Delay(2000);

				// 2초동안 룸상태 변화가 있었을 수 있으니 다시 체크
				//await entry.Client.WaitMyTurnOrMatchEndAsync();

				mySeat = client.RoomStatus.FindSeat(client.PlayerStatus.Uid);

				// HandAction 가능 상태이면
				if (client.RoomStatus.RoomState == (int)SvRoomStates.WaitHandAction && CanDoHandAction(mySeat) && mySeat.SeatIdx == client.RoomStatus.HeroSeat)
				{
					Debug.WriteLine($"                              Runner mySeat[{seatIdx}] Before SendAction");
					await entry.Client.SendHandActionAsync();
					Debug.WriteLine($"                              Runner mySeat[{seatIdx}] After SendAction");
				}
				// Chip이 없다면
				else if(mySeat != null && mySeat.Money < stageDef.SmallBlind * 2
					&& (client.RoomStatus.RoomState == (int)SvRoomStates.WaitBuyIn || client.RoomStatus.RoomState == (int)SvRoomStates.None))
				//if (client.RoomStatus.RoomState == (int)SvRoomStates.WinnerShow)
				{
					//long roomMoney = client.RoomStatus.GetRoomMoney(client.PlayerStatus.Uid);

					// 칩을 모두 잃었으면
					//if(roomMoney < stageDef.MinBuyIn)
					{
						// 일단 룸을 나온다.
						await entry.Client.ExitRoomAsync();

						await Delay(1000);

						// 가진 돈이 부족하면, 구매
						//if (client.PlayerStatus.Money < stageDef.MinBuyIn)
						{
							await entry.Client.BuyChipAsync(1);

							await Delay(1000);
						}
						// 다시 들어가자
						while (!await entry.Client.EnterRoomAsync(stageId, Math.Min(entry.Client.PlayerStatus.Money, stageDef.MinBuyIn*3)))
						{
							await Delay(1000);
						}
					}
				}
				else
				{
					Debug.WriteLine($"                              Runner mySeat[{seatIdx}] ???");
					// 이 경우는?? 
					// 2초 Wait이전엔 HandAction이 가능했는데 이젠 불가능(그 사이 마지막 유저가 나가서 자동 승리?)한 경우일 수도 있겠다.
					// 단순히 다음 iteration으로 넘어가서 다시 Wait하자.
				}
			}

			if (client.RoomStatus != null)
				await client.ExitRoomAsync();

			client.Disconnect();
		}

		bool CanDoHandAction(Seat seat)
		{
			
			if (seat != null && !seat.HasFold && seat.IsWorker && seat.Money > 0)
				return true;
			return false;
		}
		
	}
}
