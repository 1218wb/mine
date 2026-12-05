#define USE_PRO
#define NO_CHECK_LOCALIZE // localize helper툴의 '로컬라이즈 안된 텍스트가 검색'에서 제외시킨다.
#if UNITY_EDITOR
using UnityEditor;
#endif
using UnityEngine;
using System.Collections.Generic;
using System;
using System.IO;
using System.Linq;
using System.Text;
using UnityEditor.Callbacks;
//using Assets.Plugins.iOS.Xcode;

#if UNITY_IOS
using UnityEditor.iOS.Xcode;
#endif

#if UNITY_EDITOR
public static class BuildScript
{
	public enum CodeBranchType
	{
		Gamevil,
		Playearth,
	}
    /*--
	// PlistInfo.string path
	public const string PlistInfoStringPath = "/DataTable/Plist";
	static Dictionary<Language, string> dictLanguages = new Dictionary<Language, string>();

	private static Dictionary<Language, string> GetPlist()
	{
		var dict = new Dictionary<Language, string>();

		var path = string.Format("{0}/..{1}", Application.dataPath, PlistInfoStringPath);

		if (!Directory.Exists(path))
			return null;

		var plistDirectories = Directory.GetDirectories(path);

		foreach (var plistDir in plistDirectories)
		{
			var abbreviation = plistDir.Replace("\\", "/").Split('/').Last();
			var indexLanguage = LocalizedAppNameLanguage.Abbreviations.IndexOf(abbreviation);
			if (!indexLanguage.Equals(-1))
			{
				dict.Add((Language)indexLanguage, abbreviation);
			}
		}
		return dict;
	}
    --*/
	private static void PostBuildActions(BuildTarget buildTarget, string path)
	{
#if UNITY_IOS
		if (buildTarget == BuildTarget.iOS)
		{
			var projPath = path + "/Unity-iPhone.xcodeproj/project.pbxproj";
			var proj = new PBXProject();

			proj.ReadFromString(File.ReadAllText(projPath));

			var target = proj.TargetGuidByName("Unity-iPhone");

			proj.AddCapability(target, PBXCapabilityType.GameCenter);
			proj.AddCapability(target, PBXCapabilityType.InAppPurchase);
			proj.AddCapability(target, PBXCapabilityType.PushNotifications);
			proj.AddCapability(target, PBXCapabilityType.AssociatedDomains, path + "/soulhero.entitlements");
			File.WriteAllText(projPath, proj.WriteToString());


			// 로컬라이징 
			dictLanguages.Clear();
			dictLanguages = GetPlist();
			var nameData = new LocalizedAppNameData(Language.English, "Soul Of Heroes");
			foreach (var pair in dictLanguages.Where(pair => !pair.Key.Equals(Language.English)))
			{
				nameData.putLocalization(pair.Key, pair.Value);
			}
			nameData.Apply();

			// launchImages교체 (Unity가 생성한 것 대신 엔터에서 제공한 것으로)
			string launchImagesPath = path + "/Unity-iPhone/Images.xcassets/LaunchImage.launchimage";
			string newLaunchImagesPath = path + "/../iOS_LaunchImages";

			DirectoryInfo srcDir = new DirectoryInfo(newLaunchImagesPath);
			DirectoryInfo destDir = new DirectoryInfo(launchImagesPath);
			// Unity가 생성한 파일들 삭제
			foreach (FileInfo fi in destDir.GetFiles())
				fi.Delete();
			// 엔터 제공 파일들 복사
			foreach (FileInfo fi in srcDir.GetFiles())
				if(fi.Name != "README.txt")
					fi.CopyTo(launchImagesPath + "/" + fi.Name);
		}
#endif
	}

