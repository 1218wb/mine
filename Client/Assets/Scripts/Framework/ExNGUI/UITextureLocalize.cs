#if UNITY_EDITOR
using UnityEditor;
#endif
using UnityEngine;
using System.Collections;

// UITexture 이미지에 대해, 언어별 파일이름에 기반한 로컬라이즈를 수행한다.
// 예로, myPath/aaa_Kor 와 myPath/aaa_Eng 등의 텍스쳐 파일들이 있는 경우에 해당된다. 
[ExecuteInEditMode]
public class UITextureLocalize : MonoBehaviour
{
	// 변경 대상
	public UITexture _tex;

	// 경로문자열을 로컬라이즈 할 포메팅 문자열. 단, 언어 타입이 삽입될 '{0}' 인자 키워드를 포함해야 한다. 예) myPath/myTex{0}_sub
	[Header("(비어있는 경우 자동으로 지정된 텍스쳐로부터 포멧문자열을 추출해 줌)")]
	public string _texPathFormat;
	void Start ()
	{
		if (Application.isPlaying)
		{
			if (_tex == null)
				_tex = GetComponent<UITexture>();

			if (_tex != null && !string.IsNullOrEmpty(_texPathFormat))
				_tex.Load(string.Format(_texPathFormat, I18N.GetCurrentFileNameSuffix()));
		}
	}

	// 개발자 편의기능. 편집모드에서 UITexture에 Eng 또는 Kor에 해당되는 텍스쳐가 지정되어 있는 경우
	// 자동으로 UITexture 및 경로 포메팅 문자열을 추출해 준다.
#if UNITY_EDITOR
	void Update ()
	{
		if (!Application.isPlaying)
		{
			if (_tex == null)
				_tex = GetComponent<UITexture>();
			if (_tex != null && _tex.mainTexture != null && string.IsNullOrEmpty(_texPathFormat))
			{
				string resPath = FrUtil.ExtractResPath(AssetDatabase.GetAssetPath(_tex.mainTexture));
				if (resPath.StartsWith("MyResources/"))
					resPath = resPath.Substring("MyResources/".Length);

				_texPathFormat = resPath.Replace("_Eng", "_{0}");
				_texPathFormat = _texPathFormat.Replace("_Kor", "_{0}");
			}
		}
	}
#endif
}
