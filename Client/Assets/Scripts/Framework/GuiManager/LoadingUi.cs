using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class LoadingUi : UiCtrl
{
    public UIProgressBar _progressBar;

    public UITexture _fullSizeIllustImage;
    public UITexture _guideIllustImage;

	protected override void OnCreate()
	{
		_progressBar.value = 0;
	}

	public void SetProgress(float val)
    {
		Debug.Log("SetProg:" + val);
        _progressBar.value = val;
    }

    public void ReleseResources()
    {
        _fullSizeIllustImage.mainTexture = null;
        _guideIllustImage.mainTexture = null;
    }

}

public class LoadingUiT<TParamType> : LoadingUi
    where TParamType : UiParam
{
    public TParamType _uiParam { get; protected set; }
    sealed protected override void _RelayUiParam()
    {
        _uiParam = _uiParamBase as TParamType;
        if (!(_uiParamBase == null || _uiParam != null))
            FrDebug.Assert(false, @"LoadingUiT [" + name + @"] 전달된 uiParam의 타입이 " + typeof(TParamType).Name + @"과 다릅니다.");
    }

}