using UnityEngine;
using UnityEngine.UI;

public class PopupRefillLives : BasePopup
{
	public Text textTime;

    public override void InitView()
    {
        //GameManager.instance.uiManager.coinView.InitView();
        //GameManager.instance.uiManager.coinView.ShowView();
    }

    public override void Start()
    {
        
    }

    public override void Update()
    {
        
    }

    public void MoreLivesByCoin()
    {
        HideView();
        AudioManager.instance.clickSound.Play();
        if(GameManager.instance.coinValue >= 150)
        {
            GameManager.instance.SubCoin(150);
            GameManager.instance.livesManager.GiveOneLife();
        }
        else
        {
            GameManager.instance.uiManager.moreCoinPopup.InitView();
            GameManager.instance.uiManager.moreCoinPopup.ShowView();
        }
    }

    public void MoreLivesByAds()
    {
        HideView();
        AudioManager.instance.clickSound.Play();
        WatchAds();
    }

    public override void HideView()
    {
        base.HideView();
        GameManager.instance.uiManager.coinView.ShowView();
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
        GameManager.instance.livesManager.GiveOneLife();
    }
}
