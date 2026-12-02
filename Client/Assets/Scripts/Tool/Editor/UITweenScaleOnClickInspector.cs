using UnityEngine;
using UnityEditor;

[CustomEditor(typeof(UITweenScaleOnClick), true)]
public class UITweenScaleOnClickInspector : Editor
{
	public override void OnInspectorGUI()
	{
		GUILayout.Space(6f);
		NGUIEditorTools.SetLabelWidth(110f);
		//base.OnInspectorGUI();

		UITweenScaleOnClick myTarget = target as UITweenScaleOnClick;

		GUI.changed = false;

		TweenScale newVal = EditorGUILayout.ObjectField("Shared Tween Scale", myTarget._sharedTweenScale, typeof(TweenScale), true) as TweenScale;
		if (newVal == null)
		{
			if (GUILayout.Button("Click to Use the common tween prefab"))
			{
				GameObject go = Resources.Load("GUI/Shared/ScaleTweenForButton", typeof(GameObject)) as GameObject;
				newVal = go.GetComponent<TweenScale>();
			}
		}
		Transform newVal2 = EditorGUILayout.ObjectField(new GUIContent("Tween Target", "지정되지 않으면 현재 GameObject를 대상으로 간주한다"), myTarget._tweenTarget, typeof(Transform), true) as Transform;
		bool newVal3 = EditorGUILayout.Toggle(new GUIContent("Notify After Finished", "true면 tween 종료후 click 콜백을 호출한다"), myTarget._notifyAfterFinished);

		if (GUI.changed)
		{
			myTarget._sharedTweenScale = newVal;
			myTarget._tweenTarget = newVal2;
			myTarget._notifyAfterFinished = newVal3;
			FrUtil.SetDirty(myTarget);
		}

		NGUIEditorTools.SetLabelWidth(80f);
		NGUIEditorTools.DrawEvents("On Click", myTarget, myTarget.onClick);
		//NGUIEditorTools.DrawEvents("On Finished", myTarget, myTarget.onFinished);
	}
}
