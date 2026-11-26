using UnityEngine;

/// <summary>
/// 广告门面（精简版）。
/// 只保留「去广告」状态与插屏转发；激励视频 / 插屏统一走 AdManager（抖音小游戏）。
/// AdMob 与 Unity Ads 已从项目移除。
/// </summary>
public class AdsControl : MonoBehaviour
{
    private static AdsControl instance;

    public static AdsControl Instance
    {
        get
        {
            if (instance == null)
            {
                instance = FindObjectOfType<AdsControl>();
            }

            return instance;
        }
    }

    private void Awake()
    {
        if (FindObjectsOfType(typeof(AdsControl)).Length > 1)
        {
            Destroy(gameObject);
            return;
        }

        instance = this;
        DontDestroyOnLoad(gameObject);
    }

    /// <summary>
    /// 播放插屏广告（转发到抖音广告平台）。
    /// </summary>
    public void ShowInterstital()
    {
        if (IsRemoveAds())
            return;

        AdManager adManager = AdManager.Instance;
        if (adManager == null)
        {
            Debug.LogWarning("[广告] AdManager 未初始化，无法播放插屏");
            return;
        }

        adManager.ShowInterstitialAd();
    }

    /// <summary>
    /// 购买去广告后调用：记录状态，后续不再展示插屏。
    /// </summary>
    public void RemoveAds()
    {
        PlayerPrefs.SetInt("removeAds", 1);
    }

    public bool IsRemoveAds()
    {
        return PlayerPrefs.HasKey("removeAds") && PlayerPrefs.GetInt("removeAds") == 1;
    }
}
