using UnityEngine;
using UnityEditor;
using System.Collections;

[CustomEditor(typeof(SceneConfig))]
public class SceneConfigInspector : Editor
{
	SceneConfig config;
	public override void OnInspectorGUI()
	{
		//base.OnInspectorGUI();

		config = target as SceneConfig;

		SceneId newSceneId = (SceneId)EditorGUILayout.EnumPopup("Scene ID", config._sceneId);
		if (newSceneId != config._sceneId)
		{
			config._sceneId = newSceneId;
			SceneData oldData = config.GetComponent<SceneData>();
			if (oldData != null)
			{
				FrEditorUtil.Defer(0.01f, delegate()
				{
					Object.DestroyImmediate(oldData);
				});
			}
			switch (newSceneId)
			{
                //case SceneId.HomeScene:
                //	config.gameObject.AddComponent<HomeSceneData>();
                //	break;
                //case SceneId.BattleScene:
                //	config.gameObject.AddComponent<BattleSceneData>();
                //	break;
                //case SceneId.WorldScene:
                //	config.gameObject.AddComponent<WorldSceneData>();
                //	break;
                //case SceneId.GuildwarScene:
                //	config.gameObject.AddComponent<GuildwarSceneData>();
                //	break;
                default:
                    break;
			}
		}
		config._mainUi = (UiId)EditorGUILayout.EnumPopup("Main UI", config._mainUi);

		if (GUI.changed)
		{
			FrUtil.SetDirty(config);
		}

		//if (NGUIEditorTools.DrawHeader("Default Camera Pose"))
		//{
		//	NGUIEditorTools.BeginContents();
		//	GUILayout.BeginHorizontal();

		//	if (GUILayout.Button("From Camera"))
		//		DefaultCameraPose_CopyFromCamera();
		//	if (GUILayout.Button("To Camera"))
		//		DefaultCameraPose_CopyToCamera();
		//	GUILayout.EndHorizontal();
		//	GUI.changed = false;
		//	Vector3 newPos = EditorGUILayout.Vector3Field("P", config._defaultCameraPose.position);
		//	Vector3 newRot = EditorGUILayout.Vector3Field("R", config._defaultCameraPose.rotation);
		//	float newNear = EditorGUILayout.FloatField("Near", config._defaultCameraPose.nearClip);
		//	float newFar = EditorGUILayout.FloatField("Far", config._defaultCameraPose.farClip);
		//	float newFOV = EditorGUILayout.FloatField("Fov", config._defaultCameraPose.fov);
		//	if (GUI.changed)
		//	{
		//		config._defaultCameraPose.position = newPos;
		//		config._defaultCameraPose.rotation = newRot;
		//		config._defaultCameraPose.nearClip = newNear;
		//		config._defaultCameraPose.nearClip = newFar;
		//		config._defaultCameraPose.fov = newFOV;
		//		FrUtil.SetDirty(target);
		//	}
		//	NGUIEditorTools.EndContents();
		//}
	}

	//void DefaultCameraPose_CopyFromCamera()
	//{
	//	if (Camera.main != null)
	//	{
	//		CameraPose pose;
	//		pose.position = Camera.main.transform.position;
	//		pose.rotation = Camera.main.transform.localRotation.eulerAngles;
	//		pose.nearClip = Camera.main.nearClipPlane;
	//		pose.farClip = Camera.main.farClipPlane;
	//		pose.fov = Camera.main.fieldOfView;
	//		config._defaultCameraPose = pose;
	//	}
	//}
	//void DefaultCameraPose_CopyToCamera()
	//{
	//	CameraPose pose = config._defaultCameraPose;

	//	if (Camera.main != null && pose.nearClip > 0 && pose.farClip>0 && pose.fov > 0)
	//	{
	//		Camera.main.transform.position = pose.position;
	//		Camera.main.transform.localRotation = Quaternion.Euler(pose.rotation);
	//		Camera.main.nearClipPlane = pose.nearClip;
	//		Camera.main.farClipPlane = pose.farClip;
	//		Camera.main.fieldOfView = pose.fov;
	//	}
	//}

}
