using UnityEngine;
using System.Collections;

// 
// 
public class ListSettings : MonoBehaviour
{
	static ListSettings _Instance;
	public static ListSettings Instance
	{
		get
		{
			if (_Instance == null)
				_Instance = FrUtil.LoadSettingsByName<ListSettings>(@"ListSettings");
			return _Instance;
		}
	}

	[System.Serializable]
	public struct UiAttrib
	{
		public Color listRowColorA; // 목록 짝수행 색상
		public Color listRowColorB; // 목록 홀수행 색상
		
	}
	[Space(5)]
	public UiAttrib uiAttrib;


}
