using UnityEngine;
using UnityEditor;
using System.Collections.Generic;

/// <summary>
/// SfxContainer Inspector
/// </summary>

[CustomEditor(typeof(Sfx))]
public class SfxInspector : Editor
{
	Sfx m_sfx;

	//bool m_needApplyPrefab = false;

	void OnDisable()
	{
		// 실행모드 직전 apply prefab을 해야 값을 잃어버리지 않는다
		//if (m_needApplyPrefab && !Application.isPlaying)
		//	SfxEditorUtil.ApplyPrefab(m_sfx.gameObject);
		//m_needApplyPrefab = false;
	}

	void OnEnable()
	{
		if (EditorPrefs.GetBool("SfxInspector.AutoFillParticleSystemList"))
		{
			m_sfx = target as Sfx;
			m_sfx.m_particleSystems = m_sfx.GetComponentsInChildren<ParticleSystem>(true);
			m_sfx.m_trailRenderers = m_sfx.GetComponentsInChildren<TrailRenderer>(true);
			SetTargetDirty();
		}
	}

	public override void OnInspectorGUI()
	{
		

		EditorGUIUtility.labelWidth = 100;
		EditorGUIUtility.fieldWidth = 50;

		m_sfx = target as Sfx;
		if (!m_sfx)
			return;

		if (m_sfx.TryUpgradeVersion())
			SetTargetDirty();

		if (m_sfx.gameObject.layer != Layers.TransparentFX && m_sfx.gameObject.layer != Layers.UI)
		{
			EditorGUILayout.HelpBox("레이어를 'UI'또는 'TransparentFX' 둘 중 하나로 지정하십시오!", MessageType.Error);
		}
		//m_isPrefab = (PrefabUtility.GetPrefabType(m_sfxContainer) == PrefabType.Prefab);

		//Transform tProxyRoot = m_sfxContainer.transform.FindChild("[PROXIES]");
		//if (!tProxyRoot)
		//{
		//    GUILayout.Label("No found '[PROXIES]' object!");
		//    return;
		//}
		if (Application.isPlaying)
		{
			GUILayout.Label("SfxId: " + m_sfx.m_sfxId);

			GUILayout.Label("(" + m_sfx.state + ", " + (m_sfx.pool==null ? "Pool" : ""));
		}

		//SfxEditorUtil.DrawCaptionSeparator("Flags");
#if UNITY_2017_4_OR_NEWER
		Sfx.Flags flags =(Sfx.Flags)EditorGUILayout.EnumFlagsField("Sfx Flags", m_sfx.m_flags);
#else
		Sfx.Flags flags = (Sfx.Flags)EditorGUILayout.EnumMaskField("Sfx Flags", m_sfx.m_flags);
#endif
		if (flags != m_sfx.m_flags)
		{
			m_sfx.m_flags = flags;
			SetTargetDirty();
		}
		if (m_sfx.gameObject.layer == Layers.UI)
		{
			GuiLayer newLayerForWidgets = (GuiLayer)EditorGUILayout.EnumPopup(new GUIContent("Layer For Widgets", "Panel이 없는 UI위젯들을 위한 GuiLayer"), m_sfx.m_layerForWidgets);
			if (m_sfx.m_layerForWidgets != newLayerForWidgets)
			{
				m_sfx.m_layerForWidgets = newLayerForWidgets;
				SetTargetDirty();
			}
		}

		bool keepAlive = EditorGUILayout.Toggle(new GUIContent("Keep alive", "애니메이션이 종료되어도 SFX를 종료시키지 않고 대기한다"), m_sfx.m_keepAlive);
		if(keepAlive != m_sfx.m_keepAlive)
		{
			m_sfx.m_keepAlive = keepAlive;
			SetTargetDirty();
		}
		float decayTimeout = EditorGUILayout.FloatField(new GUIContent("Timeout", "애니메이션 여부에 상관없이 이 시간 후에 Decay시킨다"), m_sfx.m_decayTime);
		if (decayTimeout != m_sfx.m_decayTime)
		{
			m_sfx.m_decayTime = decayTimeout;
			SetTargetDirty();
		}
		float decayDuration = EditorGUILayout.FloatField(new GUIContent("Decay Duration", "소멸기간"), m_sfx.m_decayDuration);
		if (decayDuration != m_sfx.m_decayDuration)
		{
			m_sfx.m_decayDuration = decayDuration;
			SetTargetDirty();
		}
		
		EditorGUILayout.FloatField("LocalTime(Debug)", m_sfx.GetLocalTime());

		_DrawParticleSystemSettingTools();

		//GUI.changed = false;
		//base.OnInspectorGUI();
		//if (GUI.changed)
		//{
		//	GUI.changed = false;
		//	SetTargetDirty();
		//}

		

		// Prefab에셋을 인스펙터로 확인시 Sfx로더 개수를 보여주기 위한 코드
		//if (PrefabUtility.GetPrefabType(m_sfx) == PrefabType.Prefab)
		//{
		//	GameObject goSFX = GameObject.Instantiate(m_sfx.gameObject) as GameObject;
		//	if (goSFX != null)
		//	{
		//		SfxLoader[] sfxLoaders = goSFX.GetComponentsInChildren<SfxLoader>();
		//		int numSfxLoadersUsingPath = 0;
		//		int numSfxLoaderChildren = 0;

		//		if(sfxLoaders != null) {
		//			foreach (SfxLoader sfxLoader in sfxLoaders)
		//				//if (sfxLoader != null && !string.IsNullOrEmpty(sfxLoader.GetSfxPrefabPath()))
		//					numSfxLoadersUsingPath++;
		//			numSfxLoaderChildren = sfxLoaders.Length;
		//		}

		//		int numParticleLoaderChildren = 0;
		//		SfxParticleLoader[] particleLoaders = goSFX.GetComponentsInChildren<SfxParticleLoader>();
		//		if(particleLoaders != null)
		//			numParticleLoaderChildren = particleLoaders.Length;
		//		EditorGUILayout.LabelField("Event.SFX로더 개수: " + numSfxLoaderChildren + " (경로 사용: " + numSfxLoadersUsingPath + ")");
		//		EditorGUILayout.LabelField("Event.Particle로더 개수: " + numParticleLoaderChildren);
		//		GameObject.DestroyImmediate(goSFX);
		//	}
		//}



		DrawResourceSlots();
		//DrawGameObjectSlots();
	}

