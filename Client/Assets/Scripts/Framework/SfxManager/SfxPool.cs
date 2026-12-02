using UnityEngine;
using System.Collections;
using System.Collections.Generic;

public interface ISfxPool
{
	int preloadCnt { get; }
	int maxActiveCnt { get; }
	List<Sfx> activeList { get; }
	List<Sfx> idleList { get; }

	Sfx AcquireObj();
	Sfx AcquireObj(Sfx template);
	void ReleaseObj(Sfx sfx);
	void DestroyObj(Sfx sfx);
	void Preload(int newCnt);
	void Preload(Sfx template, int newCnt);
	void ResetContent();
}

/// <summary>
/// Sfx Object Pool
/// </summary>
public class SfxPool2 : ISfxPool
{
	public string sfxId { get; private set; }
	//public Transform poolRoot { get; private set; }
	public int preloadCnt { get; private set; }
	public int maxActiveCnt { get; private set; }
	public List<Sfx> idleList { get; private set; }
	public List<Sfx> activeList { get; private set; }

	public SfxPool2(string sfxId)
	{
		this.sfxId = sfxId;
		//this.poolRoot = poolRoot;
		idleList = new List<Sfx>();
		activeList = new List<Sfx>();
	}

	/// <summary>
	/// 지정한 수만큼 미리 로드해 놓는다.
	/// </summary>
	public void Preload(int newCnt)
	{
		preloadCnt = newCnt;

		int oldCnt = idleList.Count + activeList.Count;
		for(int i=oldCnt; i<newCnt; i++)
		{
			Sfx sfx = SfxManager.Instance.LoadSfxById(sfxId, this);
			sfx.gameObject.SetActive(false);
			idleList.Add(sfx);
		}
	}

	public void Preload(Sfx template, int newCnt)
	{
	}

	public Sfx AcquireObj(Sfx template)
	{
		return null;
	}

	/// <summary>
	/// 재사용 Sfx객체를 하나 얻는다.
	/// </summary>
	public Sfx AcquireObj()
	{
		while (idleList.Count > 0)
		{
			Sfx sfx = idleList[idleList.Count - 1];
			if (sfx != null)
				break;
	
			Debug.LogWarning("SfxPool(" + sfxId + ") has the null sfx.");
			idleList.RemoveAt(idleList.Count - 1);
		}

		if (idleList.Count > 0)
		{
			Sfx sfx = idleList[idleList.Count - 1];
			idleList.RemoveAt(idleList.Count - 1);
			activeList.Add(sfx);
			if (maxActiveCnt < activeList.Count)
				maxActiveCnt = activeList.Count;
			sfx.pool = this;
			sfx.gameObject.SetActive(true);
			sfx.Initialize(true);
			//Debug.Log(sfx.GetHashCode() + " Acquired");
			return sfx;
		}
		else
		{
			
			Sfx sfx = SfxManager.Instance.LoadSfxById(sfxId, this);
			activeList.Add(sfx);
			//Debug.Log(sfx.GetHashCode() + " Loaded");
			return sfx;
		}
	}

	/// <summary>
	/// Sfx를 회수한다. 회수된 GameObject는 deactivate 된다.
	/// </summary>
	public void ReleaseObj(Sfx sfx)
	{
		int idx = activeList.IndexOf(sfx);
		if (idx == -1)
		{
			ExceptionUtil.Throw(@"Cannot find the sfx in the activeList.");
			return;
		}
		//Debug.Log(sfx.GetHashCode() + " Relased and Inactive");
		sfx.gameObject.SetActive(false);

		// SkillFocus연출에 의해 layer가 변경되었다가 원복되기전 Release되는 sfx처리
		if(sfx.gameObject.layer == Layers.SkillActionFocus)
			FrUtil.ChangeGameObjectLayersRecursively(sfx.transform, Layers.TransparentFX);

		//sfx.transform.parent = poolRoot;
		activeList.RemoveAt(idx);
		idleList.Add(sfx);
	}

	public void DestroyObj(Sfx sfx)
	{
		int idx = activeList.IndexOf(sfx);
		if (idx == -1)
		{
			ExceptionUtil.Throw(@"Cannot find the sfx in the activeList.");
			return;
		}
		activeList.RemoveAt(idx);
		NGUITools.Destroy(sfx.gameObject);
	}

	public void ResetContent()
	{
		foreach (Sfx sfx in idleList)
			if(sfx != null)
				NGUITools.Destroy(sfx.gameObject);
		idleList.Clear();

		// activeList의 sfx들은 SfxManager가 삭제한다.
		activeList.Clear();
	}
}
