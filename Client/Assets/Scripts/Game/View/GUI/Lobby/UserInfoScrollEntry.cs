using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using UnityEngine;

namespace Game.View.GUI
{
	public class UserInfoScrollEntry : MonoBehaviour
	{
		public UserInfoUi _userInfoUi;
		public GameObject _waitingUi;
		public UIWidget _frameBtsRoot;

		public CallbackType OnClickPrevCb;
		public CallbackType OnClickNextCb;

		public void OnClickPrev()
		{
			OnClickPrevCb();
		}

		public void OnClickNext()
		{
			OnClickNextCb();
		}
	}
}
