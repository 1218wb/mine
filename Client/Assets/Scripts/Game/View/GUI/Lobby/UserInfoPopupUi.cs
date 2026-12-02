using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace Game.View.GUI
{
	public class UserInfoPopupUi : UiCtrlT<UserInfoPopupUiParam>
	{
		UserInfoUi _entryUi;
		protected override void OnInit()
		{
			_entryUi = GetComponent<UserInfoUi>();
			_entryUi.Setup(_uiParam.Context);
		}
		protected override void OnClose()
		{
		}
	}

	
	public class UserInfoPopupUiParam : UiParam
	{
		public UserInfoUiContext Context;
	}
}
