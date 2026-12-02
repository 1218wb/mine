using Engine.Framework;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace Application.Game
{
	public class UserLayer : Engine.Framework.Layer
	{
		bool _refreshCDBs;

		public void RefreshCDBs()
		{
			_refreshCDBs = true;
		}

		public override int OnUpdate(LayerUpdateTP tp)
		{
			if (_refreshCDBs)
			{
				_refreshCDBs = false;
				Basis.CDB.Api.ReloadAll();
				Console.WriteLine("Reload CDBs Completed.");
			}

			return base.OnUpdate(tp);
		}

	}
}
