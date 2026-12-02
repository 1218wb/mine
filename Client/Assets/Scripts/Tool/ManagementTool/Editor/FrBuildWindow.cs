using UnityEditor;
using UnityEngine;
using System.IO;
using System.Collections;
using System.Collections.Generic;

public class FrBuildWindow : EditorWindow
{
	PrefString _appVersionString = new PrefString("FrBuildTool.appVersionString", "1.0.0");
	PrefInt _appVersionCode = new PrefInt("FrBuildTool.appVersionCode", 100);
	PrefInt _appBuildMode = new PrefInt("FrBuildTool.appBuildMode", 2);
	PrefBool _isOneStore = new PrefBool("FrBuildTool.isOneStore", false);
	PrefBool _useAppguard = new PrefBool("FrBuildTool.useAppguard", false);
	PrefBool _useDevelopmentBuild = new PrefBool("FrBuildTool.developmentBuild", false);
	PrefBool _useIL2CPP = new PrefBool("FrBuildTool.il2cpp", true);
	PrefBool _useFAT = new PrefBool("FrBuildTool.useFAT", false);
	PrefBool _useDebugKeystore = new PrefBool("FrBuildTool.useDebugKeystore", false);
	PrefBool _buildAppBundle = new PrefBool("FrBuildTool.buildAppBundle", false);
	PrefString _bundleVersion = new PrefString("FrBuildTool.bundleVersion", "1111");
	PrefBool _bundleCleanBuild = new PrefBool("FrBuildTool.bundleCleanBuild", false);

	// 마스터파일이 번들파일이 포함된 폴더 안에 저장할 경우 true, 기존처럼 폴더 밖에 저장할 경우 false
	PrefBool _isNewFolderStructure = new PrefBool("FrBuildTool.isNewFolderStructure", false);   

	PrefString _bundleTestFilter = new PrefString("FrBuildTool.bundleTestFilter"); // aaa;bbb 세미콜론 구분자로 단어 입력. 이 단어가 들어간 리소스만 번들 빌드

	[MenuItem("Build/Build Window", false, 0)]
	public static EditorWindow StaticInit()
	{
		EditorWindow window = GetWindow(typeof(FrBuildWindow));
		window.titleContent = new GUIContent("Build");
		window.minSize = new Vector2(300, 300);

		window.Show();
		return window;
	}

	void OnEnable()
	{
		//_appVersion.value = PlayerPrefs.GetString("FrBuildTool.appVersion", "1.0.0");
		//_appBuildMode = (BuildMode)PlayerPrefs.GetInt("FrBuildTool.appBuildMode", 0);

		//_bundleVersion = PlayerPrefs.GetString("FrBuildTool.bundleVersion", AssetBundleConfig.INITIAL_BUNDLE_VERSION);
		//_bundleUseLZMA = PlayerPrefs.GetInt("FrBuildTool.useLZMA", 1) == 1;
		//_bundleCleanBuild = PlayerPrefs.GetInt("FrBuildTool.cleanBuild", 0) == 1;
		//_bundleForceRebuild = PlayerPrefs.GetInt("FrBuildTool._forceRebuild", 0) == 1;
		//_testFilter = PlayerPrefs.GetString("FrBuildTool.testFilter", "");
	}

	void OnDisable()
	{
	}

