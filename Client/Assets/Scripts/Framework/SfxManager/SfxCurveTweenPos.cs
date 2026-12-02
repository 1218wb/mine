using UnityEngine;
using System.Collections;

//[ExecuteInEditMode]
public class SfxCurveTweenPos : MonoBehaviour {

	public float _lerpT; // from, to 사이의 위치를 결정하기 위한 interpolation Time. (0 ~ 1) 범위를 가진다.

	public float _tweakSize;

	public int _resourceSlotForGoalPos = -1;

	Vector3 _tweak; // 진행방향의 직각방향의 offset 벡터

	Vector3 _fromPos;
	Vector3 _toPos;

	Transform _transform;

	void Start () {

		_transform = transform;

		Init();
	}


	void Init()
	{
		if (_transform == null)
			_transform = transform;

		_fromPos = _transform.position;
		if (_resourceSlotForGoalPos != -1)
		{
			Sfx cont = SfxUtil.GetOwnerSfx(_transform);
			if (cont != null)
			{
				SfxPositionParam param = cont.GetParamSlot(_resourceSlotForGoalPos).GetOuterObj(true) as SfxPositionParam;
				if (param != null)
				{
					_toPos = param.pos;
#if UNITY_EDITOR
					GameObject goalObjForSfxTest = cont.GetParamSlot(_resourceSlotForGoalPos).GetOuterObj(true) as GameObject;
					if (goalObjForSfxTest != null)
						_toPos = goalObjForSfxTest.transform.position;
#endif
				}
			}
		}

		// 진행방향의 직
		Vector3 dirTo = (_toPos - _fromPos);
		dirTo.Normalize();

		// Tweak벡터를 얻기 위한  up벡터 결정. dirTo가 Vector3.up과 거의 일치하면 Vector3.forword를 up벡터로 선정한다.
		Vector3 up = (Vector3.Dot(dirTo, Vector3.up) < 0.01f) ? Vector3.forward : Vector3.up;

		// 1차 Tweak벡터를 얻음.
		Vector3 tweakVec = Vector3.Cross(up, dirTo);
		tweakVec.Normalize();
		tweakVec *= _tweakSize;

		// 랜덤한 tweak방향을 결정하여 최종 tweak벡터 지정.
		float randTweakAngle = (float)new System.Random().Next(360);
		Quaternion qRot = Quaternion.AngleAxis(randTweakAngle, dirTo);
		_tweak = qRot * tweakVec;

		
	}

	//#if UNITY_EDITOR
	//void UpdateInEditMode()
	//{
	//	// 편의기능. 에디트모드에서 테스트가 용이하게 lerpT가 0인 경우, 랜덤요소를 재 초기화 해준다.
	//	if (_lerpT == 0f)
	//		Init();

	//	Update();
	//}
	//#endif

	void Update ()
	{
		Vector3 pos0 = Vector3.Lerp(_fromPos, _toPos, _lerpT);

		// _tweak벡터 적용강도를 sin함수로 지정해본다.
		Vector3 pos = pos0 +_tweak * Mathf.Sin(Mathf.PI * _lerpT);
		_transform.position = pos;
	}

	public Sfx GetOwnerContainer()
	{
		// 자신이 소속된 SfxCotnainer를 리턴
		Transform t = transform.parent;
		while (t != null)
		{
			Sfx cont = t.GetComponent<Sfx>();
			if (cont)
				return cont;
			t = t.parent;
		}
		return null;
	}

}
