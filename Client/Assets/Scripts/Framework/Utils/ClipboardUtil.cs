#define NO_CHECK_LOCALIZE // localize helper툴의 '로컬라이즈 안된 텍스트가 검색'에서 제외시킨다.
using UnityEngine;
using System;
using System.Reflection;

public class ClipboardUtil
{
	private static PropertyInfo m_systemCopyBufferProperty = null;
	private static PropertyInfo GetSystemCopyBufferProperty()
	{
		if (m_systemCopyBufferProperty == null)
		{
			Type T = typeof(GUIUtility);
			m_systemCopyBufferProperty = T.GetProperty("systemCopyBuffer", BindingFlags.Static | BindingFlags.NonPublic);
			if (m_systemCopyBufferProperty == null)
				throw new Exception("Can't access internal member 'GUIUtility.systemCopyBuffer' it may have been removed / renamed");
		}
		return m_systemCopyBufferProperty;
	}

	public static string clipboard
	{
		// 5.2에서는 다음을 사용
		get { return GUIUtility.systemCopyBuffer; }
		set { GUIUtility.systemCopyBuffer = value; }
		//get
		//{
		//	PropertyInfo P = GetSystemCopyBufferProperty();
		//	return (string)P.GetValue(null, null);
		//}
		//set
		//{
		//	PropertyInfo P = GetSystemCopyBufferProperty();
		//	P.SetValue(null, value, null);
		//}
	}
}