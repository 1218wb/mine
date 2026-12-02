using UnityEngine;
using System.Collections;
using System.Collections.Generic;

[ExecuteInEditMode]
[RequireComponent(typeof(UISprite))]
public class UICustomSpriteAnimation : MonoBehaviour
{
    public int frameIndex = 0;
	[HideInInspector] [SerializeField] protected float mInitialDelay = 0;
	[HideInInspector][SerializeField]protected int mFPS = 30;
    [HideInInspector][SerializeField]protected bool mSnap = true;
    [HideInInspector][SerializeField]protected bool mLoop = true;

    protected UISprite mSprite;
    protected float mDelta = 0f;
    protected bool mActive = true;

	public string[] customAniNames;

    public int framesPerSecond { get { return mFPS; } set { mFPS = value; } }
	public int _frameCnt; // 총 프레임 수

	[System.Serializable]
	public class FrameNode
	{
		public int frameNo;
		public string spriteName;
	}

	public FrameNode[] _frameNodes; // 변화가 있는 프레임 정보만 포함하고 있다.


	bool _customAniEnabel = true;

	int _prevFrameNoIdx = 0;
	float _firstLoopDelayTimer = 0;

    public void Start()
    {
        if (mSprite == null) 
            mSprite = GetComponent<UISprite>();
		_firstLoopDelayTimer = mInitialDelay;
	}

	public bool Convert()
	{
		if (!customAniNames.IsNullOrEmpty())
		{
			List<FrameNode> frameNodes = new List<FrameNode>();
			string currName = customAniNames[0];
			frameNodes.Add(new FrameNode() { frameNo = 0, spriteName = currName });

			for (int i = 1; i < customAniNames.Length; i++)
			{
				if (currName != customAniNames[i])
				{
					frameNodes.Add(new FrameNode() { frameNo = i, spriteName = customAniNames[i] });
					currName = customAniNames[i];
				}
			}

			_frameCnt = customAniNames.Length;
			_frameNodes = frameNodes.ToArray();

			customAniNames = null;
			Debug.Log("UICustomSpriteAnim Converted.");
			return true;
		}
		return false;
	}

	public void CustomAniStop()
	{
		mActive = false;
		_customAniEnabel = false;
	}

	public void CustomAniPlay()
	{
		_customAniEnabel = true;
		this.mSnap = false;
        CustomResetToBeginning();
	}

    public void CustomResetToBeginning()
    {
        mActive = true;

        if (mSprite != null && customAniNames.Length > 0)
        {
            mSprite.spriteName = customAniNames[0];
            if (mSnap) mSprite.MakePixelPerfect();
        }
    }

	void Update()
	{
		if (!mActive && !_customAniEnabel)
			return;

		if (!_customAniEnabel)
		{
			//mSprite.spriteName = customAniNames[0];
			if (!_frameNodes.IsNullOrEmpty() && _frameNodes[0] != null)
				mSprite.spriteName = _frameNodes[0].spriteName;
			return;
		}
		
		if (mActive && !_frameNodes.IsNullOrEmpty() && Application.isPlaying && mFPS > 0)
		{
			float deltaTime = Time.deltaTime;
			if (deltaTime > 0.1f) // 너무 시간을 크게 건너뛰지 않게.
				deltaTime = 0.1f;

			
			if (_firstLoopDelayTimer > 0)
			{
				_firstLoopDelayTimer -= deltaTime;
				if (_firstLoopDelayTimer > 0)
					mDelta = 0;
				else
					mDelta += -_firstLoopDelayTimer;
			}
			else
			{
				mDelta += deltaTime;
			}

			float rate = 1f / mFPS;
			if (rate < mDelta)
			{
				mDelta = (rate > 0f) ? mDelta - rate : 0f;
				if (++frameIndex >= _frameCnt)
				{
					frameIndex = 0;
					mActive = mLoop;
				}
				if (mActive)
				{
					int idx = _GetNextFrameIdx(frameIndex);
					_prevFrameNoIdx = idx;

					mSprite.spriteName = _frameNodes[idx].spriteName;
				}
			}
		}
	}

	int _GetNextFrameIdx(int tick)
	{
		if (_frameNodes.Length <= _prevFrameNoIdx)
			return 0;

		if(_frameNodes[_prevFrameNoIdx].frameNo == tick)
		{
			return _prevFrameNoIdx;
		}
		else if (_frameNodes[_prevFrameNoIdx].frameNo < tick)
		{
			// 주어진 tick보다 값이 커지는 지점을 찾는다.
			for (int i = _prevFrameNoIdx + 1; i < _frameNodes.Length; i++)
				if (_frameNodes[i].frameNo > tick)
					return i - 1;
			return _frameNodes.Length - 1;
		}
		else // _frameNodes[_prevFrameNoIdx].tick > tick 인 경우
		{
			for (int i = 0; i < _frameNodes.Length; i++)
				if (_frameNodes[i].frameNo > tick)
					return i - 1;
			return _frameNodes.Length - 1;
		}
	}

}