	void SetTargetDirty()
	{
		FrUtil.SetDirty(m_sfx);
		//m_needApplyPrefab = true;
	}

	void DrawResourceSlots()
	{
		GUILayout.Space(10);
		if (NGUIEditorTools.DrawHeader("Param Slots", true))
		{
			NGUIEditorTools.BeginContents();
			_DrawResourceSlots();
			NGUIEditorTools.EndContents();
		}
	}
	void _DrawResourceSlots()
	{
		
		//SfxEditorUtil.DrawCaptionSeparator("Param Slots");

		GUILayout.BeginHorizontal();
		GUILayout.Label("Count");

		int oldCount = (m_sfx.paramSlots == null) ? 0 : m_sfx.paramSlots.Length;
		int newCount = Mathf.Clamp(EditorGUILayout.IntField(oldCount, GUILayout.Width(100)), 0, 100);

		GUILayout.FlexibleSpace();
		GUILayout.EndHorizontal();

		if (newCount != oldCount)
		{
			if (newCount == 0)
			{
				m_sfx.paramSlots = null;
			}
			else
			{
				if (m_sfx.paramSlots == null)
					m_sfx.paramSlots = new SfxParamSlot[0];
				m_sfx.paramSlots = m_sfx.paramSlots.Resize(newCount);
				for (int i = 0; i < m_sfx.paramSlots.Length; i++)
					if (m_sfx.paramSlots[i] == null)
						m_sfx.paramSlots[i] = new SfxParamSlot();
			}
			SetTargetDirty();
		}
		if (newCount > 0)
		{
			GUILayout.BeginHorizontal();
			GUI.color = Color.gray;
			GUILayout.Label("[  슬롯이름  ]");
			GUILayout.Label("[Sfx내부Obj]");
			GUILayout.Label("[Test(외부Obj)]");
			GUILayout.Label("[Test(문자열)]");
			GUI.color = Color.white;
			GUILayout.EndHorizontal();
		}
		for (int i = 0; i < newCount; ++i)
		{
			SfxParamSlot slot = m_sfx.paramSlots[i];
			GUILayout.BeginHorizontal();
			GUILayout.Label(string.Format("{0}", i), GUILayout.Width(15));
			//GUI.color = m_isPrefab ? Color.yellow : (slot.obj!=null ? Color.green : Color.red);
			GUI.color = Color.yellow;

			string name = EditorGUILayout.TextField(slot.name, GUILayout.Width(80), GUILayout.Height(20));
			if (name != slot.name)
			{
				slot.name = name;
				SetTargetDirty();
			}
			GameObject newInnerObj = EditorGUILayout.ObjectField(slot.innerObj, typeof(GameObject), true, GUILayout.Height(20)) as GameObject;
			
			GUI.color = Color.white;

			GameObject newOuterObjGo = EditorGUILayout.ObjectField(slot.outerObj_go, typeof(GameObject), true, GUILayout.Height(20)) as GameObject;
			GUI.color = Color.white;

			string newText = EditorGUILayout.TextField(slot.outerObj_text, GUILayout.Height(20));

			//GUI.color = Color.white;
			if (newInnerObj != slot.innerObj)
			{
				slot.innerObj = newInnerObj;
				SetTargetDirty();
			}

			if (newOuterObjGo != slot.outerObj_go)
			{
				slot.outerObj_go = newOuterObjGo;
				SetTargetDirty();
			}

			if (newText != slot.outerObj_text)
			{
				if (newText != null)
				{
					newText = newText.Trim();
					if (string.IsNullOrEmpty(newText))
						newText = null;
				}
				slot.outerObj_text = newText;
				SetTargetDirty();
			}
			//if (str != slot.text)
			//{
			//	slot.text = str;
			//	SetTargetDirty();
			//}
			//if (obj != null)
			//{
			//	if (obj is SfxSpriteObject)
			//	{
			//		//if (PrefabUtility.GetPrefabType(obj) == PrefabType.Prefab)
			//		SfxSpriteObject spriteObj = obj as SfxSpriteObject;
			//		if (spriteObj.atlas)
			//		{
			//			BetterList<string> sprites = spriteObj.atlas.GetListOfSprites();
			//			string spriteName = null;
			//			if (sprites != null && sprites.size > 0)
			//				spriteName = DrawList("", sprites.ToArray(), spriteObj.spriteName);

			//			if (spriteName != null && spriteName != spriteObj.spriteName)
			//			{
			//				spriteObj.spriteName = spriteName;
			//				SetTargetDirty();
			//			}
			//		}
			//	}
			//}

			GUILayout.EndHorizontal();
		}

	}

