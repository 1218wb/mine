#if UNITY_EDITOR
using UnityEditor;
#endif
using UnityEngine;
using System.Collections;
using System.Collections.Generic;

//public enum SfxLayerType
//{
//    Sprite0,
//    Particle0,
//    ScreenFader0,
//    Sprite1,
//    Particle1,
//    ScreenFader1,
//    Sprite2,
//    Particle2,
//    ScreenFader2,
//    Null = -1
//}

public class SfxUtil
{
	//public const float Z_SFX_SPRITE_LAYER0 = -100;
	//public const float Z_SFX_PARTICLE_LAYER0 = -201;
	//public const float Z_SFX_FADER_LAYER0 = -102;

	////TODO(jhpark2) : 파티틀이 뒤로 깔리는 문제로 인하여 임시로 Z_SFX_PARTICLE_LAYER1 값을 -104에서 204로 변경
	//public const float Z_SFX_SPRITE_LAYER1 = -103;
	//public const float Z_SFX_PARTICLE_LAYER1 = -204;
	//public const float Z_SFX_FADER_LAYER1 = -105;

	//public const float Z_SFX_SPRITE_LAYER2 = -108;
	//public const float Z_SFX_PARTICLE_LAYER2 = -209;
	//public const float Z_SFX_FADER_LAYER2 = -110;

	#if RbDebug
	static bool s_enableLog = true;
	#endif
	static public void Log(string s)
	{
		#if RbDebug
		if (s_enableLog)
			RbDebug.Log(s, LogCat.SfxUtil);
		#endif
	}

	//public static float GetSfxLayerZPosition(SfxLayerType layer)
	//{
	//    switch (layer)
	//    {
	//        case SfxLayerType.Sprite0: return Z_SFX_SPRITE_LAYER0;
	//        case SfxLayerType.Particle0: return Z_SFX_PARTICLE_LAYER0;
	//        case SfxLayerType.ScreenFader0: return Z_SFX_FADER_LAYER0;
	//        case SfxLayerType.Sprite1: return Z_SFX_SPRITE_LAYER1;
	//        case SfxLayerType.Particle1: return Z_SFX_PARTICLE_LAYER1;
	//        case SfxLayerType.ScreenFader1: return Z_SFX_FADER_LAYER1;
	//        case SfxLayerType.Sprite2: return Z_SFX_SPRITE_LAYER2;
	//        case SfxLayerType.Particle2: return Z_SFX_PARTICLE_LAYER2;
	//        case SfxLayerType.ScreenFader2: return Z_SFX_FADER_LAYER2;
	//        default: return 0;
	//    }
	//}

	static public Sfx GetOwnerSfx(GameObject go)
	{
		return GetOwnerSfx(go.transform);
	}
	static public Sfx GetOwnerSfx(Transform transform)
	{
		// 자신이 소속된 Sfx를 리턴
		Transform t = transform;
		while (t != null)
		{
			Sfx cont = t.GetComponent<Sfx>();
			if (cont)
				return cont;
			t = t.parent;
		}
		return null;
	}

	/// <summary>
	/// Sfx최상위 오브젝트(SfxContainer)로부터의 상대경로를 리턴
	/// </summary>
	static public string GetSfxGameObjectRelativePath(Transform transform)
	{
		if (transform.GetComponent<Sfx>())
			return string.Empty;

		string path = string.Empty;
		Transform t = transform;
		while (t != null)
		{
			Sfx cont = t.GetComponent<Sfx>();
			if (cont)
				break;
			if(path==string.Empty)
				path = t.name;
			else
				path = t.name + @"/" + path;
			t = t.parent;
		}
		return path;
	}

	public static bool IsArrayNullOrEmpty<T>(T[] array)
	{
		return (array == null || array.Length == 0) ? true : false;
	}

	public static Vector3 GetWidgetCenterOffsetFromPivot(UIWidget w)
	{
		Vector2 offset = w.pivotOffset;
		Vector3 center = Vector3.zero;
		center.x = w.width * (0.5f - offset.x);
		center.y = w.height * (0.5f - offset.y);
		//Vector2 relSize = w.relativeSize;
		//Vector3 centerOffset = Vector3.zero;
		//centerOffset.x = w.transform.localScale.x * relSize.x * (offset.x + 0.5f);
		//centerOffset.y = w.transform.localScale.y * relSize.y * (offset.y - 0.5f);
		return center;
	}

	public static Vector3 GetWidgetCenter(UIWidget w)
	{
		Vector2 offset = w.pivotOffset;
		Vector3 v = w.transform.TransformPoint(new Vector3(offset.x + 0.5f, offset.y - 0.5f));
		return v;
	}

