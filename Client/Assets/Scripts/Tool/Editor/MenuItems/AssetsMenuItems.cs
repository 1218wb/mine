using UnityEngine;
using System.Collections;
using UnityEditor;
using System.Collections.Generic;
using System.IO;
using System.Text;
using System;

public class AssetsMenuItems 
{
	// 여러 텍스쳐들의 텍스쳐 임포트 설정을 인스펙터로 일괄적으로 변경하기 위해
	// 폴더를 선택하고 "Select All Texture Assets" 를 클릭하면
	// 선택한 폴더 이하의 모든 텍스쳐가 선택됨. 이후 인스펙터로 임포트 설정을 바꾸면 됨.
	[MenuItem("Assets/Selection Tool/Select All Texture2D Reculsively")]
	public static void SelectSameTypeObjectsInFolder()
	{
		//--EditorAssetTool.SelectMaterialObjectsInFolder(typeof(UnityEngine.Texture2D));
	}

	[MenuItem("Assets/Selection Tool/Select All Material Reculsively")]
	public static void SelectMaterialObjectsInFolder()
	{
        //--EditorAssetTool.SelectMaterialObjectsInFolder(typeof(UnityEngine.Material));
    }
    [MenuItem("Assets/Selection Tool/Select All Audio Clips Reculsively")]
	public static void SelectAudioClipsObjectsInFolder()
	{
        //--EditorAssetTool.SelectMaterialObjectsInFolder(typeof(UnityEngine.AudioClip));
    }
    [MenuItem("Assets/Selection Tool/Select All Character Models Reculsively")]
	public static void SelectCharacterModelObjectsInFolder()
	{
        //--EditorAssetTool.SelectCharacterModelsInFolder();
    }
    [MenuItem("Assets/Selection Tool/Select All FBX Reculsively")]
	public static void SelectFBXsInFolder()
	{
		EditorAssetTool.SelectFBXsInFolder(false);
	}
	[MenuItem("Assets/Selection Tool/Select All Animation FBX Reculsively")]
	public static void SelectAnimFBXsInFolder()
	{
		EditorAssetTool.SelectFBXsInFolder(true);
	}
	[MenuItem("Assets/Selection Tool/Select All Core UIs Reculsively")]
	public static void SelectAllCoreUis()
	{
		EditorAssetTool.SelectAllCoreUis();
	}
	[MenuItem("Assets/Sfx Tool/Create Quick Material - Alpha blend")]
	public static void CreateMaterial_NormalAlphaBlend()
	{
		EditorAssetTool.CreateMaterialsForSelection(EditorAssetTool.MaterialType.AlphaBlend);
	}
	[MenuItem("Assets/Sfx Tool/Create Quick Material - Additive color")]
	public static void CreateMaterial_AdditiveColor()
	{
		EditorAssetTool.CreateMaterialsForSelection(EditorAssetTool.MaterialType.AdditiveColor);
	}

	//[MenuItem("Assets/Resource Check Tool/Find All Assets Using The Script")]
	[MenuItem("Assets/Resource Check Tool/이 스크립트를 사용하는 모든 에셋찾기")]
	public static void FindAllAssetsUsingTheScript()
	{
		EditorAssetTool.FindAllAssetsUsingTheScript();
	}

	[MenuItem("Assets/Resource Check Tool/이 Prefab을 사용하는 모든 UI,Effect찾기")]
	public static void FindAllUiAssetsUsingThePrefab()
	{
		EditorAssetTool.FindAllUiAssetsUsingThePrefab();
	}

	// Project 윈도우에서 선택된 AudioClip 이 사용된 GameObject 와 Sfx 를 찾아서 Console 윈도우에 출력함
	[MenuItem("Assets/Resource Check Tool/Find Object Using AudioClip")]
	public static void FindObjectUsingAudioClip()
	{
		//ResourceCheckUtil.FindObjectUsingAudioClip();
	}

	// Project 윈도우에서 선택된 Texture 혹은 Particle 이 Sfxs 폴더 내 어떤 Sfx 에서
	// 참조되었는지 찾아서 결과를 Console 윈도우에 출력함
	[MenuItem("Assets/Resource Check Tool/Find Sfx Using Texture or Particle")]
	public static void FindSfxUsingTexture()
	{
		EditorAssetTool.FindSfxUsingSelectedAsset("*.prefab");
	}

	[MenuItem("Assets/Resource Check Tool/이 이미지를 사용하는 모든 에셋 찾기")]
	public static void FindAllPrefabsUsingSelectedImgAsset()
	{
		EditorAssetTool.FindAllPrefabsUsingSelectedImgAsset();
	}

	// 중복 오브젝트 이름을 찾음
	[MenuItem("Assets/Resource Check Tool/Find Dupliaced Object")]
	public static void FindDuplicatedObject()
	{
		EditorAssetTool.FindDuplicatedObject();
	}

	//[MenuItem("Assets/스키닝 최적화 옵션 켜기", true, 0)]
	//static public bool ChangeToSkinningOptimizedModel_Check()
	//{
	//	return SkinningOptimizationOptionTool.CheckMenuEnable(false);
	//}

	//[MenuItem("Assets/스키닝 최적화 옵션 켜기", false, 0)]
	//static public void ChangeToSkinningOptimizedModel()
	//{
	//	SkinningOptimizationOptionTool.FindAssociatedPrefabsAndConfirmToGo(false);
	//}

	//[MenuItem("Assets/스키닝 최적화 옵션 끄기", true, 0)]
	//static public bool ChangeToSkinningUnoptimizedModel_Check()
	//{
	//	return SkinningOptimizationOptionTool.CheckMenuEnable(true);
	//}
	//[MenuItem("Assets/스키닝 최적화 옵션 끄기", false, 0)]
	//static public void ChangeToSkinningUnoptimizedModel()
	//{
	//	SkinningOptimizationOptionTool.FindAssociatedPrefabsAndConfirmToGo(true);
	//}

	[MenuItem("Assets/Get Revision", false, 0)]
	static public void GetRevision()
	{
		UnityEngine.Object o = Selection.objects[0];
		string assetPath = AssetDatabase.GetAssetPath(o);
		string filePath = Path.GetFullPath(assetPath);

		string local, head;
		if (!FrEditorUtil.GetSvnRevision(filePath, out local, out head))
		{
			FrEditorUtil.MsgBox("svn명령어를 실행할 수 없습니다. svn tool을 설치하거나 tortoiseSVN 최신버전을 설치하세요.");
			return;
		}
		Debug.Log("Local:" + local + "  Head:" + head);
	}
	
}