	////void DrawGameObjectSlots()
	////{
	////	GUILayout.Space(10);
	////	SfxEditorUtil.DrawCaptionSeparator("Proxy Links");

	////	SfxGameObjectSlot[] slots = m_sfx.gameObjectSlots;
	////	int oldSlotLen = slots == null ? 0 : slots.Length;
	////	GUILayout.BeginHorizontal();

	////	GUILayout.Label("Count");

	////	int newCount = Mathf.Clamp(EditorGUILayout.IntField(oldSlotLen, GUILayout.Width(100)), 0, 100);

	////	GUILayout.FlexibleSpace();
	////	GUILayout.EndHorizontal();

	////	if (newCount != oldSlotLen)
	////	{
	////		if (newCount < oldSlotLen)
	////			SfxEditorUtil.RemoveRange(ref slots, newCount, slots.Length - newCount);
	////		else
	////			for (int i = oldSlotLen; i < newCount; ++i)
	////				ArrayUtility.Add(ref slots, new SfxGameObjectSlot());
	////		SetTargetDirty();
	////	}

	////	for (int i = 0; i < newCount; ++i)
	////	{
	////		SfxGameObjectSlot slot = slots[i];
	////		GUILayout.BeginHorizontal();
	////		GUILayout.Label(string.Format("{0}", i), GUILayout.Width(15));
	////		//GUI.color = m_isPrefab ? Color.yellow : (slot.gameObj ? Color.green : Color.red);

