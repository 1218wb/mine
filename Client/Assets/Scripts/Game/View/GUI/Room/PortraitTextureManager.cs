using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using UnityEngine;

namespace Game.View.GUI
{
	///// <summary>
	/////  3x3 슬롯으로 구성. 0번~4번은 각 SeatIdx의 초상화를 관리. 5번은 default 초상화를 넣는다.
	///// </summary>
	//public class PortraitTextureManager
	//{
	//	SimpleTextureAtlas _atlas;
	//	const int DEFAULT_PORTRAIT_IDX = 5;
	//	UITexture[] _destUiTextures = new UITexture[5];
	//	Rect[] _rects = new Rect[5 + 1];

	//	public void Init()
	//	{
	//		_atlas = new SimpleTextureAtlas("PortraitAtlas", 512, 120, 2, ViewSettings.Instance.Common.PortraitMaskTex);
			
	//		for(int i=0; i<5; i++)
	//			_atlas.Register(i, null, out _rects[i]);

	//		Texture2D img = FrResources.Instance.Load("Images/Common/Avartar_Empty", typeof(Texture2D)) as Texture2D;
	//		_atlas.RegisterByIdx(DEFAULT_PORTRAIT_IDX, img, out _rects[DEFAULT_PORTRAIT_IDX]);

	//	}

	//	public void SetSeatWidget(int seatIdx, UITexture uiTex)
	//	{
	//		_destUiTextures[seatIdx] = uiTex;
	//		uiTex.mainTexture = _atlas._renderTarget;
	//		uiTex.uvRect = _rects[DEFAULT_PORTRAIT_IDX];
	//	}

	//	public void SetSeatPortrait(int seatIdx, Texture2D srcTex)
	//	{
	//		Rect rc;
	//		_atlas.RegisterByIdx(seatIdx, srcTex, out rc);
	//		_destUiTextures[seatIdx].uvRect = _rects[seatIdx];
	//	}

	//	public void SetSeatPortrait(int seatIdx, string resPath)
	//	{
	//		Texture2D img = FrResources.Instance.Load(resPath, typeof(Texture2D)) as Texture2D;
	//		Rect rc;
	//		_atlas.RegisterByIdx(seatIdx, img, out rc);
	//		_destUiTextures[seatIdx].uvRect = _rects[seatIdx];
	//	}

	//	public void ClearSeatPortrait(int seatIdx)
	//	{
	//		_destUiTextures[seatIdx].uvRect = _rects[DEFAULT_PORTRAIT_IDX];
	//	}
	//}
}
