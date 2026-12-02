using  Holoville.HOTween;
using Holoville.HOTween.Plugins;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class ChipsMovingTween : MonoBehaviour
{
	[Header("[사용할 칩 아이콘들]")]
	public UIWidget[] _chipIcons;

	//[Header("[칩아이콘을 복제할 대상 패널]")]
	//public UIPanel _targetPanel;

	[Header("[지연 시간]")]
	//public int _emitCount = 1;
	public float _startDelay = 0;

	public bool _ignoreTimeScale = false;

	[Header("[방출 시간]")]
	//public int _emitCount = 1;
	public float _emitDurTime = 1;

	[Header("[방출 위치 및 반지름]")]
	public Transform _startingPos;
	public float _startingPosRadius;

	[Header("[Drop 연출]")]
	public float _dropTime = 0.5f;
	public float _dropFromScale = 2;
	public EaseType _dropEaseType = EaseType.EaseOutExpo;

	[System.Serializable]
	public class TransformPath
	{
		public Transform[] Path;
	}

	[Header("[이동 경로, 시간, 보간 타입]")]
	public TransformPath[] _movePath;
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

		for (int i = 0; i < _movePath.Length; i++)
		{
			Transform[] path = _movePath[i].Path;
			var vecPath = new Vector3[path.Length];
			for (int j = 0; j < path.Length; j++)
				vecPath[j] = path[j].transform.position;
			_vecPath.Add(vecPath);
		}
		FrUtil.SafeKill(_tweeners);
		StartCoroutine(startTween());
	}

	

	List<Tweener> _tweeners = new List<Tweener>();

	//List<UIWidget> _chips = new List<UIWidget>();
	List<Vector3[]> _vecPath = new List<Vector3[]>();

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

	void createChips()
	{
		//_chips.Clear();
		//for (int i = 0; i < _chipIcons.Length; i++)
		//{
		//	var iconTempl = _iconPool[Random.Range(0, _iconPool.Length)];
		//	GameObject go = NGUITools.AddChild(_targetPanel.gameObject, iconTempl.gameObject);
		//	var chip = go.GetComponent<UIWidget>();
		//	chip.transform.localRotation = Quaternion.Euler(new Vector3(0, 0, Random.Range(0, 360)));
		//	_chips.Add(chip);
		//	go.SetActiveEx(false);
		//}
	}

	IEnumerator startTween()
	{
		//if (_chips.Count != _emitCount)
		//	createChips();

		//if (_emitCount == 0)
		//	yield break;

		if(_ignoreTimeScale)
			yield return new WaitForSecondsRealtime(_startDelay);
		else
			yield return new WaitForSeconds(_startDelay);

		if (_chipIcons.Length == 0)
			yield break;

		int termCnt = _chipIcons.Length - 1;
		float emitTerm = (termCnt == 0) ? 0 : _emitDurTime / termCnt;
		
		emitOne(_chipIcons[0], true, _chipIcons.Length== 1);

		for (int i = 1; i < _chipIcons.Length; i++)
		{
			yield return new WaitForSeconds(emitTerm);
			emitOne(_chipIcons[i], false, i== _chipIcons.Length - 1);
		}
	}

	void emitOne(UIWidget obj, bool isFirst, bool isLast)
	{
		UpdateType updateType = _ignoreTimeScale ? UpdateType.TimeScaleIndependentUpdate : UpdateType.Update;

		obj.SetActiveEx(true);
		float ang = Random.Range(0, Mathf.PI * 2);
		obj.transform.position = _startingPos.position;
		obj.transform.localPosition = obj.transform.localPosition + new Vector3(Mathf.Sin(ang) * _startingPosRadius, Mathf.Cos(ang) * _startingPosRadius, 0);
		obj.transform.localRotation = Quaternion.Euler(new Vector3(0, 0, Random.Range(0, 360)));

		obj.alpha = 0;
		obj.transform.localScale = new Vector3(_dropFromScale, _dropFromScale, 1);

		_tweeners.Add(HOTween.To(obj.transform, _dropTime, new TweenParms().Prop(@"localScale", Vector3.one).Ease(_dropEaseType).UpdateType(updateType)));
		_tweeners.Add(HOTween.To(obj, _dropTime, new TweenParms().Prop(@"alpha", 1.0f).Ease(_dropEaseType).UpdateType(updateType).OnComplete(() =>
		{
			//tp.Loops(-1, LoopType.Restart);
			_tweeners.Add(HOTween.To(obj.transform, _moveDurTime, 
				new TweenParms().Prop("position", new PlugVector3Path(_vecPath[Random.Range(0, _vecPath.Count)], PathType.Curved)).Ease(_moveEaseType).UpdateType(updateType)/*.SpeedBased(true)*/.OnComplete(()=>
				{
					obj.alpha = 0;
					if (OnEveryMoveFinished != null)
						EventDelegate.Execute(OnEveryMoveFinished);
					if (isFirst && OnFirstMoveFinished != null)
						EventDelegate.Execute(OnFirstMoveFinished);
					if (isLast && OnLastMoveFinished != null)
						EventDelegate.Execute(OnLastMoveFinished);
				}
			)));

		})));

		
	}

	void OnDestroy()
	{
		FrUtil.SafeKill(_tweeners);
	}
}
