using UnityEngine;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace Framework.Utils
{
	/// <summary>
	/// 팝업창이 있는 경우 BgmVolume을 우아하게 줄인다.
	/// </summary>
	public class BgmVolumeDownByPopup : MonoBehaviour
	{
		float _wantVolume = 0;

		void Awake()
		{
			_wantVolume = SoundManager.Instance.bgmVolume;
			GameEvents.OnLazyUpdate += OnLazyUpdate;
		}
		void OnDestroy()
		{
			GameEvents.OnLazyUpdate -= OnLazyUpdate;
		}
		void Update()
		{
			if (_wantVolume != SoundManager.Instance.playingBgmVolume)
				SoundManager.Instance.playingBgmVolume = NGUIMath.SpringLerp(SoundManager.Instance.playingBgmVolume, _wantVolume, 5, Time.deltaTime);
		}

		void OnLazyUpdate(LazyUpdateType type)
		{
			if (type == LazyUpdateType.Every100ms)
			{
				bool popupExists = GuiManager.Instance.GetTopMostPopupUiExceptInstMsg() != null;
				_wantVolume = popupExists ? ViewSettings.Instance.Common.BgmVolumeOnPopup : SoundManager.Instance.bgmVolume;
			}
		}
	}
}
