using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace Game.View.GUI
{

	public class RankingEntryUi : UIListEntry
	{
		public UITexture _portrait;
		public UILabel _score;
		public UILabel _rank;
		public UILabel _name;
		public UISprite _myFrame;
		public UISprite _splitter;
		public UILabel _prize; // UI가 확장되었을 때만.
		public UILabel _prizeRatio; // UI가 확장되었을 때만.
		public UIWidget _expansionRoot;
		public Transform _centerPos;
		[Header("확장영역 접힐 때 Anchor값")]
		public float _expansionPos0 = -400;
		[Header("확장영역 펼칠 때 Anchor값")]
		public float _expansionPos1 = -200;

		int _promoteType = -1; // 최적화
		long _portraitNo;

		public int PlayerUid { get; set; }
		public long Score { get; private set; }

		public void SetExpansionPosFactor(float ratio)
		{
			float val = Mathf.Lerp(_expansionPos0, _expansionPos1, ratio);
			_expansionRoot.leftAnchor.absolute = Mathf.RoundToInt(val);
		}

		private void Awake()
		{
		}

		public void Setup(int playerUid, string name, long portraitNoOrFbUserId, bool isMe, long score, int rank, int promoteType)
		{
			this.PlayerUid = playerUid;
			this.Score = score;
			_portraitNo = portraitNoOrFbUserId;

			_name.text = isMe ? "YOU" : name;
			_myFrame.SetActiveEx(isMe);
			_name.customBold = isMe;

			_splitter.SetActiveEx(!isMe);

			SetPromoteColor(promoteType, isMe);
			
			PortraitTextureCache.Instance.OnPortraitLoad -= onPortraitLoad;
			PortraitTextureCache.Instance.OnPortraitLoad += onPortraitLoad;

			SetPortrait(portraitNoOrFbUserId);
			
			_score.text = $"{I18N.ToMoneyStringKMBT(score)} pts.";
			SetRank(rank);
		}

		public void SetRank(int rank)
		{
			_rank.text = rank.ToString();
		}

		public void SetPortrait(long portraitNoOrFbUserId)
		{
			_portraitNo = portraitNoOrFbUserId;
			var tex = PortraitTextureCache.Instance.LoadPortraitAsync(portraitNoOrFbUserId, false);
			_portrait.mainTexture = tex;
		}

		// 0: Green, 1:Yellow, 2:Red
		public void SetPromoteColor(int type, bool isMe)
		{
			if (isMe && _myFrame)
				//_myFrame.spriteName = type == 0 ? "Ranking_Bar_Green" : type == 1 ? "Ranking_Bar_Orange" : "Ranking_Bar_Red";
				_myFrame.color = type == 0 ? ViewSettings.Instance.Common.LeagueTierPromoteColor : type == 1 ? ViewSettings.Instance.Common.LeagueTierKeepColor : ViewSettings.Instance.Common.LeagueTierRelegateColor;

			if (_promoteType != type)
			{
				_promoteType = type;
				_splitter.spriteName = type == 0 ? "Raking_Mark_Adv" : type == 1 ? "Ranking_Mark_Safe" : "Ranking_Mark_Demo";
			}
		}

		void OnDestroy()
		{
			PortraitTextureCache.Instance.OnPortraitLoad -= onPortraitLoad;
		}

		void onPortraitLoad(long fbUserId, Texture2D tex, bool bigSize)
		{
			if(_portraitNo == fbUserId)
				_portrait.mainTexture = tex;
		}

		public void MoveDepth(int depth)
		{
			UIWidget[] widgets = GetComponentsInChildren<UIWidget>(true);
			foreach (var w in widgets)
				w.depth += depth;
		}

		public Transform GetCenterTransform()
		{
			return _centerPos == null ? transform : _centerPos;
		}
	}

}