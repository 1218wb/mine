using UnityEngine;
using System.Collections;
using System;

// 버전에 따른 코드분기가 필요한 경우, 해당 버전태그를 추가바람.
public enum VersionTag
{
	MAXIMUM = 0,
	//V110 = 110,
	//V180 = 180,
	//GrandOpen = 200, // 소프트런칭 이후 그랜드 런칭

}

/// <summary>
/// 클라이언트 버전값 래퍼.  'FrVersion.Current'로 현재 버전을 참조하거나 버전에 따른 코드 플로우 컨트롤시 사용한다.
/// 
///	    예) if (FrVersion.Current >= VersionTag.Patch08b)
///        {
///           // 08월30일 패치용 구현
///        }
/// </summary>
public struct FrVersion : IEquatable<FrVersion>, IFormattable
{
	static int versionFromPlayerSettings = 0;

	public static FrVersion Current
	{
		get
		{
			if(Application.isEditor)
			{
				// 에디터에서는 DeveloperTool에서 사용자 정의가 가능하다.
				if (DeveloperConfig.Instance.versionOverride == (int)VersionTag.MAXIMUM)
					return 999;
				else
				{
					return DeveloperConfig.Instance.versionOverride;
				}
			}
			else
			{
				return FrVersion.versionFromPlayerSettings;
			}
		}
	}

	int _value;

	static FrVersion()
	{
		FrVersion.versionFromPlayerSettings = FrUtil.VersionStringToInt(Application.version);
	}

	private FrVersion(int value)
	{
		_value = value;
	}

	public int ToInt()
	{
		return _value;
	}

	public LangLimitType GetLangLimitType()
	{
		// 현재 영어 한국어 밖에 없으므로 아래와 같이 제한함.
		// 추후 다른 언어가 추가되면 아래 타입을 적절하게 수정.
		return LangLimitType.EngKorOnly;
	}

#region operators, overrides, interface implementations
	public static implicit operator FrVersion(int value)
	{
		return new FrVersion(value);
	}

	public static implicit operator int(FrVersion ver)
	{
		return ver.ToInt();
	}
	public static implicit operator VersionTag(FrVersion ver)
	{
		return (VersionTag)ver.ToInt();
	}
	public override bool Equals(object obj)
	{
		if (!(obj is FrVersion))
			return false;
		return Equals((FrVersion)obj);
	}

	public bool Equals(FrVersion obj)
	{
		return _value == obj.ToInt();
	}

	public override int GetHashCode()
	{
		return _value.GetHashCode();
	}

	public override string ToString()
	{
		return string.Format("{0}.{1}.{2}", _value / 100, (_value % 100) / 10, (_value % 10));
	}

	public string ToString(string format)
	{
		return _value.ToString(format);
	}

	public string ToString(IFormatProvider provider)
	{
		return _value.ToString(provider);
	}

	public string ToString(string format, IFormatProvider provider)
	{
		return _value.ToString(format, provider);
	}

	//! @endcond
#endregion

}

public enum LangLimitType
{
	None,
	EngOnly,
	EngKorOnly
}