	[PostProcessBuild(100)]
	public static void OnPostProcessBuild(BuildTarget target, string path)
	{

		if (target == BuildTarget.iOS)
		{
			try
			{
				PostBuildActions(target, path);
			}
			catch (Exception e)
			{
				Debug.Log("[test] PostBuildActions e : " + e);
			}
#if GAMEVIL
#if UNITY_IOS
            string projectPath = UnityEditor.iOS.Xcode.PBXProject.GetPBXProjectPath(path);
            PBXProject pbxProject = new UnityEditor.iOS.Xcode.PBXProject();
            string targetGuidName = pbxProject.TargetGuidByName("Unity-iPhone");

            Dictionary<string, string[]> appNameMap = new Dictionary<string, string[]>() 
            {
            { "en", new string[] {"Kingdom of War", "A", "B", "C"} },
            { "Base", new string[] {"Kingdom of War", "A", "B", "C"} },
            { "ko", new string[] {"Kingdom of War", "A", "B", "C"} },
            { "ja", new string[] {"Kingdom of War", "A", "B", "C"} },
            { "de", new string[] {"Kingdom of War", "A", "B", "C"} },
            { "es", new string[] {"Kingdom of War", "A", "B", "C"} },
            { "id", new string[] {"Kingdom of War", "A", "B", "C"} },
            { "pt-PT", new string[] {"Kingdom of War", "A", "B", "C"} },
            { "ru", new string[] {"Kingdom of War", "A", "B", "C"} },
            { "th", new string[] {"Kingdom of War", "A", "B", "C"} },
            { "vi", new string[] {"Kingdom of War", "A", "B", "C"} },
            { "zh-Hans", new string[] {"Kingdom of War", "A", "B", "C"} },
            { "zh-Hants", new string[] {"Kingdom of War", "A", "B", "C"} },
            };

            //AddFramework
            pbxProject.AddFrameworkToProject(targetGuidName, "libsqlite3.0.dylib", false);
            pbxProject.AddFrameworkToProject(targetGuidName, "OpenGLES.framework", false);
            pbxProject.AddFrameworkToProject(targetGuidName, "QuartzCore.framework", false);
            pbxProject.AddFrameworkToProject(targetGuidName, "MediaPlayer.framework", false);
            pbxProject.AddFrameworkToProject(targetGuidName, "MessageUI.framework", false);
            pbxProject.AddFrameworkToProject(targetGuidName, "CoreData.framework", false);
            pbxProject.AddFrameworkToProject(targetGuidName, "CoreMedia.framework", false);
            pbxProject.AddFrameworkToProject(targetGuidName, "Security.framework", false);
            pbxProject.AddFrameworkToProject(targetGuidName, "CoreImage.framework", true);
            pbxProject.AddFrameworkToProject(targetGuidName, "StoreKit.framework", true);
            pbxProject.AddFrameworkToProject(targetGuidName, "AVFoundation.framework", true);
            pbxProject.AddFrameworkToProject(targetGuidName, "Foundation.framework", true);
            pbxProject.AddFrameworkToProject(targetGuidName, "AudioToolbox.framework", true);
            pbxProject.AddFrameworkToProject(targetGuidName, "AssetsLibrary.framework", true);
            pbxProject.AddFrameworkToProject(targetGuidName, "UIKit.framework", true);


            //AddFile
            //pbxProject.AddFile();

            //AddBuildProperty
            pbxProject.AddBuildProperty(targetGuidName, "OTHER_LDFLAGS", "-ObjC");
            pbxProject.SetBuildProperty(targetGuidName, "ENABLE_BITCODE", "NO");


            //URL Scheme
            string plistPath = Path.Combine(path, "Info.plist");
            var plist = new PlistDocument();

            plist.ReadFromFile(plistPath);

            PlistElementArray urlTypeArray = plist.root.CreateArray("CFBundleURLTypes");
            PlistElementDict urlTypeFaceBookDict = urlTypeArray.AddDict();
            PlistElementDict urlTypeGoogleSignDict = urlTypeArray.AddDict();
            PlistElementDict urlTypePartyTrackDict = urlTypeArray.AddDict();
            PlistElementDict urlTypeDeepLinkDict = urlTypeArray.AddDict();

            PlistElementArray urlSchemeFaceBookArray = urlTypeFaceBookDict.CreateArray("CFBundleURLSchemes");
            urlTypeFaceBookDict.SetString("CFBundleTypeRole", "Editor");
            urlSchemeFaceBookArray.AddString("fb1492404001067321");

            PlistElementArray urlSchemeGoogleSignArray = urlTypeGoogleSignDict.CreateArray("CFBundleURLSchemes");
            urlTypeGoogleSignDict.SetString("CFBundleTypeRole", "Editor");
            urlSchemeGoogleSignArray.AddString("com.googleusercontent.apps.20874218164-of3dbbqrbbtaf2ebhg624segur39hs8v");

            PlistElementArray urlSchemePartyTrackArray = urlTypePartyTrackDict.CreateArray("CFBundleURLSchemes");
            urlTypePartyTrackDict.SetString("CFBundleTypeRole", "Editor");
            urlTypePartyTrackDict.SetString("CFBundleURLName", "com.gamevil.kingdomofwar.ios.apple.global.normal");
            urlSchemeFaceBookArray.AddString("KingdomOfWar");

            PlistElementArray urlSchemeDeepLinkArray = urlTypeDeepLinkDict.CreateArray("CFBundleURLSchemes");
            urlTypeDeepLinkDict.SetString("CFBundleTypeRole", "Editor");
            urlTypeDeepLinkDict.SetString("CFBundleURLName", "com.gamevil.kingdomofwar.ios.apple.global.normal");
            urlSchemeFaceBookArray.AddString("com.gamevil.kingdomofwar.ios.apple.global.normal");


            // 書き込み
            plist.WriteToFile(plistPath);

#endif
#endif
		}

		if (target == BuildTarget.Android)
		{

		}
	}


	//[MenuItem("Build/Test")]
	//public static void Test()
	//{
	//	List<string> sceneNames = new List<string>();
	//	foreach (UnityEditor.EditorBuildSettingsScene scene in UnityEditor.EditorBuildSettings.scenes)
	//	{
	//		if (scene.enabled)
	//			sceneNames.Add(scene.path);
	//	}

	//	string outputFileName = "./AndroidProject";


