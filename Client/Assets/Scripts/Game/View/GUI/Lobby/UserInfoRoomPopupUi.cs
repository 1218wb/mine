using System.Collections;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using UnityEngine;

namespace Game.View.GUI
{
	public class UserInfoRoomPopupUi : UiCtrlT<UserInfoRoomPopupUiParam>
	{
		public UserInfoScrollEntry[] _entryUis;
		public UICenterOnChild _centerOnChild;
		//bool _uiTest;

		bool _isFirstCentering = true;
		GameObject _curCentered;
		int _curPosition;

		protected override void OnTest()
		{
			//_uiTest = true;
			_uiParam = new UserInfoRoomPopupUiParam();
		}
		protected override void OnInit()
		{
			_centerOnChild.onCenter = onCenter;

			_supressPopupCollider = true;

			//_entryUis[0]._userInfoUi.GetComponent<UIWidget>().alpha = 0;
			//_entryUis[1]._userInfoUi.SetActiveEx(false);//.GetComponent<UserInfoUi>().Setup(_uiParam.Context);
			//_entryUis[2]._userInfoUi.SetActiveEx(false);

			foreach (var entry in _entryUis)
			{
				entry._userInfoUi.GetComponent<UIWidget>().alpha = 0;
				entry._waitingUi.SetActiveEx(false);
				entry._frameBtsRoot.alpha = 0;
				entry.OnClickNextCb = OnClickNext;
				entry.OnClickPrevCb = OnClickPrev;
			}
		}

		protected override void OnClose()
		{
		}

		void OnClickPrev()
		{
			callRecenter(true);
		}

		void OnClickNext()
		{
			callRecenter(false);
		}

		void callRecenter(bool prev)
		{
			int curIdx = getEntryIdx(_curCentered);
			if (curIdx == -1)
				return;
			//var closest = (_centerOnChild.GetComponent<UIWrapContent>() == null) ? _centerOnChild.transform.GetChild([list.Count - 1] : list[0];
			var closest = _centerOnChild.transform.GetChild(prev ? (curIdx==0?2:curIdx-1) : (curIdx==2?0:curIdx+1));
			_centerOnChild.CenterOn(closest);
		}

		int getEntryIdx(GameObject go)
		{
			return _entryUis.IndexOf(go.GetComponent<UserInfoScrollEntry>());
		}

		void onCenter(GameObject centeredObject)
		{
			if (_isFirstCentering)
			{
				_isFirstCentering = false;
				_curCentered = centeredObject;
				_curPosition = _uiParam.CurPosition;

				var entry = _curCentered.GetComponent<UserInfoScrollEntry>();
				entry._userInfoUi.Setup(_uiParam.Context);
				entry._userInfoUi.GetComponent<UIWidget>().alpha = 1;
				entry._frameBtsRoot.alpha = 1;
				return;
			}

			if (_curCentered == centeredObject)
				return;

			int oldIdx = getEntryIdx(_curCentered);
			int newIdx = getEntryIdx(centeredObject);
			bool isNext = (oldIdx + 1) % 3 == newIdx;
			Debug.Log("<color=white> Scroll Is Next:" + isNext + "</color>");
			_curCentered = centeredObject;

			foreach (var entry in _entryUis)
			{
				// ScrollView 드래깅을 끈다.
				entry.GetComponent<UIDragScrollView>().enabled = false;
				if (entry.gameObject == centeredObject)
				{
					entry._waitingUi.SetActiveEx(true);
					entry._frameBtsRoot.GetComponent<TweenAlpha>().PlayForward();
					SendWait(entry, !isNext);
				}
				else
				{
					entry._userInfoUi.GetComponent<TweenAlpha>().PlayReverse();
					entry._frameBtsRoot.GetComponent<TweenAlpha>().PlayReverse();
					entry._waitingUi.SetActiveEx(false);
				}

			}
			
		}

		void SendWait(UserInfoScrollEntry target, bool isPrev)
		{
			var posAndPlayerId = _uiParam.OnGetPrevNextPlayerId(_curPosition, isPrev);
			int newPosition = posAndPlayerId.Key;
			int newPlayerId = posAndPlayerId.Value;
			ViewHelper.GetUserInfoUiContextDefered(newPlayerId, false, context =>
			{
				_curPosition = newPosition;
				target._waitingUi.SetActiveEx(false);
				target._userInfoUi.Setup(context);
				target._userInfoUi.GetComponent<TweenAlpha>().PlayForward();

				// ScrollView 드래깅을 켠다.
				foreach (var entry in _entryUis)
					entry.GetComponent<UIDragScrollView>().enabled = true;
			});
			
			
		}
	}

	public delegate KeyValuePair<int, int> GetPrevNextPlayerIdCb(int curPosition, bool isPrev);


	public class UserInfoRoomPopupUiParam : UiParam
	{
		public UserInfoUiContext Context;
		public int CurPosition;
		public GetPrevNextPlayerIdCb OnGetPrevNextPlayerId;
	}
}
