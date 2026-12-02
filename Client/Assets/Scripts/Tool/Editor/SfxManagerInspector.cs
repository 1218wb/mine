using UnityEngine;
using UnityEditor;
using System.Collections.Generic;
using System.Text;

[CustomEditor(typeof(SfxManager), false)]
public class SfxManagerInspector : Editor {

	SfxManager _mgr;
	public override void OnInspectorGUI()
	{
		_mgr = target as SfxManager;

		if (NGUIEditorTools.DrawHeader("SFX List"))
		{
			if (GUILayout.Button("Refresh", GUILayout.Width(80)))
			{
				Repaint();
			}
			NGUIEditorTools.BeginContents();

			List<Sfx> sfxes = _mgr.GetSfxes();
			for (int i = 0; i < sfxes.Count; i++)
			{
				Sfx sfx = sfxes[i];
				GUILayout.BeginHorizontal();
				EditorGUILayout.LabelField(sfx.name, EditorStyles.boldLabel);
				GUILayout.FlexibleSpace();
				if (GUILayout.Button("Find", GUILayout.Width(50)))
				{
					Object obj = EditorUtility.InstanceIDToObject(sfx.gameObject.GetInstanceID());
					EditorGUIUtility.PingObject(obj);
				}
				GUILayout.EndHorizontal();
				EditorGUILayout.LabelField(string.Format("{0} [{1}] BeginTime:{2} LocalTime:{3}", sfx.GetHashCode(), sfx.state, sfx.m_startTime, sfx.GetLocalTime()));
				GUILayout.Space(5);
			}
			NGUIEditorTools.EndContents();
		}
	}
}