	//	BuildOptions buildOptions = BuildOptions.None;
	//	{
	//		buildOptions |= BuildOptions.AcceptExternalModificationsToPlayer;
	//	}

	//	///////////////////////////////////////////////////////////////////////////////////////////////////////////////////////////////////////////
	//	// 안드로이드 빌드 시스템 설정 ( Gradle, ADT )
	//	EditorUserBuildSettings.androidBuildSystem = AndroidBuildSystem.Gradle;
	//	///////////////////////////////////////////////////////////////////////////////////////////////////////////////////////////////////////////

	//	///////////////////////////////////////////////////////////////////////////////////////////////////////////////////////////////////////////
	//	// 싸인
	//	PlayerSettings.Android.keystoreName = "Keystore/ProjectK.keystore";
	//	PlayerSettings.Android.keystorePass = "entermate2014";
	//	PlayerSettings.Android.keyaliasName = "projectk";
	//	PlayerSettings.Android.keyaliasPass = "entermate2014";
	//	///////////////////////////////////////////////////////////////////////////////////////////////////////////////////////////////////////////
	//	// 기타
	//	PlayerSettings.SplashScreen.show = false;

	//	///////////////////////////////////////////////////////////////////////////////////////////////////////////////////////////////////////////
	//	// 빌드 시작
	//	FrDebug.Log("FileName:" + outputFileName + " version:" + UnityEditor.PlayerSettings.bundleVersion);
	//	BuildPipeline.BuildPlayer(sceneNames.ToArray(), outputFileName, BuildTarget.Android, buildOptions);

	//}

	[MenuItem("Build/BuildResourceFileCopy_Playearth")]
	public static void BuildResourceFileCopy_Playearth()
	{
		BuildResourceFileCopy(CodeBranchType.Playearth);
	}

	public static void BuildResourceFileCopy(CodeBranchType branchType)
	{
		// 기존에 Resources에 존재하는 파일들
		List<string> oldExistingFiles = new List<string>();
		if (Directory.Exists(Application.dataPath + "/Resources"))
		{
			string[] allFiles = Directory.GetFiles(Application.dataPath + "/Resources/", "*.*", SearchOption.AllDirectories);
			foreach (string f in allFiles)
				if (!f.EndsWith(".meta"))
					oldExistingFiles.Add(f.Replace('\\', '/'));
		}
		string originalPath = Application.dataPath + "/MyResources/";
		string copyPath = Application.dataPath + "/Resources/";
		List<string> copyFilePath = new List<string>();
		List<string> copyFolderPath = new List<string>();

		copyFolderPath.Add("DB/Local_Ui");
		copyFolderPath.Add("DB/Local_Guide");
		copyFolderPath.Add("Settings");

		copyFilePath.Add("DB/ContentsUnlockDB.bin.bytes");
		copyFilePath.Add("DB/SoundDB.bin.bytes");
		
		copyFilePath.Add("DB/ContentsUnlockDB.bin.bytes");
		copyFilePath.Add("Sounds/Ui/ui_Button.wav");
		copyFilePath.Add("Sounds/Ui/title1.wav");
		copyFilePath.Add("Sounds/Ui/title2.wav");
		copyFilePath.Add("DB/LoadingScreenDB.bin.bytes");

		string[] coreUIs = {
			"GUI/Title/LiveTitleSceneMainUi.prefab",
			"GUI/Title/FilePatchPopupUi.prefab",
			"GUI/Misc/ConnectingUi.prefab",
			"GUI/Title/languageEditPopupUi.prefab",
			"GUI/Misc/WaitingUi.prefab",
			"GUI/Title/PlayEarthCIMainUi.prefab",
			"GUI/MsgBoxUi/ExceptionMsgBoxUi.prefab",
			"GUI/MsgBoxUi/MsgBoxUi.prefab",
			"GUI/MsgBoxUi/SysMsgBoxUi.prefab",
			"GUI/MsgBoxUi/InstantErrorUi.prefab",
			"GUI/MsgBoxUi/MaintenanceMsgBoxUi.prefab",
			"GUI/DevOption/DevOptionMainUi.prefab",
			"GUI/DevOption/DevOptionCommonPageUi.prefab",
			"Prefabs/DevOptionOpenerPanel.prefab",
			//"GUI/GameConfig/GameConfigServerChangePopupUi.prefab",
			"GUI/Title/TermsPopupUi.prefab",
		};
		foreach(string coreUi in coreUIs)
			copyFilePath.Add(coreUi);

		//번들을 위한 파일 복사
		foreach (string path in copyFilePath)
		{
			//이건 확장자 상관없이 싹싹카피합니다.
			FileInfo file = new FileInfo(originalPath + path);
			FileInfo metaFile = new FileInfo(originalPath + path + ".meta");

			string directoryName = file.DirectoryName;
			directoryName = directoryName.Replace("\\", "/").Replace(originalPath, copyPath);
			if (!System.IO.Directory.Exists(directoryName))
			{
				System.IO.Directory.CreateDirectory(directoryName);
			}

			string destPath = copyPath + path;
			if (File.Exists(destPath))
				File.Delete(destPath);
			if (File.Exists(destPath + ".meta"))
				File.Delete(destPath + ".meta");

			file.CopyTo(destPath);
			metaFile.CopyTo(destPath + ".meta");
			oldExistingFiles.Remove(destPath);
		}

		//특정확장자만 해서 폴더복사
		foreach (string path in copyFolderPath)
		{
			//이건 확장자 상관없이 싹싹카피합니다.

			if (System.IO.Directory.Exists(originalPath + path))
			{
				//폴더의 정보를 가져온다.
				System.IO.DirectoryInfo originalDir = new System.IO.DirectoryInfo(originalPath + path);

				foreach (FileInfo file in originalDir.GetFiles())
				{
					//if (file.Extension != ".meta")
					{
						string directoryName = file.DirectoryName;
						directoryName = directoryName.Replace("\\", "/").Replace(originalPath, copyPath);
						if (!System.IO.Directory.Exists(directoryName))
						{
							System.IO.Directory.CreateDirectory(directoryName);
						}
						string destPath = directoryName + "/" + file.Name;
						if (File.Exists(destPath))
							File.Delete(destPath);

						file.CopyTo(destPath);
						oldExistingFiles.Remove(destPath);
					}
				}
			}
		}

		// 복사목록에 없는 기존 존재하던 파일은 지운다.
		foreach (string f in oldExistingFiles)
		{
			Debug.Log("Resources 폴더에서 필요없는 파일 삭제: " + f);
			File.Delete(f);
		}

		// CoreUi는 uiAtlas를 coreUiAtlas로 교체
		foreach (string coreUi in coreUIs)
		{
		}

		_CreateBuildInfoFile();

		//에디터 리플레쉬
		AssetDatabase.Refresh();
	}

