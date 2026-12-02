using HoldemLogic;
using Game.Entity;
using Protocol.Entities;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using UnityEngine;

public class CachedAudioClip
{
	string _id;
	AudioClip _clip;

	public CachedAudioClip(string id)
	{
		_id = id;
	}
	
	public AudioClip Clip
	{
		get {
			if(_clip == null)
				_clip = SoundManager.LoadClip(_id) as AudioClip;
			return _clip;
		}
	}
}

public static class CachedSounds
{
	public static CachedAudioClip Stage_Slide = new CachedAudioClip("Stage_Slide");
	public static CachedAudioClip Play_GetCard = new CachedAudioClip("Play_GetCard");
	public static CachedAudioClip Play_ThrowCard = new CachedAudioClip("Play_ThrowCard");
	public static CachedAudioClip Play_Me = new CachedAudioClip("Play_Me");
	public static CachedAudioClip Play_Timer = new CachedAudioClip("Play_Timer");
	public static CachedAudioClip Play_TimeOver = new CachedAudioClip("Play_TimeOver");
	public static CachedAudioClip Play_Pot = new CachedAudioClip("Play_Pot");
	public static CachedAudioClip Play_OpenCard = new CachedAudioClip("Play_OpenCard");
	public static CachedAudioClip Play_TableOut = new CachedAudioClip("Play_TableOut");
	public static CachedAudioClip Play_TableIn = new CachedAudioClip("Play_TableIn");
	public static CachedAudioClip Play_Chat = new CachedAudioClip("Play_Chat");
	public static CachedAudioClip Play_UpRank02 = new CachedAudioClip("Play_UpRank02");
	public static CachedAudioClip Play_UpRank = new CachedAudioClip("Play_UpRank");
	public static CachedAudioClip Play_VictoryMe = new CachedAudioClip("Play_VictoryMe");
	public static CachedAudioClip Play_Victory = new CachedAudioClip("Play_Victory");
	public static CachedAudioClip Play_VictoryFold = new CachedAudioClip("Play_VictoryFold");
	public static CachedAudioClip Bet_Allin = new CachedAudioClip("Bet_Allin");
	public static CachedAudioClip Bet_Bet02 = new CachedAudioClip("Bet_Bet02");
	public static CachedAudioClip Bet_Bet = new CachedAudioClip("Bet_Bet");
	public static CachedAudioClip Bet_Check = new CachedAudioClip("Bet_Check");
	public static CachedAudioClip Bet_Fold = new CachedAudioClip("Bet_Fold");
}

public static class RoomUtil
{
	///<summary>이번 라운드에 아직 제출된 액션이 없는가</summary>
	public static bool NoActionYet(this RoomStatus roomStatus)
	{
		foreach (var seat in roomStatus.Seats)
		{
			if (seat.LastAction != (int)HandActionTypes.None)
				return false;
		}
		return true;
	}

	public static int GetMySeatIdx(this RoomStatus roomStatus)
	{
		int myPlayerUid = PlayerManager.Instance.PlayerStatus.Uid;
		for (int i = 0; i < roomStatus.Seats.Count; i++)
		{
			var seat = roomStatus.Seats[i];
			if (seat.PlayerUid == myPlayerUid)
				return i;
		}
		return -1;
	}

	public static bool OnlyMeIsSitting(this RoomStatus roomStatus)
	{
		int myPlayerUid = PlayerManager.Instance.PlayerStatus.Uid;
		bool found = false;
		for (int i = 0; i < roomStatus.Seats.Count; i++)
		{
			var seat = roomStatus.Seats[i];
			if (seat.PlayerUid == 0)
				continue;
			if (seat.PlayerUid == myPlayerUid)
			{
				found = true;
			}
			else
			{
				return false;
			}
			
		}
		return found;
	}

	public static bool GetIfIAmPlaying(this RoomStatus roomStatus)
	{
		int myPlayerUid = PlayerManager.Instance.PlayerStatus.Uid;
		for (int i = 0; i < roomStatus.Seats.Count; i++)
		{
			var seat = roomStatus.Seats[i];
			if (seat.PlayerUid == myPlayerUid && seat.IsWorker)
				return true;
		}
		return false;
	}

	public static void GetMyCards(this RoomStatus roomStatus, out int card0, out int card1)
	{
		card0 = card1 = -1;
		int myPlayerUid = PlayerManager.Instance.PlayerStatus.Uid;
		for (int i = 0; i < roomStatus.Seats.Count; i++)
		{
			var seat = roomStatus.Seats[i];
			if (seat.PlayerUid == myPlayerUid)
			{
				card0 = seat.HoleCard0;
				card1 = seat.HoleCard1;
				return;
			}
		}
	}

