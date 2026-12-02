using UnityEngine;
using UnityEditor;

[CustomEditor(typeof(UITweenScaleOnPopup), true)]
public class UITweenScaleOnPopupInspector : Editor
{
	public override void OnInspectorGUI()
	{
		GUILayout.Space(6f);
		NGUIEditorTools.SetLabelWidth(110f);
		//base.OnInspectorGUI();

		UITweenScaleOnPopup myTarget = target as UITweenScaleOnPopup;

		GUI.changed = false;

		TweenScale newVal = EditorGUILayout.ObjectField("Shared Tween Scale", myTarget._sharedTweenScale, typeof(TweenScale), true) as TweenScale;
		if (newVal == null)
		{
			if (GUILayout.Button("Click to Use the common tween prefab"))
			{
				GameObject go = Resources.Load("GUI/Shared/ScaleTweenForPopup", typeof(GameObject)) as GameObject;
				newVal = go.GetComponent<TweenScale>();
			}
		}
		Transform newVal2 = EditorGUILayout.ObjectField("Tween Target", myTarget._tweenTarget, typeof(Transform), true) as Transform;

		if (GUI.changed)
		{
			myTarget._sharedTweenScale = newVal;
			myTarget._tweenTarget = newVal2;

			FrUtil.SetDirty(myTarget);
		}

		NGUIEditorTools.SetLabelWidth(80f);
		NGUIEditorTools.DrawEvents("On Finished", myTarget, myTarget.onFinished);
	}
}
