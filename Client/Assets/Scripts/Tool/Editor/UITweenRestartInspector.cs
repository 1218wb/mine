using UnityEngine;
using UnityEditor;
using System.Collections;
using System.Collections.Generic;

[CustomEditor(typeof(UITweenRestart), true)]
public class UITweenRestartInspector : Editor
{

	UITweenRestart _target;

	public override void OnInspectorGUI()
	{
		EditorGUILayout.HelpBox("gameobject가 enable될 때마다 등록된 모든 UITweener들을 재실행시킨다.", MessageType.Info);

		_target = target as UITweenRestart;

		bool changed;
		_target._tweeners = FrEditorUtil.DrawListField(null, _target._tweeners, out changed);
		if (GUILayout.Button("Find All Tweeners", GUILayout.Width(200)))
		{
			UITweener[] childTweeners = _target.GetComponentsInChildren<UITweener>(true);
			List<UITweener> externalTweeners = new List<UITweener>();
			
			if(_target._tweeners != null)
			{
				foreach (UITweener t in _target._tweeners)
					if (t != null && childTweeners.IndexOf(t) == -1)
						externalTweeners.Add(t);
			}

			_target._tweeners = new UITweener[childTweeners.Length + externalTweeners.Count];
			for (int i = 0; i < childTweeners.Length; i++)
				_target._tweeners[i] = childTweeners[i];
			for (int i = 0; i < externalTweeners.Count; i++)
				_target._tweeners[childTweeners.Length+i] = externalTweeners[i];
		}
		if (GUI.changed)
			FrUtil.SetDirty(_target);
	}
}