	////		string name = EditorGUILayout.TextField(slot.name, /*GUILayout.Width(60), */GUILayout.Height(20));
	////		if (name != slot.name)
	////		{
	////			slot.name = name;
	////			SetTargetDirty();
	////		}
	////		GameObject obj = EditorGUILayout.ObjectField(slot.gameObj, typeof(GameObject), true, /*GUILayout.Width(100) ,*/GUILayout.Height(20)) as GameObject;
	////		GUI.color = Color.white;
	////		if (obj != slot.gameObj)
	////		{
	////			slot.gameObj = obj;
	////			SetTargetDirty();
	////		}
	////		SfxGameObjectSlot.Flags newFlags = (SfxGameObjectSlot.Flags)EditorGUILayout.EnumMaskField(slot.flags, GUILayout.Width(100));
	////		if (newFlags != slot.flags)
	////		{
	////			slot.flags = newFlags;
	////			SetTargetDirty();
	////		}
			
	////		GUILayout.EndHorizontal();

	////		// 두번째 줄
	////		GUILayout.BeginHorizontal();
	////		GUILayout.Label("  타겟:", GUILayout.Width(50));
	////		SfxGameObjectSlotTarget newTarget = (SfxGameObjectSlotTarget)EditorGUILayout.EnumPopup(slot.target);
	////		if (newTarget != slot.target)
	////		{
	////			slot.target = newTarget;
	////			SetTargetDirty();
	////		}
	////		string param = EditorGUILayout.TextField(slot.param, /*GUILayout.Width(60), */GUILayout.Height(20));
	////		if (param != slot.param)
	////		{
	////			slot.param = param;
	////			SetTargetDirty();
	////		}
	////		GUILayout.EndHorizontal();
	////		GUI.color = Color.white;

	////		GUILayout.Space(4f);
	////	}


	////	m_sfx.gameObjectSlots = slots;
	////}

	static public string DrawList(string field, string[] list, string selection, params GUILayoutOption[] options)
	{
		if (list != null && list.Length > 0)
		{
			int index = 0;
			if (string.IsNullOrEmpty(selection)) selection = list[0];

			if (!string.IsNullOrEmpty(selection))
			{
				for (int i = 0; i < list.Length; ++i)
				{
					if (selection.Equals(list[i], System.StringComparison.OrdinalIgnoreCase))
					{
						index = i;
						break;
					}
				}
			}
			index = string.IsNullOrEmpty(field) ?
				EditorGUILayout.Popup(index, list, options) :
				EditorGUILayout.Popup(field, index, list, options);

			return list[index];
		}
		return null;
	}

