using UnityEditor;
using UnityEngine;
using System.Collections;

[CustomEditor(typeof(SetRenderQueue))]
public class SetRenderQueueInspector : Editor
{
	SetRenderQueue _target;
	public override void OnInspectorGUI()
	{
		_target = target as SetRenderQueue;

		int newRenderQueue = _target.renderQueue;

		GuiLayer layerType = GuiUtil.FindGuiLayerByRenderQueueNo(_target.renderQueue, false);

		// Layer선택 콤보
		GuiLayer newLayerType = (GuiLayer)EditorGUILayout.EnumPopup("GuiLayer", layerType);
		if (newLayerType != layerType)
		{
			newRenderQueue = (int)newLayerType + ClientViewDefine.BaseRenderQueue;
		}

		// Layer Range표시
		int rangeFrom = (int)newLayerType + ClientViewDefine.BaseRenderQueue;
		int rangeTo = (int)GuiUtil.GetNextGuiLayerValue(newLayerType) + ClientViewDefine.BaseRenderQueue -1;
		EditorGUILayout.LabelField("RenderQueue Range: " + rangeFrom + " ~ " + rangeTo);

		// RenderQueue번호 입력
		newRenderQueue = EditorGUILayout.IntField("RenderQueue", newRenderQueue);
		if (newRenderQueue != _target.renderQueue)
		{
			_target.renderQueue = newRenderQueue;
			FrUtil.SetDirty(_target);
		}
	}
}
