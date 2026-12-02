using  Holoville.HOTween;
using Holoville.HOTween.Plugins;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class ChipsMovingTween2 : MonoBehaviour
{
	[Header("[사용할 칩 아이콘들]")]
	public UIWidget[] _chipIcons;

	//[Header("[칩아이콘을 복제할 대상 패널]")]
	//public UIPanel _targetPanel;

	[Header("[시작 지연 시간]")]
	//public int _emitCount = 1;
	public float _startDelay = 0;

	public bool _ignoreTimeScale = false;

	[Header("[방출 간격]")]
	public float _emitTermTime = 0.1f;
	[Header("[방출후 첫위치로 이동시간]")]
	public float _emitMoveTime = 0.5f;

	[Header("[방출 위치 및 반지름]")]
	public Transform _startPos;
	public float _emitRadiusMin;
	public float _emitRadiusMax;

	[Header("[방출 스케일 연출]")]
	public float _emitStartingScale = 2;
	public EaseType _emitScaleEaseType = EaseType.EaseOutExpo;

	[Header("[최종 목적지]")]
	public Transform _moveDestPos;
	public float _destRadius = 50;
	public float _moveDurTime = 2;
	public EaseType _moveEaseType = EaseType.Linear;

	[Header("[완료 콜백]")]
	public List<EventDelegate> OnFirstMoveFinished = new List<EventDelegate>();
	public List<EventDelegate> OnEveryMoveFinished = new List<EventDelegate>();
	public List<EventDelegate> OnLastMoveFinished = new List<EventDelegate>();

	[Header("[테스트 실행]")]
	public bool _doStart;

	public void DoStart()
	{
		enabled = true;
	
		FrUtil.SafeKill(_tweeners);
		StartCoroutine(startTween());
	}

	

	List<Tweener> _tweeners = new List<Tweener>();

	//List<UIWidget> _chips = new List<UIWidget>();

	// Use this for initialization
	void Start ()
	{
		Random.InitState(System.DateTime.Now.Millisecond);
		//if (_chips.Count != _emitCount)
		//	createChips();
		DoStart();
		
	}
	
	// Update is called once per frame
	void Update () {
		if(_doStart)
		{
			_doStart = false;
			DoStart();
		}
	}

	IEnumerator startTween()
	{
		if(_ignoreTimeScale)
			yield return new WaitForSecondsRealtime(_startDelay);
		else
			yield return new WaitForSeconds(_startDelay);

		if (_chipIcons.Length == 0)
			yield break;

		emitOne(_chipIcons[0], true, _chipIcons.Length== 1);

		for (int i = 1; i < _chipIcons.Length; i++)
		{
			yield return new WaitForSeconds(_emitTermTime);
			emitOne(_chipIcons[i], false, i== _chipIcons.Length - 1);
		}
	}

	void emitOne(UIWidget obj, bool isFirst, bool isLast)
	{
		UpdateType updateType = _ignoreTimeScale ? UpdateType.TimeScaleIndependentUpdate : UpdateType.Update;

		if(_startPos == null)
		{
			Debug.LogWarning("_startPos is null");
			return;
		}
		obj.SetActiveEx(true);
		float ang = Random.Range(0, Mathf.PI * 2);
		obj.transform.position = _startPos.position;
		float emitRadius = Random.Range(_emitRadiusMin, _emitRadiusMax);
		Vector3 emitTo = obj.transform.localPosition + new Vector3(Mathf.Sin(ang) * emitRadius, Mathf.Cos(ang) * emitRadius, 0);
		obj.transform.localRotation = Quaternion.Euler(new Vector3(0, 0, Random.Range(0, 360)));

		obj.alpha = 0;
		obj.transform.localScale = new Vector3(_emitStartingScale, _emitStartingScale, 1);

		_tweeners.Add(HOTween.To(obj.transform, _emitMoveTime, new TweenParms().Prop(@"localPosition", emitTo).Ease(_emitScaleEaseType).UpdateType(updateType)));
		_tweeners.Add(HOTween.To(obj.transform, _emitMoveTime, new TweenParms().Prop(@"localScale", Vector3.one).Ease(_emitScaleEaseType).UpdateType(updateType)));
		_tweeners.Add(HOTween.To(obj, _emitMoveTime, new TweenParms().Prop(@"alpha", 1.0f).Ease(_emitScaleEaseType).UpdateType(updateType).OnComplete(() =>
		{
			float ang2 = Random.Range(0, Mathf.PI * 2);
			float radius2 = Random.Range(0, _destRadius * UIRoot.list[0].transform.lossyScale.x);
			Vector3 destPos = _moveDestPos.position + new Vector3(Mathf.Sin(ang2) * radius2, Mathf.Cos(ang2) * radius2, 0);

			_tweeners.Add(HOTween.To(obj.transform, _moveDurTime, 
				new TweenParms().Prop("position", destPos).Ease(_moveEaseType).UpdateType(updateType).OnComplete(()=>
				{
					_tweeners.Add(HOTween.To(obj.transform, 0.2f, new TweenParms().Prop(@"localScale", new Vector3(3,3,1)).Ease(EaseType.Linear).UpdateType(updateType)));
					_tweeners.Add(HOTween.To(obj, 0.2f, new TweenParms().Prop(@"alpha", 0f).Ease(EaseType.Linear).UpdateType(updateType).OnComplete(() =>
					{
						if (isLast && OnLastMoveFinished != null)
							EventDelegate.Execute(OnLastMoveFinished);
					})));

					//obj.alpha = 0;
					if (OnEveryMoveFinished != null)
						EventDelegate.Execute(OnEveryMoveFinished);
					if (isFirst && OnFirstMoveFinished != null)
						EventDelegate.Execute(OnFirstMoveFinished);
				}
			)));

		})));

		
	}

	void OnDestroy()
	{
		FrUtil.SafeKill(_tweeners);
	}
}
