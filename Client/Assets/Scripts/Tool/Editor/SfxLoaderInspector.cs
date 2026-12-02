using UnityEditor;
using UnityEngine;
using System.Collections;
using System.IO;
using Basis.CDB;

[CustomEditor(typeof(SfxLoader))]
public class SfxLoaderInspector : Editor
{
	SfxLoader m_sfxLoader; // Inspector target

	Sfx m_sfx;

	public override void OnInspectorGUI()
	{
		SfxLoader newLoader = target as SfxLoader;
		
		//bool newOne = false;

		if (m_sfxLoader != newLoader)
		{
			m_sfxLoader = newLoader;
			//newOne = true;
			
		}
		GUI.changed = false;
		EditorGUIUtility.labelWidth = 120;
		//GUILayoutOption H = GUILayout.Height(20);

		GUILayout.BeginVertical();

		bool needRefreshCoupler = false;
		bool prefabReAssigned = false;

		//GUI.color = (m_sfxLoader.sfxPrefab != null) ? Color.green : Color.red;

		string newSfxId = EditorGUILayout.TextField("Sfx Id", m_sfxLoader.m_sfxId);

		if (newSfxId != m_sfxLoader.m_sfxId)
		{
			m_sfxLoader.m_sfxId = newSfxId;
			SetTargetDirty();
		}
		bool newHang = EditorGUILayout.Toggle("Hang Parent Sfx", m_sfxLoader.m_hangParentSfx);

		if (newHang != m_sfxLoader.m_hangParentSfx)
		{
			m_sfxLoader.m_hangParentSfx = newHang;
			SetTargetDirty();
		}

		float sfxAnimLength = 0;
		WrapMode wrapMode = WrapMode.Once;

		string sfxResPath = SfxCDB.Instance.FindSfxPrefabName(m_sfxLoader.m_sfxId);
		if (sfxResPath != null)
		{
			GameObject go = AssetDatabase.LoadAssetAtPath("Assets/MyResources/" + sfxResPath + ".prefab", typeof(GameObject)) as GameObject;
			if(go != null)
				m_sfx = go.GetComponent<Sfx>();
		}
		if (m_sfx
			&& m_sfx.GetComponent<Animation>()
			&& m_sfx.GetComponent<Animation>().clip)
		{
			wrapMode = m_sfx.GetComponent<Animation>().clip.wrapMode;

			bool hasKey = false;
			EditorCurveBinding[] bindings = AnimationUtility.GetCurveBindings(m_sfx.GetComponent<Animation>().clip);
			foreach (var binding in bindings)
			{
				AnimationCurve curve = AnimationUtility.GetEditorCurve(m_sfx.GetComponent<Animation>().clip, binding);
				if (curve != null && curve.length > 0)
				{
					hasKey = true;
					break;
				}
			}
			AnimationEvent[] events = AnimationUtility.GetAnimationEvents(m_sfx.GetComponent<Animation>().clip);
			if (events.Length > 0)
				hasKey = true;

			if(hasKey)
				sfxAnimLength = m_sfx.GetComponent<Animation>().clip.length;

			GUILayout.Label("Animation Length : " + sfxAnimLength.ToString());
			GUILayout.Label("Animation wrapMode : " + wrapMode.ToString());
		}

		
		

		Sfx ownerCont = SfxUtil.GetOwnerSfx(m_sfxLoader.transform);
		if (!ownerCont)
			return;

		GUILayout.Space(10);
		//int newIdx = SfxEditorUtil.DrawParamSlotSelectionBox("Target By Slot", ownerCont.paramSlots,
		//																				m_sfxLoader.m_targetBySlotIdx, H);
		//if (newIdx != m_sfxLoader.m_targetBySlotIdx)
		//{
		//	m_sfxLoader.m_targetBySlotIdx = newIdx;
		//	SetTargetDirty();
		//}
		string newActorName = EditorGUILayout.TextField("Target Name", m_sfxLoader.m_targetByActorName);
		if (newActorName != m_sfxLoader.m_targetByActorName)
		{
			m_sfxLoader.m_targetByActorName = newActorName;
			SetTargetDirty();
		}

		GUILayout.Space(10);
		SfxAttachType newEnum = (SfxAttachType)EditorGUILayout.EnumPopup("Attach Type", m_sfxLoader.m_attachType);
		if (newEnum != m_sfxLoader.m_attachType)
		{
			m_sfxLoader.m_attachType = newEnum;
			SetTargetDirty();
		}
		AttachmentSite newSite = (AttachmentSite)EditorGUILayout.EnumPopup("Attach Site", m_sfxLoader.m_attachSite);
		if (newSite != m_sfxLoader.m_attachSite)
		{
			m_sfxLoader.m_attachSite = newSite;
			SetTargetDirty();
		}

		//GUILayout.Space(10);
		//if(sfxAnimLength==0 && m_sfxLoader.m_timeout==0)
		//{
		//    GUI.color = Color.red;
		//    GUILayout.TextArea("It need a timeout value!");
		//    GUI.color = Color.white;
		//}
		GUILayout.Space(10);
		m_sfxLoader.m_playOnStart = EditorGUILayout.Toggle("Play On Start", m_sfxLoader.m_playOnStart);
		m_sfxLoader.m_delayTime = EditorGUILayout.FloatField("Start Delay Time", m_sfxLoader.m_delayTime);
		m_sfxLoader.m_timeout = EditorGUILayout.FloatField("Timeout(Decay Sfx)", m_sfxLoader.m_timeout);

		GUILayout.Space(10);
		m_sfxLoader.m_posOffset = EditorGUILayout.Vector3Field("Pos Offset", m_sfxLoader.m_posOffset);
		m_sfxLoader.m_rotOffset = EditorGUILayout.Vector3Field("Rot Offset", m_sfxLoader.m_rotOffset);

		GUILayout.Space(10);

		if (GUILayout.Button("Refresh Couplers"))
			needRefreshCoupler = true;

		if (needRefreshCoupler || prefabReAssigned)
		{
			// prefab이 새로 지정되면 resourceSlotCouplers를 해당 prefab의 slot개수에 맞게 재 초기화한다.
			if (m_sfx == null || SfxUtil.IsArrayNullOrEmpty(m_sfx.paramSlots))
			{
				m_sfxLoader.m_paramSlotCouplers = null;
			}
			else
			{
				int len = m_sfx.paramSlots.Length;
				m_sfxLoader.m_paramSlotCouplers = new SfxLoader.ParamSlotCoupler[len];
				for (int i = 0; i < len; i++)
					m_sfxLoader.m_paramSlotCouplers[i] = new SfxLoader.ParamSlotCoupler();
			}

			//{
			//if (m_sfx == null || SfxUtil.IsArrayNullOrEmpty(m_sfx.gameObjectSlots))
			//	m_sfxLoader.m_gameObjectSlotCouplers = null;
			//}
			//else
			//{
			//	int len = m_sfx.gameObjectSlots.Length;
			//	m_sfxLoader.m_gameObjectSlotCouplers = new int[len];
			//	for (int i = 0; i < len; i++)
			//		m_sfxLoader.m_gameObjectSlotCouplers[i] = -1;
			//}
			SetTargetDirty();
		}
		
		DrawParamSlotCouplerList();

		//DrawGameObjectSlotCouplerList();

		GUILayout.EndVertical();

		if (GUI.changed)
		{
			SetTargetDirty();
		}
		GUI.changed = false;
	}

