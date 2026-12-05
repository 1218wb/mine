using UnityEngine;
using System.Collections;
using UnityEditor;

public class CustomAssetPostprocessor : AssetPostprocessor
{
	static readonly string DEFAULTS_KEY = "DEFAULTS_DONE";
	static readonly uint DEFAULTS_VERSION = 1;

	bool isAssetProcessed
	{
		get
		{
			string key = string.Format("{0}_{1}", DEFAULTS_KEY, DEFAULTS_VERSION);
			return assetImporter.userData.Contains(key);
		}
		set
		{
			string key = string.Format("{0}_{1}", DEFAULTS_KEY, DEFAULTS_VERSION);
			assetImporter.userData = value ? key : string.Empty;
		}
	}

	void OnPreprocessModel()
	{
		// 첫 임포트시만 교정한다.
		if (isAssetProcessed)
			return;

		ModelImporter importer = assetImporter as ModelImporter;

		string name = importer.assetPath.ToLower();

		if (name.Substring(name.Length - 4, 4) == ".fbx")
		{
			if(name.Contains("CombatStand"))
				importer.animationRotationError = 0.1f;
			else
				importer.animationRotationError = 0.5f;
			importer.animationPositionError = 2;
			importer.animationScaleError = 2;
			importer.isReadable = false;
			// importMaterials = false 와 동일 (Unity 2019.3+ API)
			importer.materialImportMode = ModelImporterMaterialImportMode.None;
			isAssetProcessed = true;
		}
	}
}
