using UnityEngine;
using UnityEditor;

[CustomEditor(typeof(UITweenMoveAndScaleOnPopup), true)]
public class UITweenMoveAndScaleOnPopupInspector : Editor
{
	public override void OnInspectorGUI()
	{
		GUILayout.Space(6f);
		NGUIEditorTools.SetLabelWidth(110f);
		//base.OnInspectorGUI();

		UITweenMoveAndScaleOnPopup myTarget = target as UITweenMoveAndScaleOnPopup;

		GUI.changed = false;

		TweenTransform newValTransfrom = EditorGUILayout.ObjectField("Shared Tween Transfrom", myTarget._sharedTweenTransfrom, typeof(TweenTransform), true) as TweenTransform;
		Transform newValTransfrom2 = EditorGUILayout.ObjectField("Transfrom Tween Target", myTarget._tweenTransfromTarget, typeof(Transform), true) as Transform;

		TweenScale newValScale = EditorGUILayout.ObjectField("Shared Tween Scale", myTarget._sharedTweenScale, typeof(TweenScale), true) as TweenScale;
		Transform newValScale2 = EditorGUILayout.ObjectField("Scale Tween Target", myTarget._tweenScaleTarget, typeof(Transform), true) as Transform;

		if (GUI.changed)
		{
			myTarget._sharedTweenTransfrom = newValTransfrom;
			myTarget._tweenTransfromTarget = newValTransfrom2;

			myTarget._sharedTweenScale = newValScale;
			myTarget._tweenScaleTarget = newValScale2;

			FrUtil.SetDirty(myTarget);
		}

		NGUIEditorTools.SetLabelWidth(80f);
		NGUIEditorTools.DrawEvents("On Finished", myTarget, myTarget.onFinished);
	}
}
