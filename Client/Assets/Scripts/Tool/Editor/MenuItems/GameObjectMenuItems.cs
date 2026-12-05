#pragma warning disable 0618 // obsolete feature
using UnityEngine;
using System.Collections;
using UnityEditor;
using System.Collections.Generic;
using System.IO;
using System.Text;
using System;

public class GameObjectMenuItems {

	class FindMissingScriptsCtx
	{
		public int go_count;
		public int components_count;
		public int missing_count;
	}
	[MenuItem("GameObject/[FR] Find../Find Missing Scripts", false, 20)]
	static void FindMissingScripts()
	{
		GameObject[] go = Selection.gameObjects;
		FindMissingScriptsCtx ctx = new FindMissingScriptsCtx();
		foreach (GameObject g in go)
		{
			FindInGO(g, ctx);
		}
		Debug.Log(string.Format("Searched {0} GameObjects, {1} components, found {2} missing", ctx.go_count, ctx.components_count, ctx.missing_count));
	}
    
	private static void FindInGO(GameObject g, FindMissingScriptsCtx ctx)
	{
		ctx.go_count++;
		Component[] components = g.GetComponents<Component>();
		for (int i = 0; i < components.Length; i++)
		{
			ctx.components_count++;
			if (components[i] == null)
			{
				ctx.missing_count++;
				string s = g.name;
				Transform t = g.transform;
				while (t.parent != null)
				{
					s = t.parent.name + "/" + s;
					t = t.parent;
				}
				Debug.Log(s + " has an empty script attached in position: " + i, g);
			}
		}
		// Now recurse through each child GO (if there are any):
		foreach (Transform childT in g.transform)
		{
			//Debug.Log("Searching " + childT.name  + " " );
			FindInGO(childT.gameObject, ctx);
		}
	}

	[MenuItem("GameObject/Create Other/Create MainFrame")]
	static public void CreateMainFrame()
	{
		bool skillTestSceneMode = false;

		SceneConfig sceneConfig = GameObject.FindFirstObjectByType(typeof(SceneConfig)) as SceneConfig;
		if (sceneConfig != null && sceneConfig._sceneId == SceneId.SkillTestScene)
			skillTestSceneMode = true;

		if (!MainframeUtil.CreateMainFrameTree(skillTestSceneMode))
		{
			FrEditorUtil.MsgBox("생성할 수 없습니다. MainFrame 또는 UIRoot이 이미 존재합니다");
			return;
		}
		//// Create WorldSpaceUiDrawer (스킬 테스트씬)
		//SceneConfig sceneConfig = GameObject.FindFirstObjectByType(typeof(SceneConfig)) as SceneConfig;
		//if(sceneConfig != null && sceneConfig._sceneId == SceneId.SkillTestScene)
		//{
		//	GameObject wsUiDrawer = new GameObject("WorldSpaceUiDrawer.");
		//	wsUiDrawer.transform.parent = UIRoot.list[0].transform;
		//	FrUtil.ResetLocalTransform(wsUiDrawer);

		//	UIPanel panel = wsUiDrawer.AddComponent<UIPanel>();
		//	panel.renderQueue = UIPanel.RenderQueue.StartAt;
		//	panel.startingRenderQueue = (int)GuiLayer.WorldBattleNameplate;
		//	panel.depth = (int)GuiLayer.WorldBattleNameplate;

		//	WorldSpaceUIDrawManager wsUiDrawMgr = wsUiDrawer.AddComponent<WorldSpaceUIDrawManager>();
		//	wsUiDrawMgr._nameplatePrefab = (AssetDatabase.LoadAssetAtPath("Assets/MyResources/GUI/Battle/NameplateUi.prefab", typeof(GameObject)) as GameObject).GetComponent<NameplateUiCtrl>();
		//	wsUiDrawMgr._nameplatePrefab2 = (AssetDatabase.LoadAssetAtPath("Assets/MyResources/GUI/Battle/NameplateUi2.prefab", typeof(GameObject)) as GameObject).GetComponent<NameplateUiCtrl>();
		//	wsUiDrawer.SetActive(false);
		//}

	}
	[MenuItem("GameObject/Create Other/Create UI3DRoot")]
	static public void CreateUI3DRoot()
	{
		if (!UI3DRootUtil.CreateUI3DTree())
		{
			FrEditorUtil.MsgBox("생성할 수 없습니다. UI3DRoot가 이미 존재합니다");
		}
	}


	[MenuItem("GameObject/Create Other/Add Component/ShaderChange")]
	public static void AddComponentWidgetShaderChange()
	{
		if (Selection.activeGameObject)
		{
			if (!Selection.activeGameObject.GetComponent<UIWidget>())
			{
				SfxEditorUtil.MsgBox("Target must be 'UIWidget'");
				return;
			}
			Selection.activeGameObject.AddComponent<SfxShaderChange>();
		}
	}
	[MenuItem("GameObject/Create Other/Add Component/ParticleExtension")]
	public static void AddComponentParticleExtension()
	{
		if (Selection.activeGameObject)
			Selection.activeGameObject.AddComponent<SfxParticleExtension>();
	}

	[MenuItem("GameObject/Create Other/Add Component/Particle Node")]
	public static void AddComponentParticleNode()
	{
		if (Selection.activeGameObject)
		{
			PrefabType type = PrefabUtility.GetPrefabType(Selection.activeGameObject);
			if (type == PrefabType.PrefabInstance)
			{
				SfxEditorUtil.MsgBox("Break Prefab instance first!");
				return;
			}
			Selection.activeGameObject.AddComponent<SfxParticleNode>();
		}
	}

	[MenuItem("GameObject/Create Other/[ResolutionAnchor] TopAnchor")]
	public static void CreateResolutionAnchor_TopAnchor()
	{
		if (Selection.activeGameObject)
		{
			ResolutionAnchor anchor = NGUITools.AddChild<ResolutionAnchor>(Selection.activeGameObject);
			anchor.gameObject.name = "TopAnchor";
			anchor._alignFlags = ResolutionAnchor.AlignFlags.PosTop;
			anchor.UpdateAnchor();
		}
	}

	[MenuItem("GameObject/Create Other/[ResolutionAnchor] BottomAnchor")]
	public static void CreateResolutionAnchor_BottomAnchor()
	{
		if (Selection.activeGameObject)
		{
			ResolutionAnchor anchor = NGUITools.AddChild<ResolutionAnchor>(Selection.activeGameObject);
			anchor.gameObject.name = "BottomAnchor";
			anchor._alignFlags = ResolutionAnchor.AlignFlags.PosBottom;
			anchor.UpdateAnchor();
		}
	}

	[MenuItem("GameObject/Create Other/[ResolutionAnchor] FullScreenWidget")]
	public static void CreateResolutionAnchor_FullScreenAnchor()
	{
		if (Selection.activeGameObject)
		{
			ResolutionAnchor anchor = NGUITools.AddChild<ResolutionAnchor>(Selection.activeGameObject);
			anchor.gameObject.name = "FullScreenWidget";
			UIWidget widget = anchor.gameObject.AddComponent<UIWidget>();
			widget.width = 1280;
			widget.height = 720;
			anchor._alignFlags = ResolutionAnchor.AlignFlags.FullScreenWidget;
			anchor.UpdateAnchor();
		}
	}

	[MenuItem("GameObject/Create Other/Test")]
	public static void Test()
	{
		Debug.Log("this:" + Selection.activeGameObject.GetInstanceID().ToString());
		GameObject root = PrefabUtility.FindPrefabRoot(Selection.activeGameObject);
		Debug.Log("root:" + root.GetInstanceID().ToString());
	
	}

}
