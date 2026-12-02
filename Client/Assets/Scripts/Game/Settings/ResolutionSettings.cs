using UnityEngine;
using System;
using System.Collections.Generic;

public class ResolutionSettings : MonoBehaviour
{
	static ResolutionSettings _Instance;
	public static ResolutionSettings Instance
	{
		get
		{
			if (_Instance == null)
				_Instance = FrUtil.LoadSettingsByName<ResolutionSettings>(@"ResolutionSettings");

			return _Instance;
		}
	}

	public ResolutionManager.OpType opType;
	[Header("비율 크기 순으로 나열해 주세요")]
	public ResolutionDef[] resolutions;
}
