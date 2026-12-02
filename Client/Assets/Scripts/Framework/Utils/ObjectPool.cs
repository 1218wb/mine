using UnityEngine;
using System.Collections;
using System.Collections.Generic;


public interface IObjectFactory<T>
{
	T CreateObject();
}
public class DefaultClassFactory<T> : IObjectFactory<T> where T : class, new()
{
	public T CreateObject()
	{
		return new T();
	}
}

public class FrObjectPool<T>
{
	List<T> _freeList = new List<T>();
	List<T> _activeList = new List<T>();

	IObjectFactory<T> _factory;
	int _defaultSize;
	public FrObjectPool(IObjectFactory<T> factory, int initialSize = 0)
	{
		_factory = factory;
		_defaultSize = initialSize;
		for (int i = 0; i < _defaultSize; i++)
			_freeList.Add(_factory.CreateObject());
	}
	public virtual T AcquireObject()
	{
		if (_freeList.Count == 0)
		{
			T obj = _factory.CreateObject();
			_activeList.Add(obj);
			return obj;
		}
		else
		{
			T obj = _freeList[_freeList.Count - 1];
			_freeList.RemoveAt(_freeList.Count - 1);
			_activeList.Add(obj);
			return obj;
		}
	}
	public virtual void ReleaseObject(T inst)
	{
		_activeList.Remove(inst);
		_freeList.Add(inst);
	}

	public int GetInitialPoolSize()
	{
		return _defaultSize;
	}
	public int GetCurrrentPoolSize()
	{
		return _freeList.Count + _activeList.Count;
	}
}

public class GameObjectPool : FrObjectPool<GameObject>
{
	bool _autoActivateOnAcquire = true;
	public GameObjectPool(GameObjectFactory factory, int initialSize = 0, bool autoActivateOnAcquire = true)
		: base(factory, initialSize)
	{
		_autoActivateOnAcquire = autoActivateOnAcquire;
	}
	public override GameObject AcquireObject()
	{
		GameObject go = base.AcquireObject();
		if(_autoActivateOnAcquire)
			go.SetActive(true);
		return go;
	}
	public override void ReleaseObject(GameObject go)
	{
		go.SetActive(false);
		base.ReleaseObject(go);
	}
}

public class GameObjectFactory : IObjectFactory<GameObject>
{
	GameObject _template;
	Transform _parentTransform;

	public GameObjectFactory(GameObject templ, Transform parentTransform = null)
	{
		_template = templ;
		_parentTransform = parentTransform;
	}

	public GameObject CreateObject()
	{
		GameObject go = ((GameObject)Object.Instantiate(_template));
		Transform srcT = _template.transform;
		Transform goT = go.transform;
		if (_parentTransform != null)
		{
			goT.parent = _parentTransform;
			goT.localRotation = srcT.localRotation;
			goT.localScale = srcT.localScale;
		}
		return go;
	}
}