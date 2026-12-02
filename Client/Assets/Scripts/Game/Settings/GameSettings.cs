using UnityEngine;
using System.Collections;

public class GameSettings : MonoBehaviour
{
	static GameSettings _instance;
	public static GameSettings Instance
	{
		get
		{
			//if (_instance == null)
			//	_instance = FrUtil.LoadSettingsByName<GameSettings>(@"GameSettings");

			return _instance;
		}
	}
	private void Awake()
	{
		_instance = this;
	}

	[Header("GameSettings는 ClientSettings와는 다르게 인스턴스화 됩니다.")]
	public int dummy;
}
