using UnityEngine;
using UnityEditor;

[CustomEditor(typeof(UIRockerButton), true)]
public class UIRockerButtonInspector : Editor
{
	public override void OnInspectorGUI()
	{
		GUILayout.Space(6f);
		NGUIEditorTools.SetLabelWidth(110f);
		base.OnInspectorGUI();

		UIRockerButton myTarget = target as UIRockerButton;

		GUI.changed = false;

		//TweenScale newVal = EditorGUILayout.ObjectField("Shared Tween Scale", myTarget._sharedTweenScale, typeof(TweenScale), true) as TweenScale;
		//Transform newVal2 = EditorGUILayout.ObjectField("Tween Target", myTarget._tweenTarget, typeof(Transform), true) as Transform;
		//bool newVal3 = EditorGUILayout.Toggle("Notify On Finish", myTarget._notifyOnFinished);

		//if (GUI.changed)
		//{
		//	myTarget._sharedTweenScale = newVal;
		//	myTarget._tweenTarget = newVal2;
		//	myTarget._notifyOnFinished = newVal3;
		//	FrUtil.SetDirty(myTarget);
		//}

		NGUIEditorTools.SetLabelWidth(80f);
		NGUIEditorTools.DrawEvents("On Click", myTarget, myTarget.onClick);
		//NGUIEditorTools.DrawEvents("On Finished", myTarget, myTarget.onFinished);
	}
}