	void _DrawParticleSystemSettingTools()
	{
		FrEditorUtil.FillRect(new Rect(0, 0, Screen.width, 2), new Color(0, 0, 0, 0.25f));
		{
			ParticleSystem[] particleSystemsNew = FrEditorUtil.DrawListField("ParticleSystem", m_sfx.m_particleSystems);
			if (m_sfx.m_particleSystems != particleSystemsNew)
			{
				m_sfx.m_particleSystems = particleSystemsNew;
				SetTargetDirty();
			}
			TrailRenderer[] trailsNew = FrEditorUtil.DrawListField("TrailRenderer", m_sfx.m_trailRenderers);
			if (m_sfx.m_trailRenderers != trailsNew)
			{
				m_sfx.m_trailRenderers = trailsNew;
				SetTargetDirty();
			}

			GUILayout.BeginHorizontal();
			GUILayout.Space(10);
			if (GUILayout.Button("모두 찾기", GUILayout.Width(100)))
			{
				m_sfx.m_particleSystems = m_sfx.GetComponentsInChildren<ParticleSystem>(true);
				m_sfx.m_trailRenderers = m_sfx.GetComponentsInChildren<TrailRenderer>(true);
				SetTargetDirty();
			}
			bool auto = EditorPrefs.GetBool("SfxInspector.AutoFillParticleSystemList");

			bool newAuto = EditorGUILayout.Toggle(auto, GUILayout.Width(10));
			GUILayout.Label(new GUIContent("자동으로", "인스펙터가 열릴때마다 자동으로 채운다"));

			if (auto != newAuto)
			{
				EditorPrefs.SetBool("SfxInspector.AutoFillParticleSystemList", newAuto);
				if (newAuto)
				{
					m_sfx.m_particleSystems = m_sfx.GetComponentsInChildren<ParticleSystem>(true);
					m_sfx.m_trailRenderers = m_sfx.GetComponentsInChildren<TrailRenderer>(true);
					SetTargetDirty();
				}
			}
			GUILayout.EndHorizontal();
		}

		FrEditorUtil.FillRect(new Rect(0, 0, Screen.width, 2), new Color(0, 0, 0, 0.25f));
		{
			ParticleSystem[] decayParticleSystemsNew = FrEditorUtil.DrawListField("DecayParticleSystem", m_sfx.m_decayParticleSystems);
			if (m_sfx.m_decayParticleSystems != decayParticleSystemsNew)
			{
				m_sfx.m_decayParticleSystems = decayParticleSystemsNew;
				SetTargetDirty();
			}
			GUILayout.BeginHorizontal();
			GUILayout.Space(10);
			if (GUILayout.Button("모두 찾기", GUILayout.Width(100)))
			{
				m_sfx.m_decayParticleSystems = m_sfx.GetComponentsInChildren<ParticleSystem>(true);
				SetTargetDirty();
			}
			GUILayout.EndHorizontal();
		}

		FrEditorUtil.FillRect(new Rect(0, 0, Screen.width, 2), new Color(0, 0, 0, 0.25f));
		{
			bool useTeamColor = EditorGUILayout.Toggle(new GUIContent("팀컬러 사용"), m_sfx.m_useTeamColor);
			if (useTeamColor != m_sfx.m_useTeamColor)
			{
				m_sfx.m_useTeamColor = useTeamColor;
				SetTargetDirty();
			}
			if (useTeamColor)
			{
				Renderer[] newRenderersUsingTeamColor = FrEditorUtil.DrawListField("팀컬러를 사용할 렌더러들", m_sfx.m_renderersUsingTeamColor);
				if (m_sfx.m_renderersUsingTeamColor != newRenderersUsingTeamColor)
				{
					m_sfx.m_renderersUsingTeamColor = newRenderersUsingTeamColor;
					SetTargetDirty();
				}
				GUILayout.BeginHorizontal();
				GUILayout.Space(10);
				if (GUILayout.Button("모두 찾기", GUILayout.Width(100)))
				{
					m_sfx.m_renderersUsingTeamColor = m_sfx.GetComponentsInChildren<Renderer>(true);
					SetTargetDirty();
				}
				GUILayout.EndHorizontal();
			}
		}
		FrEditorUtil.FillRect(new Rect(0, 0, Screen.width, 2), new Color(0, 0, 0, 0.25f));
	}
}