	public static long GetMyChipLeft(this RoomStatus roomStatus)
	{
		int myPlayerUid = PlayerManager.Instance.PlayerStatus.Uid;
		for (int i = 0; i < roomStatus.Seats.Count; i++)
		{
			var seat = roomStatus.Seats[i];
			if (seat.PlayerUid == myPlayerUid)
				return seat.Money;
		}
		return 0;
	}

	public static void SetMyChipManually(this RoomStatus roomStatus, long chips)
	{
		int myPlayerUid = PlayerManager.Instance.PlayerStatus.Uid;
		for (int i = 0; i < roomStatus.Seats.Count; i++)
		{
			var seat = roomStatus.Seats[i];
			if (seat.PlayerUid == myPlayerUid)
				seat.Money = chips;
		}
	}

	public static bool IsPlayingState(this RoomStatus roomStatus)
	{
		return roomStatus.RoomState == (int)SvRoomStates.PredealShow
			|| roomStatus.RoomState == (int)SvRoomStates.WaitHandAction
			|| roomStatus.RoomState == (int)SvRoomStates.WinnerShow;
	}
	public static void ClearMySeatManually(this RoomStatus roomStatus)
	{
		int myPlayerUid = PlayerManager.Instance.PlayerStatus.Uid;
		for (int i = 0; i < roomStatus.Seats.Count; i++)
		{
			var seat = roomStatus.Seats[i];
			if (seat.PlayerUid == myPlayerUid)
			{
				roomStatus.Seats[i].PlayerUid = 0;
				roomStatus.Seats[i].IsWorker = false;
			}
		}
	}
	public static void SetMySeatManually(this RoomStatus roomStatus, int seatIdx, long myChips)
	{
		int myPlayerUid = PlayerManager.Instance.PlayerStatus.Uid;
		var nickName = PlayerManager.Instance.PlayerStatus.Nickname;
		if (roomStatus.Seats[seatIdx].PlayerUid == myPlayerUid)
			return;
		roomStatus.Seats[seatIdx] = new Protocol.Entities.Seat() { PlayerUid = myPlayerUid, Money = myChips, Nickname = nickName };
	}

	public static long GetMyCommitedThisRound(this RoomStatus roomStatus)
	{
		int myPlayerUid = PlayerManager.Instance.PlayerStatus.Uid;
		for (int i = 0; i < roomStatus.Seats.Count; i++)
		{
			var seat = roomStatus.Seats[i];
			if (seat.PlayerUid == myPlayerUid)
				return seat.CommittedThisRound;
		}
		return 0;
	}

	public static JudgeInfo GetMyJudgeInfo(this RoomStatus roomStatus)
	{
		int seatIdx = GetMySeatIdx(roomStatus);
		if (seatIdx == -1)
			return null;
		var judge = roomStatus.Judges.Find(j => j.SeatIdx == seatIdx);
		return judge;
	}

	public static long GetMyCallAmount(this RoomStatus roomStatus)
	{
		int myPlayerUid = PlayerManager.Instance.PlayerStatus.Uid;
		for (int i = 0; i < roomStatus.Seats.Count; i++)
		{
			var seat = roomStatus.Seats[i];
			if (seat.PlayerUid == myPlayerUid)
				return seat.CallAmount;
		}
		return 0;
	}

	public static void FetchCard(bool ensureExists, int cardRank, List<CardId> src, List<CardId> dest, CardSuitType suit = CardSuitType.None)
	{
		int idx = suit == CardSuitType.None ?
			src.FindIndex(card => card.RankInt == cardRank)
			: src.FindIndex(card => card.RankInt == cardRank && card.Suit == suit);

		if (ensureExists && idx == -1)
			ExceptionUtil.Throw("FetchCard Error");

		if (idx != -1)
		{
			dest.Add(src[idx]);
			src.RemoveAt(idx);
		}
	}

	public static CardSuitType DetermineSuitTypeForFlush(List<CardId> src)
	{
		for (int i = 0; i < 4; i++)
			if (src.CountIf(id => id.Suit == (CardSuitType)i) >= 5)
				return (CardSuitType)i;
		ExceptionUtil.Throw("CardSuitType Error");
		return (CardSuitType)0;
	}

	public static string GetHandRankLocalText(HandRankType handRank)
	{
		return (handRank != HandRankType.None) ? I18N.Translate($"HANDRANK_{(int)handRank + 1}") : string.Empty;
	}
}