	public static Vector3 GetGameObjectCenter(GameObject go)
	{
		UIWidget w = go.GetComponent<UIWidget>();
		return w ? SfxUtil.GetWidgetCenter(w) : go.transform.position;
	}

	static AudioListener m_audioListener;

	public static AudioSource PlaySound(AudioClip clip)
	{
		return PlaySound(clip, false, 1, 1);
	}
	public static AudioSource PlaySound(AudioClip clip, bool isLoop)
	{
		return PlaySound(clip, isLoop, 1, 1);
		//AudioSource.PlayClipAtPoint(clip, new Vector3(0, 0, 0));
	}

	static public AudioSource PlaySound(AudioClip clip, bool isLoop, float volume, float pitch)
	{
		if (clip == null || volume == 0)
			return null;

		if (m_audioListener == null)
		{
			m_audioListener = GameObject.FindFirstObjectByType(typeof(AudioListener)) as AudioListener;

			if (m_audioListener == null)
			{
				Camera cam = Camera.main;
				if (cam == null) cam = GameObject.FindFirstObjectByType(typeof(Camera)) as Camera;
				if (cam != null) m_audioListener = cam.gameObject.AddComponent<AudioListener>();
			}
		}

		if (m_audioListener != null)
		{
			AudioSource source = m_audioListener.GetComponent<AudioSource>();
			if (source == null) source = m_audioListener.gameObject.AddComponent<AudioSource>();

			if(source.enabled == false)
			{
#if RbDebug
				RbDebug.Log("SfxUtil::PlaySound - AudioSource diabled(PlaySound will skip)");
#endif
				return null;
			}

			source.pitch = pitch;
			if (isLoop)
			{
				source.clip = clip;
				source.volume = volume;
				source.loop = true;
				source.Play();
			}
			else
			{
				source.PlayOneShot(clip, volume);
			}
			return source;
		}
		return null;
	}

	static public UIPanel FindOwnerPanel(GameObject go)
	{
		// 발견되는 첫 위젯의 panel을 리턴
		UIWidget firstWidget = go.GetComponentInChildren<UIWidget>();
		if (firstWidget == null)
			return null;
		return firstWidget.panel;
	}


	public static Transform FindTargetTransform(Sfx sfx, string targetName)
	{
        return null;
        /*--
		Transform target = null;
		string newTargetName = null;

		bool hasBrace = TryResolveBracedName(sfx, targetName, out newTargetName, out target);

		// BattleSimul에서 액터이름을 찾는다. 단 중괄호를 사용한 타겟이름이어야 한다.
		if (hasBrace && newTargetName != null)
		{
			IBattleSimulator simul = IBattleSimulator_.Instance;
			if (simul != null)
			{
				IActor actor = simul.FindIActorByName(newTargetName);
				if (actor != null)
					return actor.proxy.GetTransform();
			}
		}

		if (targetName.Equals(@"Camera", System.StringComparison.OrdinalIgnoreCase))
		{
			Camera currCam = Camera.main;
			if (currCam != null)
				target = currCam.transform;
		}

		// 없는 경우 Sfx내부에 존재하는 오브젝트인지 찾는다. 단 중괄호를 사용하지 않은 이름이어야 한다.
		if (target == null && !hasBrace)
			target = FrUtil.FindChildRecursively(sfx.transform, targetName);

		// 없는 경우 씬에서 찾아본다. 단 테스트 환경(sfx를 꺼내놓고 사용하는)이어야 한다.
		if (target == null && !sfx.GetTopOwnerSfx().runtimeCreated)
			target = FrUtil.FindTypeInScene<Transform>(newTargetName == null ? targetName : newTargetName);

		return target;
        --*/
	}


	public static string ResolveBracedTargetName(Sfx sfx, string targetName)
	{
		string realTargetName;
		Transform transform;
		if (TryResolveBracedName(sfx, targetName, out realTargetName, out transform))
			return realTargetName;
		return string.Empty;
	}

