using UnityEngine;
using System.Collections;
using System.Collections.Generic;
using Basis.CDB;

public interface SfxParamSlotListener
{
	void OnSfxParamSlotAssigned(int slotIdx, SfxParamSlot slot);
}


[ExecuteInEditMode]
public class SfxNode : MonoBehaviour, SfxParamSlotListener
{
	public float _widgetWidth = 0;
	public float _widgetHeight = 0;

	public enum FirstFrameHideOption
	{
		None,
		HideSelf, // 현재 위젯 컴포넌트만 끈다.
		HideHierarchy // 현재 오브젝트를 포함하여 하위를 모두 끈다.
	}
	
	// AnimationCurve로 위젯의 Alpha값을 다룰 때, 첫 프레임에서는 적용이 안될 때가 있다.
	// 예로들어, Child Sprite들는 parent 위젯의 알파값을 따라가야 하지만, 애니메이션의 
	// 첫 프레임은 parent의 알파값이 적용이 안된다. 특히 첫프레임부터 감춰야 하는 Sprite들은
	// 눈에 거슬리게 되는데 이때 이 옵션을 이용하여 첫프레임에서 강제로 꺼버려 해결할 수 있다. 
	[Header("첫프레임에서 오브젝트를 감출 것인가")]
	public FirstFrameHideOption _firstFrameHideOption = FirstFrameHideOption.None;

	[SerializeField]
	int m_resourceSlotIndex = -1; // 안쓰임. 기존 버전을 위해 남겨둠.
	public int _paramSlotIdx = -1;
	public bool _needTranslate = false;
	protected Sfx _cachedSfx;
	protected bool _started;

	float _prevWidgetWidth = 0;
	float _prevWidgetHeight = 0;

	int _hiddenChildrenTimeFrameCnt = -1;
	UIWidget[] _hiddenChildren = null;
	public void UpgradeVersion()
	{
		if (m_resourceSlotIndex != -1)
		{
			_paramSlotIdx = m_resourceSlotIndex;
			m_resourceSlotIndex = -1;
		}
	}

	void Awake()
	{
		_cachedSfx = NGUITools.FindInParents<Sfx>(gameObject);
		if(_paramSlotIdx != -1)
			_cachedSfx.AddParamSlotListener(this);

		if (Application.isPlaying && isActiveAndEnabled && _firstFrameHideOption != FirstFrameHideOption.None)
			_HideOnFirstFrame();
	}

	void OnEnable()
	{
		
	}

	public void OnSfxParamSlotAssigned(int slotIdx, SfxParamSlot slot)
	{
		if(_started)
			TryReplaceResource();
	}

	protected virtual void Start()
	{
		_started = true;

		if (_paramSlotIdx != -1)
			TryReplaceResource();


		//SfxManager.instance.RegItem(gameObject);
	}
	void OnDestroy()
	{
		//SfxManager.instance.UnregItem(gameObject);
	}

	void Update()
	{
		//if (Application.isPlaying)
		{
			UIWidget w = gameObject.GetComponent<UIWidget>();
			if (w) {
		
				if (_prevWidgetWidth != _widgetWidth)
				{
					_prevWidgetWidth = _widgetWidth;
					w.width = (int)_widgetWidth;
				}
				if (_prevWidgetHeight != _widgetHeight)
				{
					_prevWidgetHeight = _widgetHeight;
					w.height = (int)_widgetHeight;
				}

				//w.MarkAsChanged();
				w.Invalidate(true);
				w.SetDirty();
			}
		}

		if (Application.isPlaying && _hiddenChildrenTimeFrameCnt != -1 && Time.frameCount > _hiddenChildrenTimeFrameCnt)
		{
			_hiddenChildrenTimeFrameCnt = -1;
			_RestoreOnSecondFrame();
		}
	}