	static void _CreateBuildInfoFile()
	{
		AppBuildInfo info = new AppBuildInfo();
		DateTime date = DateTime.Now;
		info.date = string.Format("{0:00}{1:00}{2:00}_{3:00}{4:00}", date.Year % 100, date.Month, date.Day, date.Hour, date.Minute);

		Directory.CreateDirectory(Application.dataPath + "/Resources");
		File.WriteAllText(Application.dataPath + "/Resources/BuildInfo.txt", FrUtil.ObjToJson(info), Encoding.UTF8);
		AssetDatabase.Refresh();
	}

	public class BuildParam
	{
		public BuildMode buildMode;
		public StoreMode storeMode;
		public string appVersion; // override appVersion
		public int versionCode; // override versionCode
		public bool exportAsAndroidProject;
		public bool developmentBuild;
		public bool useAppGuard;
		public bool il2cpp;
		public bool forceFAT;
		public bool useDebugKeystore;
		public bool appBundle;
		public BuildParam(BuildMode buildMode, bool exportAsAndroidProject, StoreMode storeMode = StoreMode.Default)
		{
			this.buildMode = buildMode;
			this.storeMode = storeMode;
			this.exportAsAndroidProject = exportAsAndroidProject;
		}
	}

	//[MenuItem("Build/Testmode")]
	//public static void TestMode()
	//{
	//    dictLanguages = GetPlist();

	//    foreach (var abbreviation in dictLanguages)
	//    {
	//        Debug.Log("[test] abbreviation : " + abbreviation.Key + " ||" + abbreviation);
	//    }
	//}


	[MenuItem("Build/iOS/LiveMode")]
	public static void PerformIOSBuild_LiveMode()
	{
		PerformIOSBuild(new BuildParam(BuildMode.Live, false));
	}

	[MenuItem("Build/iOS/DevMode")]
	public static void PerformIOSBuild_DevMode()
	{
		PerformIOSBuild(new BuildParam(BuildMode.Dev, false));
	}

	[MenuItem("Build/iOS/QAMode")]
	public static void PerformIOSBuild_QAMode()
	{
		PerformIOSBuild(new BuildParam(BuildMode.QA, false));
	}

    /*--
	[MenuItem("Build/iOS/Post Localized")]
	public static void PerformIOSLocalized()
	{
		Debug.Log("PerformIOSLocalized");
		try
		{
			string path = Application.dataPath + "/../IOSProject";
			string pathData = Application.dataPath + "/.." + PlistInfoStringPath;

			dictLanguages.Clear();
			dictLanguages = GetPlist();
			foreach (var language in dictLanguages)
			{
				var countryCode = language.Value;
				var readFilePath = string.Format("{0}/{1}/InfoPlist.strings", pathData, countryCode);
				var writeFilePath = string.Format("{0}/{1}.lproj/InfoPlist.strings", path, countryCode);

				Debug.Log("path : " + readFilePath + " || " + writeFilePath);

				if (!File.Exists(readFilePath))
					continue;

				if (File.Exists(writeFilePath))
				{
					File.Delete(writeFilePath);
				}
				File.Copy(readFilePath, writeFilePath);
			}
		}
		catch (Exception e)
		{
			Debug.Log("PerformIOSLocalized e : " + e);
		}
	}
    --*/

