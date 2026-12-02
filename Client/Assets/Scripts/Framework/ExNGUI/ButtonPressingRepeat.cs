using System.Collections;
using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// 버튼을 지속적으로 누르고 있는 경우 반복적으로 'OnPressing' 이벤트를 가속 발생시키는 UISmartButton의 보조유틸.
/// </summary>
public struct ButtonPressingRepeat
{
	// 'Pressing' 딜리게이트. seqNo는 호출시마다 1씩 증가. inc는 가속정보('ButtonAccelInfo')에 지정된 증가 값. (일반적으로 점차 증가한다)
	public delegate void OnPressing(UISmartButton bt, int seqNo, int inc);

	// 버튼을 터치중일 때 반복적으로 호출할 콜백. 호출 타이밍은 ButtonAccelInfo목록에 의해 단계적으로 가속된다.
	public OnPressing onPressing;

	// 터치중 OnPressing이벤트 발생마다 1씩 증가하는 시퀀스.
	int _seqNo;
	
	// 현재 진행중인 가속단계. AccelInfo 목록상의 인덱스에 해당.
	int _phaseIdx;
	
	// 현재 가속단계가 시작되었던 시각.
	float _lastPhaseTime;

	// 이전 OnPressing이벤트가 발생되었던 시각.
	float _lastFireTime;

	// 커스텀하게 지정할 수 있는 가속정보목록. 지정되지 않으면 표준 가속정보목록이 사용된다.
	public ButtonAccelInfo[] _customAccelInfos;

	public void Reset()
	{
		_seqNo = 0;
		_phaseIdx = 0;
		_lastPhaseTime = 0;
		_lastFireTime = 0;
	}

	public void OnFirstPress(UISmartButton ownerBt)
	{
		if (onPressing == null)
			return;

		_seqNo = 0;
		_phaseIdx = 0;
		_lastPhaseTime = Time.unscaledTime;
		_lastFireTime = Time.unscaledTime;
		ButtonAccelInfo[] accels = (_customAccelInfos == null) ? ViewSettings.Instance.buttonAccelInfos : _customAccelInfos;
		if(accels.IsNullOrEmpty())
			return;

		onPressing(ownerBt, _seqNo, accels[0].inc);

		_seqNo++;
	}

	public void OnUpdate(UISmartButton ownerBt)
	{
		ButtonAccelInfo[] accels = (this._customAccelInfos == null) ? ViewSettings.Instance.buttonAccelInfos : this._customAccelInfos;
		ButtonAccelInfo currAccel = accels[Mathf.Min(_phaseIdx, accels.Length - 1)];
		ButtonAccelInfo nextAccel = accels[Mathf.Min(_phaseIdx + 1, accels.Length - 1)];

		// loopTime마다 반복적으로 onPressing 이벤트를 발생
		if (Time.unscaledTime >= _lastFireTime + currAccel.loopTime)
		{
			_lastFireTime = Time.unscaledTime;
			onPressing(ownerBt, _seqNo, nextAccel.inc);
			_seqNo++;
		}

		// phaseTime이 지났으면 다음 phase로 전환
		if (Time.unscaledTime >= _lastPhaseTime + nextAccel.phaseTime)
		{
			_phaseIdx = Mathf.Min(accels.Length - 1, _phaseIdx + 1);
			_lastPhaseTime = Time.unscaledTime;
		}
	}
}
