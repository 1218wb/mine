using UnityEngine;
using System.Collections;
using System.Collections.Generic;
using Holoville.HOTween;

////public enum SfxResourceSlotTarget
////{
////	None = 0,
////	IconIllust = 100,
////	BattleIllust = 200,

////}

////public enum SfxGameObjectSlotTarget
////{
////	None = 0,
////	ThumbIllust = 100, // 일러스트 Texture
////	ThumbRoot = 200, // 썸네일 Root Object
////	AllyThumbRoot = 201, // 아군 썸네일 Root Object. SfxGameObjectSlot의 param에 슬롯인덱스를 지정해야 한다.
////	Background = 300, // 백그라운드 이미지
////	UiCamera = 1000, // 카메라
////}

public delegate void SfxParamSlotCallback(GameObject targetObj);

// 삭제 예정. 호환성 위해 남겨둠.
[System.Serializable]
public class SfxResourceSlot
{
	public string name = string.Empty;
	public GameObject targetObj = null;
	public System.Object obj = null;
	public string text = null;
	public Vector3 pos;
}

public enum SfxParamType
{
	General,
	Actor,
	Beacon,
}

[System.Serializable]
public class SfxParamSlot
{
	public string name; // 슬롯이름
	public SfxParamType type; // 슬롯타입
	public GameObject innerObj; // [옵션] 연결할 내부 Object
	[SerializeField]
	object outerObj; // 외부에서 연결해주는 Object. 또는 테스트 씬에서 활용.
	
	public GameObject outerObj_go; // 테스트용. Sfx인스펙터에서 입력하여 즉석 테스트
	public string outerObj_text; // 테스트용. Sfx인스펙터에서 입력하여 즉석 테스트

	public SfxParamSlotCallback callback; // 연결처리를 할 콜백

	public void SetOuterObj(object outerObj)
	{
		this.outerObj = outerObj;
	}
	public object GetOuterObj()
	{
		return outerObj;
	}
	
#if UNITY_EDITOR
	// GetOuterObj(bool runtimeCreated)버전을 이용하면
	// EditMode시 SfxInspector의 ParamSlot에서 '외부Obj'를 즉석으로 연결 또는 지정하여 테스트 할 수 있다.(씬 내 GameObject를 직접 연결하거나 문자열을 직접입력)
	public object GetOuterObj(bool runtimeCreated)
	{
		if (!runtimeCreated)
		{
			if (!string.IsNullOrEmpty(outerObj_text))
				return outerObj_text;
			if (outerObj_go != null)
				return outerObj_go;
		}
		return outerObj;
	}
#else
	public object GetOuterObj(bool runtimeCreated)
	{
		return outerObj;
	}
#endif
	
}

//[System.Serializable]
//public class SfxGameObjectSlot
//{
//	public string name = "";
//	public GameObject gameObj = null;
//	public SfxGameObjectSlotTarget target = SfxGameObjectSlotTarget.None;
//	public string param;

//	[System.Flags]
//	public enum Flags
//	{
//		CloneTarget = (1 << 0),
//	}
//	public Flags flags = 0;
//	public bool isGameObjClone = false; // 이 슬롯의 gameObj는 복제된 GameObject임을 나타냄. 이 복제 오브젝트는 SFX가 소멸할 때 반드시 삭제되어야 한다
//}

// 명시적인 'null'을 지정하기 위한 객체.
// 예로, ResourceSlot에 이 객체를 지정하면, 해당 slot을 사용하는 SFX내의 텍스쳐들을 삭제한다.
public class SfxNullObject
{
	public SfxNullObject()
	{
	}
	static public SfxNullObject instance = new SfxNullObject();
}

//public class Sfx
//{
//	static public SfxNullObject nullObject = new SfxNullObject();
//}

public class SfxPositionParam
{
	public Vector3 pos;
}

public class SfxTextObject
{
	public string text;
	public SfxTextObject(string text)
	{
		this.text = text;
	}
}

public class SfxSpriteObject
{
	public UIAtlas atlas;
	public string spriteName;
	public SfxSpriteObject(UIAtlas atlas, string spriteName)
	{
		this.atlas = atlas;
		this.spriteName = spriteName;
	}
}

public delegate void SfxGenericObjectCb(MonoBehaviour obj);

public class SfxGenericObject
{
	public SfxGenericObjectCb _cb { get; private set; }

	public SfxGenericObject(SfxGenericObjectCb cb)
	{
		_cb = cb;
	}
}

public class SfxCommon
{
}