	[MenuItem("Build/Android/DevMode_ExportAsAndroidProject")]
	public static void PerformAndroidBuild_DevMode()
	{
		PerformAndroidBuild(new BuildParam(BuildMode.Dev, false));
	}
	[MenuItem("Build/Android/DevMode_ExportAsAndroidProject with Development Build")]
	public static void PerformAndroidBuild_DevMode_developmentBuild()
	{
		PerformAndroidBuild(new BuildParam(BuildMode.Dev, false) { developmentBuild = true });
	}

	[MenuItem("Build/Android/QAMode_ExportAsAndroidProject")]
	public static void PerformAndroidBuild_QAMode()
	{
		PerformAndroidBuild(new BuildParam(BuildMode.QA, false));
	}
	
	[MenuItem("Build/Android/LiveMode_ExportAsAndroidProject")]
	public static void PerformAndroidBuild_LiveMode()
	{
		PerformAndroidBuild(new BuildParam(BuildMode.Live, false));
	}

	[MenuItem("Build/Android/LiveMode_ExportAsAndroidProject with Development Build")]
	public static void PerformAndroidBuild_LiveMode_developmentBuild()
	{
		PerformAndroidBuild(new BuildParam(BuildMode.Live, false) { developmentBuild = true });
	}


	/*** 방클 보안툴 관련 확인 유틸리티.
	[MenuItem("Build/DEX무결성 해시값 계산")]
	public static void CheckDexConsistancyHashVal()
	{
		// PlayGamesPlugin.java의 parseValues()에서 계산되는 과정이며
		// 최종 C값이 프론트 서버에 등록된다.

		SHA1 sha = new SHA1CryptoServiceProvider();

		

		// A값: 이미 결정되어 있다. package signature의 SHA1해시값이다.
		string A = "3eKQN+DTIIKHiSZE+Itdaug4LxY="; 
		
		// B값: 역시 상수값. PInfo.java에서 입력
		byte[] PInfo = new byte[] { 29, 36, 93, 34, 84, 19, 15 }; // B로 변환되는 바이트열. (이 값은 가끔 바꿔준다) PInfo.java에 입력되어 있다.
		string B = Convert.ToBase64String(sha.ComputeHash(PInfo));

		// C값: B + A의 해시값. 이 값이 프론트 서버에 등록된다.
		byte[] B_Plus_A_Bytes = Encoding.ASCII.GetBytes(B+A);
		string C = Convert.ToBase64String(sha.ComputeHash(B_Plus_A_Bytes));

		Debug.Log("<color=orange>A: " + A + "</color>");
		Debug.Log("<color=orange>A: " + B + "</color>");
		Debug.Log("<color=orange>C: " + C + "</color>");
	}
	***/

	public static void PerformIOSBuild(BuildParam buildParam)
	{
		//EditorUserBuildSettings.SwitchActiveBuildTarget(BuildTarget.iOS); // batch모드에서는 동작하지 않는다.

		if (EditorUserBuildSettings.activeBuildTarget != BuildTarget.iOS)
			ExceptionUtil.Throw("Active build target is not the iOS.");

		//BuildResourceFileCopy(CodeBranchType.Playearth);

		PerformAndroidBuild(buildParam);
	}