	virtual public void TryReplaceResource()
	{
		if (_paramSlotIdx == -1)
			return;

		SfxParamSlot slot = _cachedSfx.GetParamSlot(_paramSlotIdx);
		if (slot.callback != null) // 콜백이 있을 땐 값을 외부에서 설정하게 되므로 null인 경우만 사용하자.
			return;

		//Sfx.InternalSetResourceSlot(slot, );
		//TODO: 아래의 교체로직을 Sfx._ReplaceResource(targetObj, externalObj)으로 이전해야 한다.

		UILabel uiLabel = GetComponent<UILabel>();
		if (uiLabel)
		{
			string text = slot.GetOuterObj() as string;
			if (text != null)
			{
				if (_needTranslate)
				{
					int keyHash = CRC32.GetHash(text);
					LocalizeDef def = UiLocalCDB.Instance.FindDef(keyHash);
					/*--
					LocalizeDef def = CharNameLocalDB.Inst.FindDef(keyHash);
					if (def == null)
						def = DirectionLocalDB.Inst.FindDef(keyHash);
					if (def == null)
						def = UiLocalCDB.Inst.FindDef(keyHash);
					--*/
					if (def != null)
						uiLabel.text = def.Text;
					else
						uiLabel.text = text;
				}
				else
				{
					uiLabel.text = text;
				}
			}
			return;
		}

		////UITexture uiTex = GetComponent<UITexture>();
		////if (uiTex)
		////{
		////	System.Object obj = resSlot.obj;
		////	if (obj == null)
		////		return;

		////	Material mtrl = obj as Material;
		////	if (mtrl)
		////	{
		////		uiTex.material = mtrl;
		////		return;
		////	}
		////	UITexture uiTexObj = obj as UITexture;
		////	if (uiTexObj)
		////	{
		////		//uiTex.material = tex.material;
		////		uiTex.mainTexture = uiTexObj.mainTexture;
		////		return;
		////	}
		////	Texture tex = obj as Texture;
		////	if (tex)
		////	{
		////		uiTex.mainTexture = tex;
		////		return;
		////	}
		////	if((obj as SfxNullObject) != null)
		////	{
		////		uiTex.mainTexture = null;
		////		return;
		////	}

		////	//RbDebug.Assert(false, "Invalid object type is connected to resource slot. ObjType : " + obj.GetType() + ", ObjName : " + obj.name);

		////	return;
		////}
		////UISprite sprite = GetComponent<UISprite>();
		////if (sprite)
		////{
		////	if (resSlot.obj == null)
		////		return;

		////	SfxSpriteObject spriteObj = resSlot.obj as SfxSpriteObject;
		////	if (spriteObj != null) // var.obj이 SfxSpriteObject타입인 경우
		////	{
		////		sprite.atlas = spriteObj.atlas;
		////		sprite.spriteName = spriteObj.spriteName;
		////	}
			
		////	return;
		////}
		

	}

	void _HideOnFirstFrame()
	{
		if (_firstFrameHideOption == FirstFrameHideOption.HideSelf)
		{
			UIWidget w = gameObject.GetComponent<UIWidget>();
			if (w && w.enabled)
			{
				w.enabled = false;
				_hiddenChildrenTimeFrameCnt = Time.frameCount;
			}
		}
		else if (_firstFrameHideOption == FirstFrameHideOption.HideHierarchy)
		{
			_hiddenChildren = GetComponentsInChildren<UIWidget>();
			foreach (UIWidget w in _hiddenChildren)
				w.enabled = false;
			_hiddenChildrenTimeFrameCnt = Time.frameCount;
		}
	}

	void _RestoreOnSecondFrame()
	{
		if (_firstFrameHideOption == FirstFrameHideOption.HideSelf)
		{
			UIWidget w = gameObject.GetComponent<UIWidget>();
			w.enabled = true;
		}
		else if (_firstFrameHideOption == FirstFrameHideOption.HideHierarchy)
		{
			if (_hiddenChildren != null)
				foreach (UIWidget w in _hiddenChildren)
					w.enabled = true;
		}
	}

#if UNITY_EDITOR
	void UpdateInEditMode()
	{
		UIWidget w = gameObject.GetComponent<UIWidget>();
		if (w)
		{
			//w.MarkAsChanged();
			w.Invalidate(true);
			w.SetDirty();
			if (w.panel != null && w.material != null) // w.material이 null 인 경우 SetDirty하면 예외 발생. 이유는 모름.
				FrUtil.SetDirty(w.panel);
		}
	}


	//void OnDrawGizmos()
	//{
	//    UIWidget w = gameObject.GetComponent<UIWidget>();
	//    if (w)
	//    {
	//        // 알파값이 0이라도 기즈모를 보여준다
	//        if (w.visibleFlag == 0)
	//        {
	//            w.visibleFlag = 1;
	//            w.SendMessage("OnDrawGizmos", SendMessageOptions.DontRequireReceiver);
	//            w.visibleFlag = 0;
	//        }
	//    }
	//}
#endif



}
