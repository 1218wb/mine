using UnityEngine;
using System.Collections;
using UnityEditor;
using System.Collections.Generic;
using System.IO;
using System.Text;
using System;

#if UNUSED
public static class SkinningOptimizationOptionTool
{
	/// <summary>
	/// FBX 에셋에서만 컨텍스트 메뉴가 활성화 되게 한다. 추가로 FBX의 'optimizeGameObjects' 옵션 여부에 따라 최적화 컨버팅, 비최적화 컨버팅 활성화를 결정한다.
	/// </summary>
	/// <param name="revert">true면 비최적화 버전으로의 리버트 컨버팅을 의미</param>
	public static bool CheckMenuEnable(bool revert)
	{
		if (Selection.activeObject == null)
			return false;

		string path = AssetDatabase.GetAssetPath(Selection.activeObject.GetInstanceID());
		if (!path.EndsWith("FBX"))
			return false;

		ModelImporter importer = AssetImporter.GetAtPath(path) as ModelImporter;
		return revert ? importer.optimizeGameObjects : !importer.optimizeGameObjects;
	}

	/// <summary>
	/// 스키닝 최적화 컨버팅 대상 모델파일을 찾고 작업 진행 메시지 박스를 띄운다.
	/// </summary>
	/// <param name="revert">true면 비최적화 버전으로의 리버트 컨버팅을 의미</param>
	public static void FindAssociatedPrefabsAndConfirmToGo(bool revert)
	{
		//UnityEngine.Object[] modelAssets = Selection.objects;
		EditorUtility.DisplayProgressBar("컨버팅", "모델 검색중..", 0);

		string fbxAssetPath = AssetDatabase.GetAssetPath(Selection.activeInstanceID);

		string path = Application.dataPath + "/MyResources/Models/Character";
		string[] filePaths = Directory.GetFiles(path, "*.prefab", SearchOption.AllDirectories);
		List<string> relatedModelPaths = new List<string>();
		foreach (string filePath in filePaths)
		{
			if (filePath.Contains("_Cast")) // 필요없는 파일은 일찌감치 거른다.
				continue;
			string assetPath = FrUtil.GetAssetPathFromFullPath(filePath);
			GameObject go = AssetDatabase.LoadAssetAtPath(assetPath, typeof(GameObject)) as GameObject;
			CharacterModel charModel;
			if (go != null && (charModel = go.GetComponent<CharacterModel>()) != null)
			{
				Animator animator = charModel.GetComponent<Animator>();

				if (animator != null && animator.avatar != null)
				{
					if (fbxAssetPath == AssetDatabase.GetAssetPath(animator.avatar.GetInstanceID()))
						relatedModelPaths.Add(assetPath);
				}
			}
		}

		EditorUtility.ClearProgressBar();

		if (relatedModelPaths.Count == 0)
		{
			if (!revert)
			{
				FrEditorUtil.MsgBox("오류: 관련된 모델 프리팹이 없어, 자동으로 'Exposed Transform'을 결정할 수 없습니다");
				return;
			}
			else
			{
				FrEditorUtil.MsgBox("오류: 관련된 모델 프리팹이 없어, 작업을 진행할 수 없습니다");
				return;
			}
		}
		
		StringBuilder sb = new StringBuilder();
		if (!revert)
			sb.Append("FBX파일 및 다음 모델 파일들을 최적화버전으로 변환합니다. 계속하시겠습니까?\n");
		else
			sb.Append("FBX파일 및 다음 모델 파일들을 비최적화버전으로 변환합니다. 계속하시겠습니까?\n");
		relatedModelPaths.ForEach(i => sb.Append("\n" + i/*.Substring(i.IndexOf("MyResources"))*/));

		if (!FrEditorUtil.ConfirmMsgBox(sb.ToString()))
			return;

		Job[] jobs = new Job[relatedModelPaths.Count];
		for (int i = 0; i < jobs.Length; i++)
		{
			jobs[i] = new Job();
			jobs[i].assetPath = relatedModelPaths[i];
		}
		_ChangeToSkinningOptimizedModel(fbxAssetPath, jobs, revert);

		for (int i = 0; i < jobs.Length; i++)
		{
			if (jobs[i] != null)
			{
				if (jobs[i].oldModelGo != null)
					GameObject.DestroyImmediate(jobs[i].oldModelGo);
				if (jobs[i].newModelGo != null)
					GameObject.DestroyImmediate(jobs[i].newModelGo);
			}
		}
	}

