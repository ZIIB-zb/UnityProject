using GasNCar.Core;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class AdUse : MonoBehaviour
{
    private float timer = 0f;
    private float interval = 10f;

    void Update()
    {
        timer += Time.deltaTime;
        if (timer >= interval)
        {
            timer = 0f;
            //ChaPing();
        }
    }

    public void YinSi()
    {
        AdvertisingSystem.YinSiZhengCe();
    }

    public void UserAgr()
    {
        AdvertisingSystem.UserAgreement();
    }

    public void Quit()
    {
        AdvertisingSystem.ADShowQuit();
    }

    public void Logout()
    {
        AdvertisingSystem.Logout();
    }

    public void YuanShen()
    {
        AdvertisingSystem.ADShowNative();
    }

    public void ChaPing()
    {
        AdvertisingSystem.ADShowPop();
    }

    public void AwardCion()
    {
        AdvertisingSystem.ADShowAward("AddCion");
    }
    public void AwardRep()
    {
        AdvertisingSystem.ADShowAward("AddRep");
    }

    public void AddCion()
    {
        GameManager.Instance.Add100Gold();
    }
    public void AddRep()
    {
        GameManager.Instance.Add10Reputation();
    }
}