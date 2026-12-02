using Engine.Framework;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace Application.Front
{
	public class Api
	{
		static bool _gotSettings;
		public static void StartUp()
		{
			Singleton<Schedulers.FrontSettingsScheduler>.Instance.Run(5, true, resultCtx =>
			{
				_gotSettings = true;

				if (((Schedulers.FrontSettingsScheduler.ResultContext)resultCtx).Iteration == 0)
				{
				}

			});
		}

		public static bool IsReady()
		{
			return _gotSettings;
		}

		static public void CleanUp()
		{

		}

		static ushort listen = 5880;

		public static void StartListeningClients()
		{
			Engine.Network.Api.Listen(listen, () => {

				var agent = new Application.Front.FrontTcpAgent();
				agent.Accept(listen);

			});
		}

		public static void StopListeningClients()
		{
			Engine.Network.Api.UnListen(listen);
		}
	}
}
