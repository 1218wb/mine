using UnityEngine;
using System.Collections;

[ExecuteInEditMode]
public abstract class MonoSingleton<Type> : MonoBehaviour where Type : MonoSingleton<Type>
{
	static protected Type _instance;

#if UNITY_EDITOR
	// [ExecuteInEditMode]를 사용하는 오브젝트에서 발생하는 static 변수 비초기화 문제를 해결하기 위함
	static bool _willBeDestroyed
	{
		get
		{
			return Application.isPlaying ? _willBeDestroyedOnPlay : _willBeDestroyedOnEdit;
		}
		set
		{
			if (Application.isPlaying)
				_willBeDestroyedOnPlay = value;
			else
				_willBeDestroyedOnEdit = value;
		}
	}
	static bool _willBeDestroyedOnEdit = false;
	static bool _willBeDestroyedOnPlay = false;
#else
	static bool _willBeDestroyed = false;
#endif

	/// <summary>
	/// 이 오브젝트가 위치할 상위 오브젝트를 결정하는 용도이다.
	/// SoundManager.GetSingletonParent() 참고.
	/// </summary>
	public abstract GameObject GetSingletonParent();

	static public Type Instance
	{
		get
		{
			if (_instance == null)
			{
				//FrDebug.Log(typeof(Type).Name + ".Instance call: Want Instance. _willBeDestroyed:" + _willBeDestroyed + " isPlaying:" + Application.isPlaying);

				// PlayMode 또는 EditMode 종료 과정에서 파괴된 Singleton의 Instance를 다시 참조하려고 할 때는 또 다시 인스턴스가 생성되면 안된다.
				if (_willBeDestroyed/* && !Application.isEditor*/)
				{
					return null;
				}
				CreateInstance();
			}
			return _instance;
		}
	}

	static public void CreateInstance()
	{
		if (_instance)
		{
			//FrDebug.Log(typeof(Type).Name + " has already created.");
			return;
		}
		//FrDebug.Log(typeof(Type).Name + ": Instance no exists. Create New One.");

		GameObject go = new GameObject(typeof(Type).Name, typeof(Type));
		_instance = go.GetComponent<Type>();
		
		//FrDebug.Log(typeof(Type).Name + ": Instance created:" + instance.ToString());

		GameObject parentGo = _instance.GetSingletonParent();
		if(parentGo != null)
			go.transform.parent = parentGo.transform;

		
		//go.hideFlags = HideFlags.DontSave;

		//FrDebug.Log(typeof(Type).Name + ".CreateInstance() tick:" + Time.frameCount);
		_instance.init();
	}

	public virtual void init()
	{
	}

	static public void DestroyInstance()
	{
		if (_instance != null)
			Object.Destroy(_instance.gameObject);
		_instance = null;
	}

	void Start()
	{
		//FrDebug.Log(typeof(Type).Name + ".Start() tick:" + Time.frameCount);
	}

	virtual protected void OnEnable()
	{
		// Singleton이 ExecuteInEditMode로 동작하는 경우, 스크립트가 변경되어
		// GameObject만 남아있고 instance 값이 사라지는 경우 복구처리.
		if (!_instance)
			_instance = this as Type;
		
		//FrDebug.Log(typeof(Type).Name + ".OnEnable() tick:" + Time.frameCount);
	}

	void OnDisable()
	{
		//FrDebug.Log(typeof(Type).Name + ".OnDisable() tick:" + Time.frameCount);
	}

	protected virtual void Awake()
	{
#if UNITY_EDITOR
		// [ExecuteInEditMode]를 사용하는 오브젝트에서 발생하는 static 변수 비초기화 문제를 해결하기 위함
		if (Application.isPlaying)
			_willBeDestroyedOnEdit = false;
		else
			_willBeDestroyedOnPlay = false;
#endif

		if (_willBeDestroyed)
			FrDebug.Log(name + " " + GetInstanceID() + ": _willBeDestroyed remained true on Awake() !!");

		_willBeDestroyed = false;
		// Singleton이 ExecuteInEditMode로 동작하는 경우, 스크립트가 변경되어
		// GameObject만 남아있고 instance 값이 사라지는 경우 복구처리.
		if (!_instance)
			_instance = this as Type;

		//DontDestroyOnLoad(gameObject);

		//FrDebug.Log(typeof(Type).Name + ".Awake() tick:" + Time.frameCount);
	}

	void OnDestroy()
	{
		//FrDebug.Log(typeof(Type).Name + ": OnDestroy:" + instance.ToString() + " FrameCnt: " + Time.frameCount + " isPlaying:" + Application.isPlaying);
		_willBeDestroyed = true;
	}
}