	public static void PerformAndroidBuild(BuildParam buildParam)
	{
		//BuildResourceFileCopy(CodeBranchType.Playearth);

		BuildUtil.SetupSDKRoots();

		// 강제 그린툴 활성화
		bool forceGreenTool = BuildUtil.GetCmdArgAsBool("-forceGreenTool", false);
		// 강제 로깅
		bool forceLogging = BuildUtil.GetCmdArgAsBool("-forceLogging", false);
		// 버전 코드
		int versionCodeOverride = BuildUtil.GetCmdArgAsInt("-versionCode", 0);
		if (buildParam.versionCode != 0)
			versionCodeOverride = buildParam.versionCode;
		// 앱버전 오버라이드
		string appVersionOverride = BuildUtil.GetCmdArgAsString("-appVersion", null);
		if (!string.IsNullOrEmpty(buildParam.appVersion))
			appVersionOverride = buildParam.appVersion;

		// 유니티 Development 빌드
		bool unityDevelopment = BuildUtil.GetCmdArgAsBool("-development", false) || buildParam.developmentBuild;

		string buildTime = BuildUtil.GetCmdArgAsString("-buildTime");
		if (buildTime == null)
			buildTime = DateTime.Now.ToString("yyMMdd_HHmm");

		bool forceFAT = BuildUtil.HasCmdArg("-forceFAT") || buildParam.forceFAT;

		// 앱가드 사용 여부
		bool useAppGuard = BuildUtil.HasCmdArg("-useAppGuard") || buildParam.useAppGuard;

		bool isTrunkBuild = BuildUtil.HasCmdArg("-trunk");

		var storeMode = BuildUtil.GetCmdArgAsString("-storeMode", null);
		if (storeMode != null)
		{
			buildParam.storeMode = (StoreMode)Enum.Parse(typeof(StoreMode), storeMode);
		}

		bool il2cpp = BuildUtil.GetCmdArgAsBool("-il2cpp", false) || buildParam.il2cpp;

		bool useDebugKeystore = BuildUtil.GetCmdArgAsBool("-useDebugKeystore", false) || buildParam.useDebugKeystore;

		bool appBundle = BuildUtil.GetCmdArgAsBool("-appBundle", false) || buildParam.appBundle;
		//_ChageAndroidManifest(buildParam.storeMode);

		//string sslVersionTest = BuildUtil.ExecuteCommand("openssl version");
		//if (string.IsNullOrEmpty(sslVersionTest))
		//{
		//	Debug.LogError("Openssl Not Exist.");
		//	return;
		//}


		//Debug.Log("Openssl Version: " + sslVersionTest);


		//TextAsset versionInfoAsset = AssetDatabase.LoadAssetAtPath("Assets/Resources/VersionInfo.txt", typeof(TextAsset)) as TextAsset;
		//VersionInfo versionInfo = (VersionInfo)FrUtil.JsonToObj<VersionInfo>(versionInfoAsset.text);

		// bundleIdentifier 설정
		//PlayerSettings.bundleIdentifier = _buildData.GooglePlayBundleIdentifier;
		//FrDebug.Log("PlayerSettings.bundleIdentifier : " + PlayerSettings.bundleIdentifier);

		///////////////////////////////////////////////////////////////////////////////////////////////////////////////////////////////////////////
		// 포함할 씬 목록
		List<string> sceneNames = new List<string>();
		foreach (UnityEditor.EditorBuildSettingsScene scene in UnityEditor.EditorBuildSettings.scenes)
		{
			if (scene.enabled)
				sceneNames.Add(scene.path);
		}

		///////////////////////////////////////////////////////////////////////////////////////////////////////////////////////////////////////////
		// Product 세팅

		//PlayerSettings.productName = FrApplication.IsAndroid ? "Golden" : "IU Holdem";
		//var bundleIdentifier = "com.indiflag.goldenpoker";

		//if (buildParam.storeMode.Equals(StoreMode.OneStore))
		//{
		//	bundleIdentifier = "com.indiflag.goldenpoker.one";
		//	PlayerSettings.productName = "GoldenPoker_OneStore";
		//}

		//PlayerSettings.SetApplicationIdentifier(BuildTargetGroup.Android, bundleIdentifier);

		PlayerSettings.defaultInterfaceOrientation = UIOrientation.AutoRotation;
		PlayerSettings.allowedAutorotateToPortrait = false;
		PlayerSettings.allowedAutorotateToPortraitUpsideDown = false;
		PlayerSettings.allowedAutorotateToLandscapeLeft = true;
		PlayerSettings.allowedAutorotateToLandscapeRight = true;

#if USE_PRO
		PlayerSettings.Android.showActivityIndicatorOnLoading = AndroidShowActivityIndicatorOnLoading.DontShow;
		PlayerSettings.iOS.showActivityIndicatorOnLoading = iOSShowActivityIndicatorOnLoading.Large;
		PlayerSettings.iOS.requiresFullScreen = true;
		//PlayerSettings.SplashScreen.show = false;
#endif

		///////////////////////////////////////////////////////////////////////////////////////////////////////////////////////////////////////////
		// 앱 버전

		if (versionCodeOverride != 0)
		{
			PlayerSettings.Android.bundleVersionCode = versionCodeOverride;
			PlayerSettings.iOS.buildNumber = string.Format("{0}.{1}.{2}", versionCodeOverride / 100, (versionCodeOverride % 100) / 10, (versionCodeOverride % 10));
		}

		if (!string.IsNullOrEmpty(appVersionOverride))
			PlayerSettings.bundleVersion = appVersionOverride;
		
		///////////////////////////////////////////////////////////////////////////////////////////////////////////////////////////////////////////
		// 기타

		Debug.Log("PlayerSettings.bundleVersion: " + PlayerSettings.bundleVersion);

		PlayerSettings.Android.targetArchitectures = AndroidArchitecture.ARMv7;
		if(forceFAT)
			PlayerSettings.Android.targetArchitectures = AndroidArchitecture.ARMv7|AndroidArchitecture.ARM64;

		//PlayerSettings.Android.minSdkVersion = AndroidSdkVersions.AndroidApiLevel16;
		PlayerSettings.Android.preferredInstallLocation = AndroidPreferredInstallLocation.Auto;

		if (EditorUserBuildSettings.activeBuildTarget == BuildTarget.Android)
			PlayerSettings.SetScriptingBackend(UnityEditor.Build.NamedBuildTarget.Android, il2cpp ? ScriptingImplementation.IL2CPP : ScriptingImplementation.Mono2x);

		PlayerSettings.iOS.targetDevice = iOSTargetDevice.iPhoneAndiPad;
		PlayerSettings.iOS.targetOSVersionString = "10.0"; // minimum target OS version 고정 하기로 함 fixed.

		EditorUserBuildSettings.buildAppBundle = appBundle;

		///////////////////////////////////////////////////////////////////////////////////////////////////////////////////////////////////////////
		// Define심볼
		string backupDefineSymbols = 
			UnityEditor.PlayerSettings.GetScriptingDefineSymbols(FrApplication.IsIPhone ? UnityEditor.Build.NamedBuildTarget.iOS : UnityEditor.Build.NamedBuildTarget.Android);
		{
			string defaultDefineSymbols = "";

			// XIGN_CODE 제외
			/*
			if (!pureUnityBuild)
				defaultDefineSymbols += ";XIGN_CODE";
			 */

			//string defaultDefineSymbols = "NEW_PATH_FINDER;NAV_PATH_FINDER_EX";
			if (buildParam.buildMode == BuildMode.Live)
				defaultDefineSymbols += ";FR_LIVE_MODE";
			else if (buildParam.buildMode == BuildMode.QA)
				defaultDefineSymbols += ";FR_QA_MODE";
			else
				defaultDefineSymbols += ";FR_DEV_MODE";
			if (forceGreenTool)
				defaultDefineSymbols += ";FORCE_GREEN_TOOL";
			if (forceLogging)
				defaultDefineSymbols += ";FORCE_LOGGING";
			if (useAppGuard)
				defaultDefineSymbols += ";USE_APPGUARD";
			if (buildParam.storeMode.Equals(StoreMode.OneStore))
				defaultDefineSymbols += ";ONE_STORE";
			if(il2cpp)
				defaultDefineSymbols += ";IL2CPP_BACKEND";
			else
				defaultDefineSymbols += ";MONO_BACKEND";
			if(useDebugKeystore)
				defaultDefineSymbols += ";USE_DEBUG_KEYSTORE";

			if (FrApplication.IsIPhone)
				UnityEditor.PlayerSettings.SetScriptingDefineSymbols(UnityEditor.Build.NamedBuildTarget.iOS, defaultDefineSymbols);
			else
				UnityEditor.PlayerSettings.SetScriptingDefineSymbols(UnityEditor.Build.NamedBuildTarget.Android, defaultDefineSymbols);
		}

		///////////////////////////////////////////////////////////////////////////////////////////////////////////////////////////////////////////
		// Output 파일이름
		string outputFileName;

		if (buildParam.exportAsAndroidProject)
		{
			outputFileName = FrApplication.IsAndroid ? "./AndroidProject" : "./IOSProject/";
		}
		else
		{
			//string buildLevelTag = (buildParam.buildMode == BuildMode.Live) ? "_release_" : (buildParam.buildMode == BuildMode.QA) ? "_debug_qa_" : "_debug_dev_";
			int version = FrUtil.VersionStringToInt(PlayerSettings.bundleVersion);
			string revision = GetRevision();
			outputFileName = "GP_";
			outputFileName += buildParam.buildMode.ToString();
			outputFileName += "_v" + version.ToString();
			if(version != UnityEditor.PlayerSettings.Android.bundleVersionCode)
				outputFileName += "_c" + (UnityEditor.PlayerSettings.Android.bundleVersionCode).ToString();

			outputFileName += FrUtil.VersionStringToInt(PlayerSettings.bundleVersion) == UnityEditor.PlayerSettings.Android.bundleVersionCode ? "_" : "_IAP_";
			outputFileName += buildTime;
			outputFileName += "_R" + revision;
			if (unityDevelopment)
				outputFileName += "_development";
			if (isTrunkBuild)
				outputFileName += "_Trunk";
			outputFileName += appBundle? ".aab": ".apk";
		}

		///////////////////////////////////////////////////////////////////////////////////////////////////////////////////////////////////////////
		// 빌드 옵션
		BuildOptions buildOptions = BuildOptions.None;
		{
			if (unityDevelopment)
				buildOptions |= BuildOptions.Development;// | BuildOptions.ConnectWithProfiler);

			//if(buildParam.buildMode != BuildMode.Live)
			//	buildOptions |= BuildOptions.Development;

			// AcceptExternalModificationsToPlayer 이전 프로젝트가 있을 경우 머지한다.
			// 현재 프로젝트에서 ios Jenkins 빌드 시에 PBX 를 읽으려면 Replace 를 해야 읽어진다
			if (buildParam.exportAsAndroidProject && FrApplication.IsAndroid)
				buildOptions |= BuildOptions.AcceptExternalModificationsToPlayer;
		}

		///////////////////////////////////////////////////////////////////////////////////////////////////////////////////////////////////////////
		// 안드로이드 빌드 시스템 설정 ( Gradle, ADT )
		EditorUserBuildSettings.androidBuildSystem = AndroidBuildSystem.Gradle;
		EditorUserBuildSettings.iOSXcodeBuildConfig = XcodeBuildConfig.Release;
		///////////////////////////////////////////////////////////////////////////////////////////////////////////////////////////////////////////

		///////////////////////////////////////////////////////////////////////////////////////////////////////////////////////////////////////////
		// 싸인
		if (useDebugKeystore)
		{
			PlayerSettings.Android.keystoreName = "Keystore/debug.keystore";
			PlayerSettings.Android.keystorePass = "android";
			PlayerSettings.Android.keyaliasName = "androiddebugkey";
			PlayerSettings.Android.keyaliasPass = "android";
		}
		else
		{
			PlayerSettings.Android.keystoreName = "Keystore/GoldenPoker.keystore";
			PlayerSettings.Android.keystorePass = "play0502";
			PlayerSettings.Android.keyaliasName = "mykey";
			PlayerSettings.Android.keyaliasPass = "play0502";
		}
		///////////////////////////////////////////////////////////////////////////////////////////////////////////////////////////////////////////
		// 기타
		//PlayerSettings.SplashScreen.show = false;

		///////////////////////////////////////////////////////////////////////////////////////////////////////////////////////////////////////////
		// 빌드 시작
		FrDebug.Log("FileName:" + outputFileName + " version:" + UnityEditor.PlayerSettings.bundleVersion);

		var res = BuildPipeline.BuildPlayer(sceneNames.ToArray(), outputFileName, FrApplication.IsAndroid ? BuildTarget.Android : BuildTarget.iOS, buildOptions);

		Debug.Log("BuildPlayer returned: " + res.summary.ToString());

		// 에러가 없음에도 문자열이 리턴되는 경우가 있으므로 error키워드를 포함한 경우에만 빌드 예외를 유발시킨다.
		if (res.summary.result != UnityEditor.Build.Reporting.BuildResult.Succeeded)
		{
			throw new Exception("BuildPlayer failure: " + res.summary.result.ToString());
		}

		// DEV_MODE가 LIVE_MODE로 바뀌어 불편하므로 원상복귀.
		UnityEditor.PlayerSettings.SetScriptingDefineSymbols(FrApplication.IsIPhone ? UnityEditor.Build.NamedBuildTarget.iOS : UnityEditor.Build.NamedBuildTarget.Android, backupDefineSymbols);
	}

