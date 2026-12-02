using UnityEngine;

public partial class NetworkManager {

	public partial class Tcp
	{
		internal void Update(float interval)
        {

            lock (this)
            {

                if (this.State == States.Close)
                {
                    return;
                }

                if (this.State == States.Idle)
                {

                    return;
                }

                if (this.State == States.Connecting)
                {
//#if !UNITY_IOS
                    nowWating += interval;

                    if (nowWating > NetworkManager.RequestTimeOut.TotalSeconds && !DeveloperConfig.Instance.network.bluntMode)
                    {
						Debug.Log("<color=white>[NET]TCP Connecting Timeout.</color>");
						nowWating = 0;
                        Maintenance++;
                        Disconnect();
                    }
//#endif
                    return;
                }


                if (this.State == States.Auth)
                {
                    nowWating += interval;
                    if (nowWating > NetworkManager.RequestTimeOut.TotalSeconds && !DeveloperConfig.Instance.network.bluntMode)
                    {
						Debug.Log("<color=white>[NET]TCP Auth Timeout.</color>");

						nowWating = 0;
                        Maintenance++;

                        Disconnect();
                    }

                    return;
                }
            }

        }
	}

}