	//void DrawGameObjectSlotCouplerList()
	//{
	//	Sfx cont = m_sfx;

	//	if (!cont || cont.gameObjectSlots == null || m_sfxLoader.m_gameObjectSlotCouplers == null)
	//		return;

	//	Sfx ownerCont = SfxUtil.GetOwnerSfx(m_sfxLoader.transform);

	//	GUILayoutOption H = GUILayout.Height(20);
	//	GUILayout.Space(10);
	//	SfxEditorUtil.DrawCaptionSeparator("GameObject Slot Couplers");

	//	for (int i = 0; i < cont.gameObjectSlots.Length; ++i)
	//	{
	//		SfxGameObjectSlot h = cont.gameObjectSlots[i];
	//		if (h == null)
	//			continue;
	//		if (m_sfxLoader.m_gameObjectSlotCouplers.Length <= i)
	//			continue;

	//		int currSlotIdx = m_sfxLoader.m_gameObjectSlotCouplers[i];

	//		GUILayout.BeginHorizontal();
	//		GUILayout.Label(string.Format("[{0}] {1}", i, h.name), GUILayout.Width(100));
	//		int newIdx = SfxEditorUtil.DrawGameObjectSlotSelectionBox(null, ownerCont.gameObjectSlots, currSlotIdx, H);
	//		GUILayout.EndHorizontal();
			
