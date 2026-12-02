using UnityEngine;
using UnityEditor;
using System.Collections.Generic;

[CustomEditor(typeof(RendererMaterial), true)]

public class RendererMaterialInspector : Editor {

	RendererMaterial _instMtrl;
	public override void OnInspectorGUI()
	{
		_instMtrl = target as RendererMaterial;

		GUI.changed = false;

		base.OnInspectorGUI();

		if (GUI.changed)
		{
			_instMtrl.Apply();	
		}
		//serializedObject.Update();

		//_instMtrl = target as InstantMaterial;

		//NGUIEditorTools.DrawProperty("Texture", serializedObject, "_texture");
		//NGUIEditorTools.DrawProperty("Shader", serializedObject, "_shader");
		//NGUIEditorTools.DrawProperty("Renderers", serializedObject, "_renderers");

		//serializedObject.ApplyModifiedProperties();

	}
}
