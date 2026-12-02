using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace Game.View.GUI.Util
{
	public class UiUtil
	{
		/// <summary>
		/// UIScrollView의 컨텐츠가 채워지기 전 호출 
		/// </summary>
		public static void BeginScrollViewContent(UIScrollView scrollView)
		{
			if (scrollView == null)
				return;
			// scrollView상위에 있는 해상도 대응 장치인 'UIListViewFrame'가 이 시점에 이미 초기화되었는지 사실 결정할 수 없다.
			// 따라서 직접 확인사살해야 한다.
			UIListViewFrame lvf = NGUITools.FindInParents<UIListViewFrame>(scrollView.transform);
			if (lvf != null)
				lvf.Init();

			// UIScrollView에 컨텐츠가 채워지기 전후로 호출되어야 하는 method.
			scrollView.ResetPosition();
		}

		// UIScrollView의 컨텐츠가 채워진 후 호출
		public static void EndScrollViewContent(UIScrollView scrollView)
		{
			if (scrollView == null)
				return;
			// UIScrollView에 컨텐츠가 채워지기 전후로 호출되어야 하는 method.
			scrollView.ResetPosition();

		}

	}
}
