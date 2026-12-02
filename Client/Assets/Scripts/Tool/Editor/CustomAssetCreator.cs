using UnityEngine;
using UnityEditor;
using System.Collections;
using System.IO;

/// <summary>
/// 커스텀 애셋파일을 새로 생성합니다.
/// </summary>
public class CustomAssetCreator
{

	[MenuItem("Assets/Create/Animation Curve")]
	public static void CreateAnimationCurveAsset()
	{
		CreateAsset<AnimationCurveAsset>("AnimationCurve");
	}

	//[MenuItem("Assets/Create/Gimmick Color Setting")]
	//public static void CreateGimmickColorSettingAsset()
	//{
	//    CreateAsset<GimmickColorSetting>("GimmickColorSetting");
	//}
 
	//[MenuItem("Assets/Create/CollectionDbSo")]
	//public static void CreateCollectionDbSo()
	//{
	//    CreateAsset<CollectionDbSo>("CollectionDbSo");
	//}    
    
	//[MenuItem("Assets/Create/CmSlotPatternProbDbSo")]
	//public static void CreateCmSlotPatternProbDbSo()
	//{
	//    CreateAsset<CmSlotPatternProbDbSo>("CmSlotPatternProbDbSo");
	//}     
    
	public static void CreateAsset<T>(string assetName) where T : ScriptableObject
	{
		T asset = ScriptableObject.CreateInstance<T>();

		string path = AssetDatabase.GetAssetPath(Selection.activeObject);
		if (path == "")
		{
			path = "Assets";
		}
		else if (Path.GetExtension(path) != "")
		{
			path = path.Replace(Path.GetFileName(AssetDatabase.GetAssetPath(Selection.activeObject)), "");
		}

		string assetPathAndName = AssetDatabase.GenerateUniqueAssetPath(path + "/New " + assetName + ".asset");

		AssetDatabase.CreateAsset(asset, assetPathAndName);

		AssetDatabase.SaveAssets();
		EditorUtility.FocusProjectWindow();
		Selection.activeObject = asset;
	}
}
