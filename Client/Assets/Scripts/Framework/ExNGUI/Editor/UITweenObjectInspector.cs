using UnityEngine;
using UnityEditor;
using System.Collections;
using System.Collections.Generic;

[CustomEditor(typeof(UITweenObject), true)]
public class UITweenObjectInspector : Editor
{

	UITweenObject _target;

	public override void OnInspectorGUI()
	{
		_target = target as UITweenObject;

		if (NGUIEditorTools.DrawHeader("TweenObject"))
		{
			NGUIEditorTools.BeginContents();
			bool changed;
			_target._tweeners = FrEditorUtil.DrawListField(null, _target._tweeners, out changed, 300);

			if (GUILayout.Button("Find All Tweeners", GUILayout.Width(200)))
			{
				UITweener[] childTweeners = _target.GetComponentsInChildren<UITweener>(true);
				List<UITweener> externalTweeners = new List<UITweener>();

				if (_target._tweeners != null)
				{
					foreach (UITweener t in _target._tweeners)
						if (t != null && childTweeners.IndexOf(t) == -1)
							externalTweeners.Add(t);
				}

				_target._tweeners = new UITweener[childTweeners.Length + externalTweeners.Count];
				for (int i = 0; i < childTweeners.Length; i++)
					_target._tweeners[i] = childTweeners[i];
				for (int i = 0; i < externalTweeners.Count; i++)
					_target._tweeners[childTweeners.Length + i] = externalTweeners[i];
			}

			NGUIEditorTools.EndContents();
		}

		
		if (GUI.changed)
			FrUtil.SetDirty(_target);

		base.OnInspectorGUI();
	}
}
