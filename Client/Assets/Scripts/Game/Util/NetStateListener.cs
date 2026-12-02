using UnityEngine;
using System.Collections;
using System.Collections.Generic;

public class NetStateListener : MonoBehaviour
{
	void Awake()
	{
		//Networks.netBehaviours[0]._stateListener = this;
	}

	public List<EventDelegate> onLogin;
	public List<EventDelegate> onPrepare; // 안씀. fake
	public List<EventDelegate> onReady; // 안씀. fake
	public List<EventDelegate> onSocketWillOpen;
	public List<EventDelegate> onSocketOpen; // 안씀. fake
	public List<EventDelegate> onCreatePlayer; // 안씀. fake
	public List<EventDelegate> onError; // 안씀. fake

	
}