	static bool TryResolveBracedName(Sfx sfx, string targetName, out string newTargetName, out Transform targetTransform)
	{
		newTargetName = null;
		targetTransform = null;

		// 중괄호가 있는 경우 Slot이름으로 간주하고 ParamSlot에서 찾아 실제 이름을 다시 얻는다.
		if (targetName[0] == '{' && targetName[targetName.Length - 1] == '}')
		{
			targetName = targetName.Substring(1, targetName.Length - 2);

			SfxParamSlot slot = sfx.FindParamSlotByName(targetName);
			if (slot != null)
			{
				newTargetName = slot.GetOuterObj(sfx.runtimeCreated) as string;
				if (newTargetName != null)
					return true;

				// Sfx를 씬에 올려놓고 테스트하는 경우라면
				if (newTargetName == null && !sfx.GetTopOwnerSfx().runtimeCreated)
				{
					GameObject targetGo = slot.GetOuterObj(sfx.runtimeCreated) as GameObject;
					if (targetGo != null)
					{
						targetTransform = targetGo.transform;
						return true;
					}
				}
			}
			
		}
		return false;
	}

	public static void SafeDecay(List<Sfx> sfxes)
	{
		if (sfxes != null)
		{
			for (int i = 0; i < sfxes.Count; i++)
			{
				if (sfxes[i] != null)
				{
					sfxes[i].Decay();
					//sfxes[i] = null;
				}
			}
		}
	}

	public static void SafeDecay(Sfx[] sfxes)
	{
		if (sfxes != null)
		{
			for (int i = 0; i < sfxes.Length; i++)
			{
				if (sfxes[i] != null)
				{
					sfxes[i].Decay();
					//sfxes[i] = null;
				}
			}
		}
	}

	// timeout이 걸려있지 않는 sfx 또는 시작delayTime이 걸려 아직 시작하지 않는 sfx들을 골라서 강제 decay시킨다. 
	// 예로들어 cast이펙트는 timeout이 무조건 걸려있어야 하지만, 실수에 의해 그렇지 않다면 sfx가 사라지지 않으므로 강제 decay시킨다.
	public static void ForceDecayIfHasNoTimeout(Sfx[] sfxes)
	{
		if (sfxes != null)
		{
			for (int i = 0; i < sfxes.Length; i++)
			{
				Sfx sfx = sfxes[i];
				if (sfx == null)
					continue;
				if(sfx.m_decayTime == 0)
				{
					sfx.Decay();
					continue;
				}
				if (sfx.resumeTime > 0)
				{
					sfx.resumeTime = 0;
					sfx.Unload();
					sfxes[i] = null;
				}
			}
		}
	}

	public static void SetSfxesPlaybackSpeed(Sfx[] sfxes, float speed)
	{
		if (sfxes == null)
			return;

		for(int i=0; i<sfxes.Length; i++)
			if (sfxes[i] != null)
				sfxes[i].SetPlaybackSpeed(speed);
	}

	public static void SetSfxesPlaybackSpeed(List<Sfx> sfxes, float speed)
	{
		if (sfxes == null)
			return;

		for (int i = 0; i < sfxes.Count; i++)
			if (sfxes[i] != null)
				sfxes[i].SetPlaybackSpeed(speed);
	}

	// 재사용되는 Sfx에 등록된 내부 TrailRenderer들에 대한 초기화를 한다.
	// (TrailRenderer가 재사용되는 경우 Clear를 호출해주지 않으면 재사용 전의 포지션에 대한 꼬리가 생기는 문제가 있다)
	public static void ResetTrailRenderers(Sfx sfx)
	{
		if (!sfx.m_trailRenderers.IsNullOrEmpty())
		{
			foreach (TrailRenderer trail in sfx.m_trailRenderers)
				trail.Clear();
		}
	}
//    static public GameObject GetSfxMgrBinderObject()
//    {
//        #region
//        //GameObject go = GameObject.Find("(SfxMgr)");
//        //if (go == null)
//        //{
//        //    SfxUtil.Log("new GameObject((SfxMgr))");
//        //    go = new GameObject("(SfxMgr)");
//        //    //go.hideFlags = HideFlags.NotEditable;
//        //    //go.hideFlags = HideFlags.HideInHierarchy;

//        //    Object.DontDestroyOnLoad(go);
//        //}
//        #endregion
//        // SfxManager 바인더오브젝트로 카메라를 이용함
//        Camera cam = Object.FindFirstObjectByType(typeof(Camera)) as Camera;
//        GameObject go = cam ? cam.gameObject : null;
//        if (!go)
//        {
//            go = GameObject.Find("(SfxMgr)");
//            if (!go)
//            {
//#if UNITY_EDITOR
//                // If we're in the editor, create the game object with hide flags set right away
//                go = EditorUtility.CreateGameObjectWithHideFlags("(SfxMgr)", HideFlags.DontSave);
//                //go = new GameObject("(SfxMgr)");
//#else
//                go = new GameObject("(SfxMgr)");
//                go.hideFlags = HideFlags.DontSave;
//#endif
//            }
//        }
//        return go;
//    }
}

