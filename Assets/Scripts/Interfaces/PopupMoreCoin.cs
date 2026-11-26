using UnityEngine;
using UnityEngine.UI;
using System;
using System.Collections;

public class PopupMoreCoin : BasePopup
{
    public Button openShopBtn, moreCoinBtn;

    public override void Start()
    {
        
    }

    public override void Update()
    {
        
    }

    public override void InitView()
    {
        
    }

    public void OpenShop()
    {
        AudioManager.instance.clickSound.Play();
        HideView();
        GameManager.instance.uiManager.shopPopup.ShowView();
    }

    public void MoreCoins()
    {
        AudioManager.instance.clickSound.Play();
        WatchAds();
    }


    public void WatchAds()
    {
        AudioManager.instance.clickSound.Play();
        AdManager adManager = AdManager.Instance;
        if (adManager == null)
        {
            Debug.LogWarning("[广告] AdManager 未初始化，无法播放激励视频");
            return;
        }
        adManager.ShowRewardedVideoAd(EarnReward, OnAdFailed);
    }

    private void OnAdFailed(string message)
    {
        Debug.LogWarning($"[广告] 激励视频播放失败：{message}");
    }

    public void EarnReward()
    {
        HideView();
        GameManager.instance.uiManager.coinView.InitView();
        GameManager.instance.uiManager.coinView.ShowView();
        GameManager.instance.AddCoin(50);
    }
}
