using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class AdvertisingSystem
{


    /// <summary>
    /// 插屏
    /// </summary>
    public static void ADShowTable()
    {
        Debug.Log("ADShowTable");
#if UNITY_ANDROID && !UNITY_EDITOR
        try
        {
            using (AndroidJavaClass jc = new AndroidJavaClass("com.unity3d.player.UnityPlayer"))
            {
                using (AndroidJavaObject jo = jc.GetStatic<AndroidJavaObject>("currentActivity"))
                {
                    jo.Call("ADShowTable");
                }
            }
        }
        catch (System.Exception e)
        {

        }
#endif
    }
    /// <summary>
    /// 切换场景原生广告
    /// </summary>
    public static void ADShowSceneNative()
    {
        Debug.Log("ADShowSceneNative");
#if UNITY_ANDROID && !UNITY_EDITOR
        try
        {
            using (AndroidJavaClass jc = new AndroidJavaClass("com.unity3d.player.UnityPlayer"))
            {
                using (AndroidJavaObject jo = jc.GetStatic<AndroidJavaObject>("currentActivity"))
                {
                    jo.Call("ADShowSceneNative");
                }
            }
        }
        catch (System.Exception e)
        {

        }
#endif
    }
    /// <summary>
    /// 原生广告
    /// </summary>
    public static void ADShowNative()
    {
        Debug.Log("ADShowNative");
#if UNITY_ANDROID && !UNITY_EDITOR
        try
        {
            using (AndroidJavaClass jc = new AndroidJavaClass("com.unity3d.player.UnityPlayer"))
            {
                using (AndroidJavaObject jo = jc.GetStatic<AndroidJavaObject>("currentActivity"))
                {
                    jo.Call("ADShowNative");
                }
            }
        }
        catch (System.Exception e)
        {

        }
#endif
    }

    public static void ADShowPop()
    {
        Debug.Log("ADShowPop");
#if UNITY_ANDROID && !UNITY_EDITOR
        try
        {
            using (AndroidJavaClass jc = new AndroidJavaClass("com.unity3d.player.UnityPlayer"))
            {
                using (AndroidJavaObject jo = jc.GetStatic<AndroidJavaObject>("currentActivity"))
                {
                    jo.Call("ADShowPop");
                }
            }
        }
        catch (System.Exception e)
        {

        }
#endif
    }

    /// <summary>
    /// 原生延迟回调
    /// </summary>
    public static void ADShowCpVideoAd()
    {
        Debug.Log("ADShowCpVideoAd");
#if UNITY_ANDROID && !UNITY_EDITOR
        try
        {
            using (AndroidJavaClass jc = new AndroidJavaClass("com.unity3d.player.UnityPlayer"))
            {
                using (AndroidJavaObject jo = jc.GetStatic<AndroidJavaObject>("currentActivity"))
                {
                    jo.Call("ShowCpVideoAd");
                }
            }
        }
        catch (System.Exception e)
        {

        }
#endif
    }
    /// <summary>
    /// 退出
    /// </summary>
    public static void ADShowQuit()
    {
        Debug.Log("ADShowQuit");
#if UNITY_ANDROID && !UNITY_EDITOR
        try
        {
           using (AndroidJavaClass jc = new AndroidJavaClass("com.unity3d.player.UnityPlayer"))
            {
                using (AndroidJavaObject jo = jc.GetStatic<AndroidJavaObject>("currentActivity"))
                {
                    jo.Call("ADShowQuit");
                }
            }
        }
        catch (System.Exception e)
        {

        }
#endif
    }
    /// <summary>
    /// 更多精彩
    /// </summary>
    public static void ADShowMoreExciting()
    {
        Debug.Log("ADShowMoreExciting");

#if UNITY_ANDROID && !UNITY_EDITOR
        try
        {
           using (AndroidJavaClass jc = new AndroidJavaClass("com.unity3d.player.UnityPlayer"))
            {
                using (AndroidJavaObject jo = jc.GetStatic<AndroidJavaObject>("currentActivity"))
                {
                    jo.Call("ADShowMoreExciting");
                }
            }
        }
        catch (System.Exception e)
        {

        }
#endif
    }
    public static void ADShowMobileType()
    {
        Debug.Log("ADShowMobileType");

#if UNITY_ANDROID && !UNITY_EDITOR
        try
        {
           using (AndroidJavaClass jc = new AndroidJavaClass("com.unity3d.player.UnityPlayer"))
            {
                using (AndroidJavaObject jo = jc.GetStatic<AndroidJavaObject>("currentActivity"))
                {
                    jo.Call("ADShowMobileType");
                }
            }
        }
        catch (System.Exception e)
        {

        }
#endif

    }
    public static void ADShowAward(string award)
    {
        Debug.Log("ADShowAward:" + award);
#if UNITY_ANDROID && !UNITY_EDITOR
        try
        {
           using (AndroidJavaClass jc = new AndroidJavaClass("com.unity3d.player.UnityPlayer"))
            {
                using (AndroidJavaObject jo = jc.GetStatic<AndroidJavaObject>("currentActivity"))
                {
                    jo.Call("ADShowAward",award);
                }
            }
        }
        catch (System.Exception e)
        {

        }
#endif
    }

    public static void YinSiZhengCe()
    {
        Debug.Log("ADYinSiZhengCe");

#if UNITY_ANDROID && !UNITY_EDITOR
        try
        {
           using (AndroidJavaClass jc = new AndroidJavaClass("com.unity3d.player.UnityPlayer"))
            {
                using (AndroidJavaObject jo = jc.GetStatic<AndroidJavaObject>("currentActivity"))
                {
                    jo.Call("ADYinSiZhengCe");
                }
            }
        }
        catch (System.Exception e)
        {

        }
#endif
    }
    public static void UserAgreement()
    {
        Debug.Log("UserAgreement");
#if UNITY_ANDROID && !UNITY_EDITOR
        try
        {
           using (AndroidJavaClass jc = new AndroidJavaClass("com.unity3d.player.UnityPlayer"))
            {
                using (AndroidJavaObject jo = jc.GetStatic<AndroidJavaObject>("currentActivity"))
                {
                    jo.Call("UserAgreement");
                }
            }
        }
        catch (System.Exception e)
        {

        }
#endif
    }
    public static void Logout()
    {
        Debug.Log("ADLogout");

#if UNITY_ANDROID && !UNITY_EDITOR
        try
        {
           using (AndroidJavaClass jc = new AndroidJavaClass("com.unity3d.player.UnityPlayer"))
            {
                using (AndroidJavaObject jo = jc.GetStatic<AndroidJavaObject>("currentActivity"))
                {
                    jo.Call("ADLogout");
                }
            }
        }
        catch (System.Exception e)
        {

        }
#endif
    }
    public static void ADShowNativeInTime()
    {
        Debug.Log("ADShowNativeInTime");
#if UNITY_ANDROID && !UNITY_EDITOR
        try
        {
            using (AndroidJavaClass jc = new AndroidJavaClass("com.unity3d.player.UnityPlayer"))
            {
                using (AndroidJavaObject jo = jc.GetStatic<AndroidJavaObject>("currentActivity"))
                {
                    jo.Call("ADShowNativeInTime");
                }
            }
        }
        catch (System.Exception e)
        {

        }
#endif
    }
}