	static string GetRevision()
	{
		string buildRootDir = Application.dataPath.Substring(0, Application.dataPath.Length - "/Assets".Length);
		string svnRevisionLine;
		if (FrApplication.IsAndroid)
			svnRevisionLine = BuildUtil.ExecuteCommand("svn info \"" + buildRootDir + "\" | find \"Revision\"");
		else
			svnRevisionLine = BuildUtil.ExecuteCommand("svn info \"" + buildRootDir + " | sed -ne 's/^Revision: //p'");

		string svnRevision = svnRevisionLine.Split(new char[] { ' ', '\r', '\n' })[1]; //"문자열 "Revision: 1234\r\n"에서 1234만 취함.
		return svnRevision;
	}

	static void _BeforePureUnityBuild()
	{
		_ChangeAndroidManifestToLegacy();
		//_CopyInternalResourceAssets();
	}

	static void _AfterPureUnityBuild()
	{
		_RestoreAndroidManifest();
		_DeleteInternalResourceAssets();
	}

	//static void _CopyInternalResourceAssets()
	//{
	//	BuildUtil.ExecuteCommand(Application.dataPath + "/BuildResourceFileCopyCmd_Jenkins.bat", Application.dataPath);
	//	AssetDatabase.Refresh();
	//}

	static void _DeleteInternalResourceAssets()
	{
		string resPath = Application.dataPath + "/Resources";
		DirectoryInfo dirInfo = new DirectoryInfo(resPath);
		foreach (var info in dirInfo.GetFiles())
		{
			if (!info.Name.StartsWith("VersionInfo"))
				File.Delete(info.FullName);
		}
		foreach (var info in dirInfo.GetDirectories())
			Directory.Delete(info.FullName, true);
		AssetDatabase.Refresh();
	}

