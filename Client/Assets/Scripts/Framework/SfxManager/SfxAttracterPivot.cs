using UnityEngine;
using System.Collections;
using System.Collections.Generic;

public enum SfxAttracterPivotType
{

}
/// <summary>
/// SfxAttacter가 끌어당기는 목적지를 위한 피봇. 디자인시점에 UI에 구성해 놓으면 
/// 실행중에 3D공간상에 프로젝션되는 지점을 계산하여 SfxAttacter에게 제공한다.
/// (구현보류중)
/// </summary>
public class SfxAttracterPivot : MonoBehaviour
{
	public string _id;

	[System.NonSerialized]	public Vector3 pivot; // 이 gameObject의 3d상에 투영된 pivot

	public static Dictionary<string, SfxAttracterPivot> pivotMap = new Dictionary<string, SfxAttracterPivot>();

	Vector3 _prevCamPos;
	Quaternion _prevCamRot;
	int _prevTimeTick;

	void Awake()
	{
		pivotMap[_id] = this;
	}

	// Use this for initialization
	void Start () {
	
	}
	
	// Update is called once per frame
	void Update ()
	{
		// 여러 SfxAttracterPivot이 있어도 한번만 StaticUpdate호출
		if(_prevTimeTick != Time.frameCount)
		{
			_prevTimeTick = Time.frameCount;
			_StaticUpdate();
		}
		
	}

	void _StaticUpdate()
	{
		Camera cam = Camera.main;
		if (!cam)
			return;
		
		// 카메라 Transform이 변경될 때만 Pivot위치 재 계산
		Vector3 camPos = cam.transform.position;
		Quaternion camRot = cam.transform.rotation;
		if (_prevCamPos != camPos || _prevCamRot != camRot)
		{
			_prevCamPos = camPos;
			_prevCamRot = camRot;

			_Calculate3dPivot();
		}
	}

	void _Calculate3dPivot()
	{
		// UI공간에 배치된 본 gameObject의 위치를 3D공간의 
	}

	void OnDestroy()
	{
		if (pivotMap.ContainsKey(_id))
			pivotMap.Remove(_id);
	}
}
