using UnityEngine;
using System.Collections;
using UnityEditor;

[CustomEditor(typeof(SceneData), true)]
public class SceneDataInspector : Editor
{

	public override void OnInspectorGUI()
	{
		/*** [HideInInspector]와 함께 사용시 List확장버튼이 그려지지 않는다
		serializedObject.Update();

		FrEditorUtil.DrawListProperty(serializedObject, "_particleSystems");
		
		serializedObject.ApplyModifiedProperties();
		***/

		SceneData sceneData = target as SceneData;

		if (NGUIEditorTools.DrawHeader("Particle Systems", true))
		{
			GUILayout.BeginHorizontal();
			{
				GUILayout.FlexibleSpace();
				if (GUILayout.Button("모두 찾기", GUILayout.Width(200)))
					sceneData._particleSystems = GameObject.FindObjectsByType<ParticleSystem>(UnityEngine.FindObjectsSortMode.InstanceID);
			}
			GUILayout.EndHorizontal();

			sceneData._particleSystems = FrEditorUtil.DrawListField(null, sceneData._particleSystems);
			if (GUI.changed)
				FrUtil.SetDirty(target);
		}
		GUILayout.Space(10);

		DrawDefaultInspector();
	}
}
