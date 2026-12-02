using UnityEngine;
using System.Collections;
using System.Collections.Generic;

/// <summary>
/// 카메라용 ResolutionAnchor. FOV를 변경시킨다.
/// 
/// </summary>
public class CameraResolutionAnchor : MonoBehaviour
{
	public enum Type
	{
		None= -1,
		Battle,
		Lobby,
		PartySettingBackdrop,
        ArenaInfoBackDrop,
	}
	[Header("Type - None이면 attribs를 직접 사용. 아니면 ResolutionSettings의 값을 사용")]
	public Type _type;

	[System.Serializable]
	public class Attrib
	{
		public ScreenRatioType ratioType;
		public float fov;
		public float othoSize;
	}
	public Attrib[] _attribs;

	void Start()
	{
		UpdateResolutionAnchor();
	}

#if UNITY_EDITOR
	public static bool updateAnchorPerFrameForDeveloper = false;

	void Update()
	{
		if (updateAnchorPerFrameForDeveloper)
			UpdateResolutionAnchor();
	}
#endif

	public void UpdateResolutionAnchor()
	{
		/*--
		if (Application.isPlaying && ResolutionManager.Instance != null && ResolutionManager.Instance._opType != ResolutionManager.OpType.None)
		{
			ScreenRatioType currRatioType = ResolutionManager.Instance._currRatioType;
			ResolutionDef resDef = ResolutionSettings.Instance.resolutions.Find(i => i.ratioType == currRatioType);
			if(resDef != null)
			{
				float newFov = 0;
				float newOthoSize = 0;
				switch (_type)
				{
					case Type.Battle:
						newFov = resDef.fovBattle;
						break;
					case Type.Lobby:
						newFov = resDef.fovLobby;
						break;
					case Type.PartySettingBackdrop:
						newFov = resDef.fovPartySettingBackdrop;
						break;
                    case Type.ArenaInfoBackDrop:
                        newFov = resDef.fovArenaInfoBackDrop;
                        break;
					case Type.None:
						Attrib attrib = _FindAttribForCurrResolutionRatio();
						if (attrib != null)
						{
							newFov = attrib.fov;
							newOthoSize = attrib.othoSize;
						}
						break;
				}
				if(newFov != 0)
					GetComponent<Camera>().fieldOfView = newFov;
				if(newOthoSize != 0)
					GetComponent<Camera>().orthographicSize = newOthoSize;
			}
		}
		--*/
	}

	Attrib _FindAttribForCurrResolutionRatio()
	{
		return null;
		//--if (_attribs == null)
		//--	return null;
		//--return _attribs.Find(a => a.ratioType == ResolutionManager.Instance._currRatioType);
	}
}
