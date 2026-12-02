using UnityEngine;
using System.Collections;
using System.Collections.Generic;


public abstract class DataManager
{
	static List<DataManager> _dataManagers = new List<DataManager>();

	public static void DestroyAllDataManagers()
	{
		foreach (DataManager mgr in _dataManagers)
		{
			if(mgr != null)
				mgr.Destroy();
			//Debug.Log("DataManager Destroy: " + mgr.GetType().ToString());
		}

		//FIXME: 아래코드가 에러가 나서 원래대로 돌림. 추후 원인 분석 필요
		
		//List<DataManager>.Enumerator dataEnumerator = _dataManagers.GetEnumerator();

	 //   while (dataEnumerator.MoveNext())
	 //   {
	 //       DataManager dataManager = dataEnumerator.Current;

  //          if(null == dataManager) continue;

	 //       dataManager.Destroy();
	 //       Debug.Log("DataManager Destroy: " + dataManager.GetType().ToString());
  //      }
        
		_dataManagers.Clear();
	}

	protected DataManager()
	{
		_dataManagers.Add(this);
	}

	/// <summary>
	/// Framework에서 DataManager를 일괄 삭제할 때 호출된다.(타이틀 씬으로 돌아갈 때 호출됨).
	/// override하여 Instance를 삭제해야 한다.
	/// </summary>
	abstract public void Destroy();

}

#if NO_USE
namespace GameLogicInternal
{
	/// <summary>
	/// 유저 데이터를 보관하는 메니저 클래스의 인터페이스
	/// OnPlayerStatus(), OnUnifiedChanged(), ResetContent() 필수 구현 필요.
	/// </summary>
	public abstract class EntityDataManager : DataManager
	{

		/// <summary>
		/// 게임 진입시 PlayerStatus를 받게 되면 호출된다. 내부 데이터를 첫 설정한다.
		/// </summary>
		/// <param name="ps"></param>
		public virtual void OnPlayerStatus(PlayerStatus ps) { }

		/// <summary>
		/// 데이터 변동이 있을 시 호출된다.
		/// </summary>
		/// <param name="uc"></param>
		public virtual void OnUnifiedChanged(UnifiedChanged uc) { }
	}
}

#endif