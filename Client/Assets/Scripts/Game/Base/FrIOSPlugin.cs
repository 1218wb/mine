using UnityEngine;
using System;
using System.IO;
using System.Collections;
using System.Collections.Generic;
using System.Runtime.InteropServices;
using AOT;

#if UNITY_EDITOR || UNITY_IOS 
using LocalNotification = UnityEngine.iOS.LocalNotification;
#endif

public class FrIOSPlugin : MonoBehaviour
{
    private const string PushId = "PushId";

    static FrIOSPlugin _instance;

    public static FrIOSPlugin Instance
    {
        get
        {
            if (_instance == null)
            {
                GameObject frIOSPlugin = GameObject.Find("FrIOSPlugin");
                if (frIOSPlugin == null)
                {
                    frIOSPlugin = new GameObject(@"FrIOSPlugin");
                    DontDestroyOnLoad(frIOSPlugin);
                    frIOSPlugin.AddComponent<FrIOSPlugin>();
                }

                _instance = frIOSPlugin.GetComponent<FrIOSPlugin>();

            }

            return _instance;
        }
    }

    void Awake()
    {
        DontDestroyOnLoad(this);
    }


    public void DebugLog(string str)
    {
        Debug.Log("[test]" + str);
    }

    public void DeviceLog(string str)
    {
#if UNITY_IOS
		_debugSysLog(str);
#endif

    }
}