	class Job
	{
		public string assetPath;
		public GameObject oldPrefab;
		public GameObject oldModelGo;
		public Animator oldAnimator;
		public GameObject newModelGo;

		// 위치를 shift시키기 위해 루트에 피봇을 심은 모델도 있다.
		public string pivotName = string.Empty;
		public Transform oldPivot = null;

		// oldModel상에서 expose시킬 transform들
		public List<Transform> oldExposedTransforms = new List<Transform>();
		// expose시킬 transform들의 씬 경로
		public List<string> exposedTransformPathes = new List<string>();
	}

	static void _ChangeToSkinningOptimizedModel(string fbxAssetPath, Job[] jobs, bool revert)
	{
		ModelImporter importer = AssetImporter.GetAtPath(fbxAssetPath) as ModelImporter;
		UnityEngine.Object fbxObj = AssetDatabase.LoadAssetAtPath(fbxAssetPath, typeof(UnityEngine.Object));

		// fbx내에 있는 표준 본 목록
		string[] standardBones = importer.transformPaths;
		string[] standardBoneShortNames = new string[standardBones.Length];
		for (int i = 0; i < standardBones.Length; i++)
		{
			int lastSlash = standardBones[i].LastIndexOf('/');
			string lastName = lastSlash == -1 ? standardBones[i] : standardBones[i].Substring(lastSlash + 1);
			standardBoneShortNames[i] = lastName;
		}

		List<string> commonExposedTansformPathes = new List<string>();
		

		for (int iJob = 0; iJob < jobs.Length; iJob++)
		{
			Job job = jobs[iJob];
			GameObject oldPrefab = AssetDatabase.LoadAssetAtPath(job.assetPath, typeof(UnityEngine.Object)) as GameObject;
			job.oldPrefab = oldPrefab;
			GameObject oldModelGo = GameObject.Instantiate(oldPrefab);
			oldModelGo.name = oldPrefab.name + " (old)";
			job.oldModelGo = oldModelGo;
			
			CharacterModel oldCharModel = job.oldModelGo.GetComponent<CharacterModel>();

			Animator oldAnimator = job.oldModelGo.GetComponent<Animator>();
			if (oldAnimator == null || oldAnimator.avatar == null)
			{
				FrEditorUtil.MsgBox("Animator 컴포턴트가 없습니다. 또는 avatar가 연결되어 있지 않습니다.");
				return;
			}
			job.oldAnimator = oldAnimator;

			Transform[] allTransforms = oldModelGo.GetComponentsInChildren<Transform>(true);

			// 피봇이 있는지 확인하자 (모델에게 offset을 주기 위해 커스텀하게 추가한 Transform)
			// 이 경우엔 단 하나의 피봇 Transform만 Root밑에 존재해야 한다.
			Transform onlyOnePivot = null;
			for (int i = 0; i < allTransforms.Length; i++)
			{
				if (allTransforms[i].parent == oldModelGo.transform)
				{
					if (onlyOnePivot != null)
					{
						//FrEditorUtil.MsgBox("오류: OldModel의 Root밑에 피봇이외의 Transform이 존재합니다");
						// 이미 하나를 찾았는데 또 하나의 자식이 존재 => 피봇이 없는 걸로 판단.
						onlyOnePivot = null;
						break;
					}
					onlyOnePivot = allTransforms[i];
				}
			}
			if (onlyOnePivot != null)
			{
				job.oldPivot = onlyOnePivot;
				job.pivotName = onlyOnePivot.name;
			}
			
			//////////////////////////////////////////////////////////////////////////////////////////////////////////////////////////////
			// 개발자가 직접 추가한 비표준 본들을 모두 찾아 그 상위본을 수집하여 FBX에 exposedTransform으로 등록한 뒤, Instantiate시킨다.
			
			string[] transformPaths = new string[allTransforms.Length];
			for (int i = 0; i < allTransforms.Length; i++)
				transformPaths[i] = FrUtil.GetPathInScene(oldModelGo.gameObject, allTransforms[i].gameObject, false);

			//bool merge = false;
			//if (!reverse && importer.optimizeGameObjects)
			//{
			//	if (!FrEditorUtil.ConfirmMsgBox("경고: FBX의 'optimizeGameObjects'가 이미 켜져 있습니다. 계속하시겠습니까?\n\n(이 경우, exposedTransforms는 머지됩니다)"))
			//	{
			//		GameObject.DestroyImmediate(oldModelGo);
			//		return;
			//	}
			//	merge = true;
			//}
			//if (reverse && !importer.optimizeGameObjects)
			//{
			//	FrEditorUtil.MsgBox("변환불가: FBX의 'optimizeGameObjects'가 이미 꺼져 있습니다");
			//	GameObject.DestroyImmediate(oldModelGo);
			//	return;
			//}
			//Debug.Log("<color=white>--- List of Exposed Transforms: " + assetPath + "</color>");

			

			// 압축->비압축으로 변환시엔 importer의 exposeTransforms를 그대로 사용
			if (revert)
			{
				foreach (string transPath in importer.extraExposedTransformPaths)
				{
					int lastSlash = transPath.LastIndexOf('/');
					string lastName = lastSlash == -1 ? transPath : transPath.Substring(lastSlash + 1);
					if (job.oldPivot != null)
						lastName = job.pivotName + "/" + lastName;
					Transform t = oldModelGo.transform.Find(lastName);
					if (t == null)
					{
						FrEditorUtil.MsgBox("에러: exposedTransform인 '" + lastName + "'를 이전 모델에서 찾을 수 없습니다");
						return;
					}
					job.exposedTransformPathes.Add(transPath);
					//exposedTransformShortPathes.Add(lastName); // 압축된 모델은 exposedTransform들이 Root바로 밑에 놓여 있으므로 lastName만 취한다
					job.oldExposedTransforms.Add(t);

					commonExposedTansformPathes.Add(transPath);
				}
			}
			else // 비압축 -> 압축 변환시엔 모든 트랜트폼을 돌면서 비표준 본이 자식으로 붙어있는 표준본들을 찾아 exposedTransforms로 등록한다.
			{
				for (int i = 0; i < transformPaths.Length; i++)
				{
					string transformPath2 = transformPaths[i];

					// 피봇 본이면 Skip
					if (job.pivotName != "" && transformPath2 == job.pivotName)
						continue;

					// 만약 pivot이 있으면 standardBone문자열 비교를 위해 pivotName을 떼어버린다.
					if (job.pivotName != "" && transformPath2.StartsWith(job.pivotName))
						transformPath2 = transformPath2.Substring(job.pivotName.Length + 1);

					// 표준본이면 Skip
					if (standardBones.Find(s => s == transformPath2) != null)
					{
						// 단, 표준본중에서 FXBone으로 등록이 된 본은 expose목록에 추가.
						int fxBoneIdx = oldCharModel._fxBones.IndexOf(allTransforms[i]);
						if (fxBoneIdx != -1)
						{
							string bonePath = FrUtil.GetPathInScene(oldModelGo.gameObject, allTransforms[i].gameObject, false);
							if (job.pivotName != "" && bonePath.StartsWith(job.pivotName))
								bonePath = bonePath.Substring(job.pivotName.Length + 1);

							if (job.exposedTransformPathes.IndexOf(bonePath) == -1)
							{
								Debug.Log("<color=white>" + bonePath + "</color>");
								job.oldExposedTransforms.Add(allTransforms[i]);
								job.exposedTransformPathes.Add(bonePath);
							}
							if (commonExposedTansformPathes.IndexOf(bonePath) == -1)
							{
								commonExposedTansformPathes.Add(bonePath);
							}
						}
					
						continue;
					}

					// 비표준 본이면 표준 상위본을 찾는다.
					Transform parentT = allTransforms[i].parent;
					while (true)
					{
						if (parentT == oldModelGo.transform) // 상위본이 Root면 Skip
						{
							parentT = null;
							break;
						}
						
						string pathInScene = FrUtil.GetPathInScene(oldModelGo.gameObject, parentT.gameObject, false);
						if (job.pivotName != "")
						{
							if (pathInScene == job.pivotName)
							{
								parentT = null; // 상위본이 Pivot본이면 Skip
								break;
							}
							pathInScene = pathInScene.Substring(job.pivotName.Length + 1);
						}
						if (standardBones.IndexOf(pathInScene) != -1)
							break;
						parentT = parentT.parent;
					}

					// 표준본을 찾았으면 parentT를 exposedBone으로 등록한다.
					if (parentT != null)
					{
						string bonePath = FrUtil.GetPathInScene(oldModelGo.gameObject, parentT.gameObject, false);
						if (job.pivotName != "" && bonePath.StartsWith(job.pivotName))
							bonePath = bonePath.Substring(job.pivotName.Length + 1);

						if (job.exposedTransformPathes.IndexOf(bonePath) == -1)
						{
							Debug.Log("<color=white>" + bonePath + "</color>");
							job.oldExposedTransforms.Add(parentT);
							job.exposedTransformPathes.Add(bonePath);
						}
						if (commonExposedTansformPathes.IndexOf(bonePath) == -1)
						{
							commonExposedTansformPathes.Add(bonePath);
						}
					}
				}
			}
			Debug.Log("<color=white>--- End Of List ---</color>");
		}

		importer.optimizeGameObjects = !revert;
		if (revert)
			importer.extraExposedTransformPaths = new string[0];
		else
			importer.extraExposedTransformPaths = commonExposedTansformPathes.ToArray();
		
		AssetDatabase.ImportAsset(fbxAssetPath); // FBX갱신

		//// FBX에 exposedTransform들을 등록했으니 newModelGo를 인스턴스화시키고 oldModelGo로부터의 복제작업을 준비한다.

		for (int iJob = 0; iJob < jobs.Length; iJob++)
		{
			Job job = jobs[iJob];

			GameObject newModelGo = GameObject.Instantiate(fbxObj) as GameObject;
			newModelGo.name = job.oldPrefab.name + " (new)";
			job.newModelGo = newModelGo;

			Animator newAnimator = newModelGo.GetComponent<Animator>();
			newAnimator.cullingMode = AnimatorCullingMode.AlwaysAnimate;
			newAnimator.runtimeAnimatorController = job.oldAnimator.runtimeAnimatorController;

			//// 기존 model의 비표준 본들(커스텀하게 추가했었던)을 새 모델 밑으로 복사한다.

			// 편의상 루트를 추가해둔다.
			List<Transform> oldExposedTransformsWithRoot = new List<Transform>(job.oldExposedTransforms);
			oldExposedTransformsWithRoot.Insert(0, job.oldModelGo.transform);
			List<string> exposedTransformPathesWithRoot = new List<string>(job.exposedTransformPathes);
			exposedTransformPathesWithRoot.Insert(0, string.Empty);

			// 피봇이 있다면 피봇을 생성해둔다.
			Transform newPivot = null;
			if (job.oldPivot != null)
			{
				GameObject newPivotGo = new GameObject(job.pivotName);
				newPivot = newPivotGo.transform;
				newPivot.parent = newModelGo.transform;
				
				// child들을 피봇 밑으로 이동
				Transform[] firstChilds = newModelGo.transform.GetComponentsInChildren<Transform>(true).FindAll(t => t.parent == newModelGo.transform);
				foreach (Transform child in firstChilds)
					child.parent = newPivot;
				FrUtil.CopyTransform(newPivotGo.transform, job.oldPivot);
			}

			// exposedTransforms만 돌면서 복제작업을 한다. 모든 비표준 본들은 루트 또는 exposedTransform 밑에 있기 때문.
			for (int i = 0; i < oldExposedTransformsWithRoot.Count; i++)
			{
				Transform oldExposedT = oldExposedTransformsWithRoot[i];

				// exposedTransform의 모든 자식들을 돌면서
				foreach (Transform child in oldExposedT)
				{
					string pathInScene = FrUtil.GetPathInScene(job.oldModelGo.gameObject, child.gameObject, false);
					if (pathInScene == job.pivotName)
						continue;
					string pathInScene2 = job.pivotName != "" ? pathInScene.Substring(job.pivotName.Length + 1) : pathInScene; // standardBones와 문자열비교위해 pivotName을 떼어버린다.
					// 자식이 표준본이면 Skip
					if (!revert && standardBones.IndexOf(pathInScene2) != -1)
						continue;
					if (revert && standardBoneShortNames.IndexOf(child.name) != -1)
						continue;

					// 메시 오브젝트면 Skip(newModel에 이미 있다)
					if (child.GetComponent<SkinnedMeshRenderer>() != null || child.GetComponent<MeshRenderer>() != null)
						continue;

					//// 이 'child'는 비표준 본이며 newModel밑의 어딘가로 복제되어야 한다.

					GameObject newChildGo = GameObject.Instantiate(child.gameObject);

					// newModel상의 어느 parent 밑으로 복제될 것인가
					Transform newParent = null;
					if (!revert)
					{
						if(oldExposedT == job.oldModelGo.transform)
							newParent = newModelGo.transform;
						else if(oldExposedT == job.oldPivot)
							newParent = newPivot;
						else if(newPivot != null)
							newParent = newModelGo.transform.Find(job.pivotName + "/" + child.parent.name);
						else
							newParent = newModelGo.transform.Find(child.parent.name);
					}
					if (revert)
					{
						if (oldExposedT == job.oldModelGo.transform) // root밑의 오브젝트는 root밑으로
							newParent = newModelGo.transform;
						else if (oldExposedT == job.oldPivot)
							newParent = newPivot;
						else
						{	// 그외 오브젝트는 exposedTransformPath 밑으로
							string exposedTransformPath = exposedTransformPathesWithRoot[i];
							if (newPivot != null)
								exposedTransformPath = job.pivotName + "/" + exposedTransformPath;
							newParent = newModelGo.transform.Find(exposedTransformPath);
							if (newParent == null)
							{
								// fbx가 리뉴얼 되면서 기존 'extraExposedTransformPaths'에 등록됐었던 경로(meta파일에서 확인 가능함)와 다르게 본이 위치하는 경우임
								// 이런 경우 직접 해당 본을 찾아본다.
								newParent = newModelGo.transform.GetComponentsInChildren<Transform>().Find(t => t.name == child.parent.name);
							}
						}
					}

					if (newParent == null)
					{
						FrEditorUtil.MsgBox("에러: 새 모델 오브젝트에서 [" + child.parent.name + "] 에 해당하는 Transform을 찾을 수 없습니다");
						return;
					}
					newChildGo.transform.parent = newParent;
					FrUtil.CopyTransform(newChildGo.transform, child.transform);
					newChildGo.name = child.name;
				}
			}

			// 새 모델은 material이 지정되어 있지 않으므로 직접지정
			Renderer oldRenderer = job.oldModelGo.GetComponentInChildren<SkinnedMeshRenderer>();
			if (oldRenderer == null)
				oldRenderer = job.oldModelGo.GetComponentInChildren<MeshRenderer>();
			if (oldRenderer != null)
			{
				List<Renderer> newRenderers = new List<Renderer>(newModelGo.GetComponentsInChildren<SkinnedMeshRenderer>(true));
				newRenderers.AddRange(newModelGo.GetComponentsInChildren<MeshRenderer>(true));
				foreach (Renderer r in newRenderers)
				{
					r.sharedMaterials = oldRenderer.sharedMaterials;
					//r.sharedMaterials = new Material[oldRenderer.sharedMaterials.Length];
					//for (int i = 0; i < r.sharedMaterials.Length; i++)
					//	r.sharedMaterials[i] = oldRenderer.sharedMaterials[i];
				}
			}

			// Transform일치시킨다
			FrUtil.CopyTransform(newModelGo.transform, job.oldModelGo.transform);

			// CharacterModel컴포넌트 복제
			UnityEditorInternal.ComponentUtility.CopyComponent(job.oldModelGo.GetComponent<CharacterModel>());
			UnityEditorInternal.ComponentUtility.PasteComponentAsNew(newModelGo);

			CharacterModel oldCharModel = job.oldModelGo.GetComponent<CharacterModel>();
			CharacterModel newCharModel = newModelGo.GetComponent<CharacterModel>();

			
			oldCharModel.CloneTo(newCharModel);
			
			// Capsule Collider 컴포넌트 복제
			UnityEditorInternal.ComponentUtility.CopyComponent(job.oldModelGo.GetComponent<CapsuleCollider>());
			UnityEditorInternal.ComponentUtility.PasteComponentAsNew(newModelGo);

			FrUtil.ChangeGameObjectLayersRecursively(newModelGo.transform, Layers.Characters);

			// NewModel로 기존 프리팹 대체
			PrefabUtility.ReplacePrefab(newModelGo, job.oldPrefab, ReplacePrefabOptions.ConnectToPrefab);

			// 씬 오브젝트 삭제
			GameObject.DestroyImmediate(job.oldModelGo);
			GameObject.DestroyImmediate(newModelGo);
			job.oldModelGo = null;
			job.newModelGo = null;
		}

		FrEditorUtil.MsgBox("완료했습니다");
		//// 새 프리팹 핑 강조
		//GameObject newPrefab = AssetDatabase.LoadAssetAtPath(assetPath, typeof(UnityEngine.Object)) as GameObject;
		//Selection.objects = new UnityEngine.Object[] { newPrefab };
		//EditorGUIUtility.PingObject(newPrefab);
	}

}
#endif