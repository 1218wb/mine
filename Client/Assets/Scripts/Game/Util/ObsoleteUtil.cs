#pragma warning disable 0618 // obsolete feature
#if UNITY_EDITOR
using UnityEditor;
#endif
using UnityEngine;
using System.Collections;

/// <summary>
/// obsoleted function들을 모아놓음. 모두 해결해야 함.
/// </summary>
public static class ObsoleteUtil
{
	public static void ParticleSystemSetEmitRate(ParticleSystem ps, float rate)
	{
		ps.emissionRate = rate;
	}
	public static float ParticleSystemGetEmitRate(ParticleSystem ps)
	{
		if (ps == null)
			return 0;
		return ps.emissionRate;
	}
	public static int Application_GetLoadedLevel()
	{
		return Application.loadedLevel;
	}
	public static string GetLoadedLevelName()
	{
		return Application.loadedLevelName;
	}
	public static void Application_LoadLevel(string name)
	{
		Application.LoadLevel(name);
	}
	public static void Application_LoadLevel(int idx)
	{
		Application.LoadLevel(idx);
	}
	public static AsyncOperation Application_LoadLevelAsync(string name)
	{
		AsyncOperation async = Application.LoadLevelAsync(name);
		return async;
	}


	// 임시로 obsoleUtil에 넣음 
	// 추후 이동 예정
	public static void FinalizeLevelAsync(string name)
	{
        Resources.UnloadUnusedAssets();
		//FrResources.Instance.UnLoadLevelAsync(name);
	}

	public static Material CreateMaterialByShaderText(string text)
	{
		return new Material(text);
	}

	//public static void UniWebViewPlugin_InputEvent(string name, int x, int y, float deltaY, 
	//						 bool buttonDown, bool buttonPress, bool buttonRelease,
	//						 bool keyPress, short keyCode, string keyChars, Texture2D tex)
	//{
	//	// Texture2D.GetNativeTextureID()가 obsolete됨. UniWebView 새버전을 구해야할 것 같다.
	//	UniWebViewPlugin.InputEvent(name, x, y, deltaY, buttonDown, buttonPress, buttonRelease, keyPress, keyCode, keyChars, tex.GetNativeTextureID());
	//}
	//public static void UniWebViewPlugin_IssuePluginEvent(int webViewId)
	//{
	//	GL.IssuePluginEvent(webViewId);
	//}

#if UNITY_EDITOR
	public static string EditorApplication_GetCurrentScene()
	{
		return EditorApplication.currentScene;
	}
	public static void EditorApplication_OpenScene(string path)
	{
		EditorApplication.OpenScene(path);
	}

	public static void PlayerSettings_IOS_targetOSVersion_7_0()
	{
		PlayerSettings.iOS.targetOSVersion = iOSTargetOSVersion.iOS_7_0;
	}

	public static int TextureImporterSettings_get_maxTextureSize(TextureImporterSettings settings)
	{
		return settings.maxTextureSize;
	}
	public static void TextureImporterSettings_set_maxTextureSize(TextureImporterSettings settings, int size)
	{
		settings.maxTextureSize = size;
	}
	public static void TextureImporterSettings_set_textureFormat(TextureImporterSettings settings, TextureImporterFormat format)
	{
		settings.textureFormat = format;
	}
	public static void TextureImporterSettings_set_textureFormat_to_AutomaticTruecolor(TextureImporterSettings settings)
	{
		settings.textureFormat = TextureImporterFormat.AutomaticTruecolor;
	}

#endif
}
