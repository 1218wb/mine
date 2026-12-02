
public class IGameLogic_
{
	public static IGameLogic Instance { get { return GameLogicInternal.GameLogic.Instance; } }
}

public interface IGameLogic
{
	void OnFixedUpdate();
	void OnLazyUpdate(LazyUpdateType type);
	//void CreateBattle(BattleContext battleCtx);
	//void DestroyBattle();
	//void OnLogin();
}

namespace GameLogicInternal
{
	public class GameLogic : IGameLogic
	{
		public static GameLogic Instance = null;

		//GameRoomManager _gameRoomManager;

		public GameLogic()
		{
			Instance = this;
		}

		public void Init()
		{
			//_gameRoomManager = new GameRoomManager();
			//ClockManager.Instance.UseTimeScale = true;
			//_dummyServer = new DummyServer();
		}

		public void Destroy()
		{
			//_gameRoomManager.Destroy();
			Instance = null;
		}

		void _InitOffline()
		{
		}


		public void OnFixedUpdate()
		{
			
			//_dummyServer.Update(TimeSystem.Instance.simulDeltaTime);
			//if (_battleSimulator != null)
			//{
			//	try
			//	{
			//		_battleSimulator.OnSimUpdate(TimeSystem.Instance.simulDeltaTime);
			//	}
			//	catch (Exception)
			//	{
			//		_battleSimulator._hasError = true;
			//		throw;
			//	}
			//}
		}

		public void OnLazyUpdate(LazyUpdateType type)
		{
		}

		//public void CreateBattle(BattleContext battleCtx)
		//{
		//	_battleSimulator = new BattleSimulator();
		//	_battleSimulator.InitSimul(battleCtx);
		//	_battleSimulator.StartBattle();
		//	//_battleSimulator.GiveCommand(new CmdCreateActor(TeamType.Ally, pos, heading));
		//}

		//public void DestroyBattle()
		//{
		//	_battleSimulator.DestroySimul();
		//	_battleSimulator = null;
		//}

		//public void OnLogin()
		//{
		//	// 해킹 검출값을 초기화.
		//	BattleSimulator.Prepare();
		//}

	}

}