	void OnGUI()
	{
		EditorGUILayout.LabelField("──────── App Build ────────");

		EditorGUIUtility.labelWidth = 100;
		
		GUILayoutOption W = GUILayout.Width(EditorGUIUtility.labelWidth + 200);
		_appVersionString.value = EditorGUILayout.TextField("App Version", _appVersionString.value, W);
		_appVersionCode.value = EditorGUILayout.IntField("Version Code", _appVersionCode.value, W);
		if (FrApplication.IsAndroid)
		{
			_useIL2CPP.value = EditorGUILayout.Toggle("IL2CPP(Android)", _useIL2CPP.value, W);
		}
		_appBuildMode.value = (int)(BuildMode)EditorGUILayout.EnumPopup("BuildMode", (BuildMode)_appBuildMode.value, W);
		_useDevelopmentBuild.value = EditorGUILayout.Toggle("Development Build", _useDevelopmentBuild.value, W);
		
		if (FrApplication.IsAndroid)
		{
			//_isOneStore.value = EditorGUILayout.Toggle("OneStore", _isOneStore.value, W);
			_useAppguard.value = EditorGUILayout.Toggle("Use Appguard", _useAppguard.value, W);
			_useFAT.value = EditorGUILayout.Toggle("Use FAT", _useFAT.value, W);
			_useDebugKeystore.value = EditorGUILayout.Toggle("Use DebugKeystore", _useDebugKeystore.value, W);
			_buildAppBundle.value = EditorGUILayout.Toggle("Build AppBundle", _buildAppBundle.value, W);
		}

		if (GUILayout.Button("Build", GUILayout.Width(120), GUILayout.Height(40)))
		{
			BuildScript.BuildParam buildParam = new BuildScript.BuildParam((BuildMode)_appBuildMode.value, false, _isOneStore.value ? StoreMode.OneStore : StoreMode.Default);
			buildParam.useAppGuard = _useAppguard.value;
			buildParam.appVersion = _appVersionString.value;
			buildParam.versionCode = _appVersionCode.value;
			buildParam.developmentBuild = _useDevelopmentBuild.value;
			buildParam.il2cpp = _useIL2CPP.value;
			buildParam.forceFAT = _useFAT.value;
			buildParam.useDebugKeystore = _useDebugKeystore.value;
			buildParam.appBundle = _buildAppBundle.value;
			try
			{
				if (FrEditorUtil.ConfirmMsgBox("Build를 시작하시겠습니까?"))
				{
					double startTime = EditorApplication.timeSinceStartup;

					if (FrApplication.IsAndroid)
						BuildScript.PerformAndroidBuild(buildParam);
					else
						BuildScript.PerformIOSBuild(buildParam);

					double elapsedTime = EditorApplication.timeSinceStartup - startTime;

					FrEditorUtil.MsgBox("완료되었습니다(걸린시간: " + (elapsedTime / 60).ToString("F1") + "분)");
				}
			}
			catch (System.Exception e)
			{
				FrEditorUtil.MsgBox("에러발생: " + e.Message);
			}
		}
		
		GUILayout.Space(10);

		EditorGUILayout.LabelField("──────── Bundle Build ────────");


		_bundleVersion.value = EditorGUILayout.TextField("Bundle Version", _bundleVersion.value, W);
		_bundleCleanBuild.value = EditorGUILayout.Toggle("Force Rebuild", _bundleCleanBuild.value, W);
		_isNewFolderStructure.value = EditorGUILayout.Toggle("isNewFolderStructure", _isNewFolderStructure.value, W);

		string osType = FrUtil.GetPlatformName();

		if (GUILayout.Button("Build AssetBundle", GUILayout.Width(120), GUILayout.Height(40)))
		{
			if (FrEditorUtil.ConfirmMsgBox("번들 빌드를 시작하시겠습니까?"))
			{
				AssetBundleBuilder._testFilter = _bundleTestFilter.value.ToLower();

				double startTime = EditorApplication.timeSinceStartup;

				AssetBundleBuilder.StartBuild(_bundleVersion.value, "Live", osType, _bundleCleanBuild.value, true, _bundleCleanBuild.value, _isNewFolderStructure.value);

				double elapsedTime = EditorApplication.timeSinceStartup - startTime;

				FrEditorUtil.MsgBox("완료되었습니다(걸린시간: " + (elapsedTime / 60).ToString("F1") + "분)");
			}
		}

		GUILayout.Space(20);

		GUILayout.Label("Test Filter");
		_bundleTestFilter.value = EditorGUILayout.TextField(_bundleTestFilter.value, W);

	}

}



