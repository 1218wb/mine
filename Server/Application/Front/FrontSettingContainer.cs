using Basis.Data;
using Basis.Data.Models;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace Application.Front
{
	public class FrontSettingContainer
	{
		public static FrontSettingContainer Instance;

		public List<Snippet> Snippets = new List<Snippet>();
		public ModTimeCollection ModTimes = new ModTimeCollection();

		//public Snippet MaintSetting = null;
		public MaintenanceStatus MaintStatus = null;

		// 클라이언트 다운로드 URL
		public string ClientUrlForGoogleStore = string.Empty;
		public string ClientUrlForAppleStore = string.Empty;

		// 버전 큰 순으로 정렬.
		public List<VersionDef> VersionDefs = new List<VersionDef>();

		public List<ServerDef> ServerDefs = new List<ServerDef>();

		public Dictionary<string, WhiteUser> WhiteUsers = new Dictionary<string, WhiteUser>();

		public FrontSettingContainer()
		{
			//for (int i = 1; i < Snippets.Length; i++)
			//	Snippets[i] = new Snippet() { Id = i, Data = "{}", TimeVal = new DateTime(0) };
			Instance = this;
		}
	}
}

