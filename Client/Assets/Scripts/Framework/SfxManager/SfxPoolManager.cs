using UnityEngine;
using System.Collections;
using System.Collections.Generic;

/// <summary>
/// SfxPool(Sfx Object Pool) 관리자.
/// </summary>
public class SfxPoolManager : MonoBehaviour
{
	public static SfxPoolManager Instance;

	public Dictionary<string, ISfxPool> _poolDic = new Dictionary<string, ISfxPool>();

	void Awake()
	{
		Instance = this;
		MainFrame.OnMainFrameFacilityCreated(MainFrameFacilityFlags.SfxPoolManager);
	}

	/// <summary>
	/// sfxId에 대응하는 SfxPool의 초기 사이즈를 결정한다. 이 사이즈만큼 미리 Sfx를 로드해 놓는다.
	/// </summary>
	public void Preload(string sfxId, int cnt)
	{
		ISfxPool pool = _GetPool(sfxId);
		pool.Preload(cnt);
	}

	/// <summary>
	/// SfxPool로부터 재사용 Sfx객체를 하나 얻는다. 재사용이 끝난 Sfx는 Sfx.Unload()시 직접 해당 Pool로 회수된다.
	/// </summary>
	public Sfx AcquireObj(string sfxId)
	{
		ISfxPool pool = _GetPool(sfxId);
		Sfx sfx = pool.AcquireObj();
		return sfx;
	}

	ISfxPool _GetPool(string sfxId)
	{
		ISfxPool pool;
		if (!_poolDic.TryGetValue(sfxId, out pool))
		{
			//Transform poolRoot = _CreatePoolRootGo(sfxId);
			pool = new SfxPool2(sfxId/*, poolRoot*/);
			_poolDic.Add(sfxId, pool);
		}
		return pool;
	}
	Transform _CreatePoolRootGo(string name)
	{
		GameObject go = NGUITools.AddChild(gameObject, false);
		go.name = name;
		return go.transform;
	}

	public void ResetContent()
	{
		foreach (var keyVal in _poolDic)
		{
			ISfxPool pool = keyVal.Value;
			pool.ResetContent();
		}
		_poolDic.Clear();
	}
}
