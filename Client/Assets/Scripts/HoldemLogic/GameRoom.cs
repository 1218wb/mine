using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace HoldemLogic
{
	public interface IGameRoom
	{

	}

	public class GameRoom : IGameRoom
	{
		HandEngine _engine;
		public enum State
		{
			None,


		}
		State _state;

		public RoomContext RoomCtx { get; set; }

		Player[] _seats;

		public HandEngine HandEngine { get { return _engine; } }

		public GameRoom()
		{
			_engine = new HandEngine();
		}

		public void Init(RoomContext prevHandCtx, OnRoomEvent onEvent)
		{
			RoomCtx = prevHandCtx;

			_seats = new Player[5];

			var hp = prevHandCtx.HandPreset;

			for (int i = 0; i < _seats.Length; i++)
				_seats[i] = new Player(i, "Player" + (i+1), i, hp.Moneys[i]);

			var handHistory = new HandHistory(_seats, 0, 0, new long[] { 10, 20 }, 0, BettingLimitType.NoLimit);
			var ch = new CachedHand(5);
			for(int i=0; i<5; i++)
				ch.HoleCards[i] = HandUtil.CardArrayToBits(hp.HoleCards[i*2], hp.HoleCards[i * 2+1]);
			ch.Flop = HandUtil.CardArrayToBits(hp.CommCards[0], hp.CommCards[1], hp.CommCards[2]);
			ch.Turn = HandUtil.CardArrayToBits(hp.CommCards[3]);
			ch.River = HandUtil.CardArrayToBits(hp.CommCards[4]);

			_engine.StartHand(handHistory, ch, onEvent);
			_engine.EnterPreflop();
		}

		void _ChangeState(State newState)
		{
			if (_state == newState)
				return;

			_state = newState;
			switch (newState)
			{
				default:
					break;
			}
		}
	}
}