	static void _ChageAndroidManifest(StoreMode storeMode)
	{
		Debug.Log("_ChageAndroidManifest : " + storeMode);
		var pathManifestOrigin = string.Format("{0}{1}.xml", Application.dataPath, "/Plugins/Android/AndroidManifest");
		var pathManifestStore = string.Format("{0}{1}_{2}.xml", Application.dataPath, "/Plugins/Android/AndroidManifest", storeMode);
		File.Copy(pathManifestStore, pathManifestOrigin, true);
		AssetDatabase.Refresh();
	}

	static void _ChangeAndroidManifestToLegacy()
	{
		File.Copy(Application.dataPath + "/Plugins/Android/AndroidManifest.xml", Application.dataPath + "/Plugins/Android/AndroidManifest_withPlugins.xml", true);
		File.Copy(Application.dataPath + "/Plugins/Android/AndroidManifest.withoutPlugins.xml", Application.dataPath + "/Plugins/Android/AndroidManifest.xml", true);
		AssetDatabase.Refresh();
	}

	static void _RestoreAndroidManifest()
	{
		File.Copy(Application.dataPath + "/Plugins/Android/AndroidManifest_withPlugins.xml", Application.dataPath + "/Plugins/Android/AndroidManifest.xml", true);
		File.Delete(Application.dataPath + "/Plugins/Android/AndroidManifest_withPlugins.xml");
		AssetDatabase.Refresh();
	}

}

#endif