	//		if (newIdx != currSlotIdx)
	//		{
	//			m_sfxLoader.m_gameObjectSlotCouplers[i] = newIdx;
	//			SetTargetDirty();
	//		}
	//		GUILayout.Box("", GUILayout.Width(Screen.width-10), GUILayout.Height(1));
			
	//	}
	//}

	void DrawParamSlotCouplerList()
	{
		Sfx cont = m_sfx;

		if (!cont || cont.paramSlots == null || m_sfxLoader.m_paramSlotCouplers==null)
			return;

		GUILayoutOption H = GUILayout.Height(20);
		GUILayout.Space(10);
		SfxEditorUtil.DrawCaptionSeparator("Param Slot Couplers");

		Sfx ownerCont = SfxUtil.GetOwnerSfx(m_sfxLoader.transform);

		for (int i = 0; i < cont.paramSlots.Length; ++i)
		{
			SfxParamSlot h = cont.paramSlots[i];
			if(h==null) {
				FrDebug.Log("ParamSlot is null!!");
					continue;
			}
			if(m_sfxLoader.m_paramSlotCouplers.Length <= i)
				continue;
			SfxLoader.ParamSlotCoupler c = m_sfxLoader.m_paramSlotCouplers[i];
			if (c == null)
			{
				FrDebug.Log("m_paramSlotCoupler is null!!");
				continue;
			}

			GUILayout.BeginHorizontal();
			GUILayout.Label(string.Format("[{0}] {1}", i, h.name), GUILayout.Width(100));
			int newSel = SfxEditorUtil.DrawParamSlotSelectionBox(null, ownerCont.paramSlots, c.callerSlotIndex, H);
			GUILayout.EndHorizontal();
			GUILayout.BeginHorizontal();	
			GUILayout.Label("", GUILayout.Width(100));
			Object newRes = EditorGUILayout.ObjectField(c.resource, typeof(Object), true, H) as Object; 
			GUILayout.EndHorizontal();
			
			if (newRes != c.resource)
			{
				c.resource = newRes;
				if (c.resource)
					c.callerSlotIndex = -1; // resource를 직접 지정하면 slot끼리의 연결은 사라진다
				SetTargetDirty();
			}
			else if (newSel != c.callerSlotIndex)
			{
				c.callerSlotIndex = newSel;
				if (c.callerSlotIndex != -1) // slot끼리 연결되면 resource 직접지정은 사라진다
					c.resource = null;
				SetTargetDirty();
			}
			GUILayout.Box("", GUILayout.Width(Screen.width - 10), GUILayout.Height(1));

			
		}
	}

	void SetTargetDirty()
	{
		FrUtil.SetDirty(m_sfxLoader.gameObject);
	}

	string _GetPrefabPath(Object asset)
	{
		string sfxPath = AssetDatabase.GetAssetPath(asset);
		if (sfxPath != null)
		{
			int pos = sfxPath.IndexOf("Assets/MyResources");
			if (pos != -1)
			{
				sfxPath = sfxPath.Substring(pos + "Assets/MyResources/".Length);
				sfxPath = sfxPath.Substring(0, sfxPath.Length - ".prefab".Length);
			}
		}
		return sfxPath;
	}
}
