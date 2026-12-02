using System;
using System.Runtime.InteropServices;

public class ReplayKit {

    public static bool recordingAvailable
    {
        get {
            #if UNITY_IOS
            return UnityEngine.Apple.ReplayKit.ReplayKit.recordingAvailable;
            #else
            return false;
            #endif
        }
    }

    public static bool availableReplayKit
    {
        get
        {
            #if UNITY_IOS
            return UnityEngine.Apple.ReplayKit.ReplayKit.APIAvailable;
            #else
            return false;
            #endif
        }
    }

    public static string lastError
    {
        get {
            #if UNITY_IOS
            return UnityEngine.Apple.ReplayKit.ReplayKit.lastError;
            #else
            return "";
            #endif
        }
    }

    public static void StartRecording(bool enableMicrophone = false)
    {
        #if UNITY_IOS
        UnityEngine.Apple.ReplayKit.ReplayKit.StartRecording(enableMicrophone ? true : false);
        #endif
    }

    public static void StopRecording()
    {
        #if UNITY_IOS
        UnityEngine.Apple.ReplayKit.ReplayKit.StopRecording();
        #endif
    }

    public static bool isRecording
    {
        get {
            bool recording = false;
            #if UNITY_IOS
            recording = UnityEngine.Apple.ReplayKit.ReplayKit.isRecording;
            #endif
            return recording;
        }
    }


    public static void Preview()
    {
        #if UNITY_IOS
        UnityEngine.Apple.ReplayKit.ReplayKit.Preview();
        #endif
    }

    public static void Discard()
    {
        #if UNITY_IOS
        UnityEngine.Apple.ReplayKit.ReplayKit.Discard();
        #endif
    }
}
