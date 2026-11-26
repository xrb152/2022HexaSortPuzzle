using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

public class DailyItemView : MonoBehaviour
{
    public GameObject collectBtn;

    public enum REWARD_TYPE
    {
        GOLD,
        LIVES,
        HAMMER,
        MOVE,
        SHUFFLE
    }

    public REWARD_TYPE currentRewardType;

    public GameObject doneImage;

    public Text rewardvalueTxt;

    public int rewardValue;

    public int itemIndex;

    // Start is called before the first frame update
    void Start()
    {
        
    }

    // Update is called once per frame
    void Update()
    {
        
    }

    public void Collect()
    {
        long dailyKey = (long)(DateTime.Today.Subtract(new DateTime(2019, 1, 1))).TotalSeconds;
        PlayerPrefs.SetInt("Daily" + dailyKey.ToString() + itemIndex.ToString(), 1);
        GetReward();
        DisableItem();
    }

    public void CollectAds()
    {
        WatchAds();
    }

    public void InitItem()
    {
        if(currentRewardType == REWARD_TYPE.LIVES)
            rewardvalueTxt.text = "+ " + rewardValue.ToString() + " 秒";
        else
            rewardvalueTxt.text = rewardValue.ToString();
    }

    public void EnableItem()
    {
        collectBtn.SetActive(true);
        doneImage.SetActive(false);
    }

    public void DisableItem()
    {
        collectBtn.SetActive(false);
        doneImage.SetActive(true);
    }

    private void GetReward()
    {
        if (currentRewardType == REWARD_TYPE.GOLD)
        {
            GameManager.instance.AddCoin(rewardValue);
        }

        if (currentRewardType == REWARD_TYPE.HAMMER)
        {
            GameManager.instance.AddHammerBooster(rewardValue);
        }

        if (currentRewardType == REWARD_TYPE.MOVE)
        {
            GameManager.instance.AddMoveBooster(rewardValue);
        }

        if (currentRewardType == REWARD_TYPE.SHUFFLE)
        {
            GameManager.instance.AddShuffleBooster(rewardValue);
        }

        if (currentRewardType == REWARD_TYPE.LIVES)
        {
            GameManager.instance.livesManager.GiveInifinite(10);
        }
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
        AudioManager.instance.rewardDone.Play();
        long dailyKey = (long)(DateTime.Today.Subtract(new DateTime(2019, 1, 1))).TotalSeconds;
        PlayerPrefs.SetInt("Daily" + dailyKey.ToString() + itemIndex.ToString(), 1);
        GetReward();
        DisableItem();
    }
}
