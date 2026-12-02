#if UNITY_EDITOR
using UnityEditor;
#endif

using UnityEngine;
using System.Collections;

public class PathUtil 
{
	// 시스템파일경로를 유니티 Resources하위 경로로 변환.
	// 경로에서 'Assets/Resources/'까지 문자열을 떼어버린다.
	public static string ConvertToResourcesPath(string filePath)
	{
		if (string.IsNullOrEmpty(filePath))
			return null;
		if (filePath.IndexOf('\\') != -1)
			filePath = filePath.Replace('\\', '/');
		string cutoffPathSegment = @"Assets/MyResources/";
		int pos = filePath.IndexOf(cutoffPathSegment);
		string assetPath = filePath.Substring(pos + cutoffPathSegment.Length);
		assetPath = assetPath.Substring(0, assetPath.LastIndexOf('.'));
		return assetPath;
	}
}
