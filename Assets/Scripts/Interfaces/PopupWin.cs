using DG.Tweening;
using UnityEngine;
using UnityEngine.UI;
using System.Collections;

public class PopupWin : BasePopup
{
    public Text goalTxt;

    public Text currentLevelTxt;

    public Text rewardNonAdsTxt;

    public Text rewardWithAdsTxt;

    public Button nextBtn, x2ClaimBtn;

    private int rwValue;

    public override void InitView()
    {
        rwValue = 5 * GameManager.instance.levelIndex;
        goalTxt.text = GameManager.instance.boardGenerator.levelConfig.Goals[0].Target.ToString();
        currentLevelTxt.text = "第 " + GameManager.instance.levelIndex.ToString() + " 关";
        rewardNonAdsTxt.text = rwValue.ToString();
        rewardWithAdsTxt.text = (2 * rwValue).ToString();
    }

    public override void Start()
    {

    }

    public override void Update()
    {

    }

    public override void ShowView()
    {
        canvasGroup.alpha = 1.0f;
        canvasGroup.interactable = true;
        canvasGroup.blocksRaycasts = true;
        isShow = true;
        contentGroup.alpha = 0.0f;
        rootTrans.localScale = Vector3.one * 0.35f;

        rootTrans.DOScale(Vector3.one, 0.25f).SetEase(Ease.Linear).OnComplete(() =>
        {

            DOTween.To(() => contentGroup.alpha, x => contentGroup.alpha = x, 1.0f, 0.5f).SetDelay(0.35f).SetEase(Ease.Linear)
            .OnComplete(() =>
            {


            });

        });

    }

    public override void HideView()
    {
        AudioManager.instance.clickSound.Play();
        DOTween.To(() => canvasGroup.alpha, x => canvasGroup.alpha = x, 0.0f, 0.1f).SetEase(Ease.Linear)
           .OnComplete(() =>
           {

               canvasGroup.alpha = 0.0f;
               canvasGroup.interactable = false;
               canvasGroup.blocksRaycasts = false;
               isShow = false;
           });
    }

    public void NextLevel()
    {
        nextBtn.interactable = false;
        x2ClaimBtn.interactable = false;
        GameManager.instance.AddCoin(rwValue);
        StartCoroutine(NextGameIE());
    }

    public void ClaimX2()
    {
        WatchAds();
    }

    IEnumerator NextGameIE()
    {
        yield return new WaitForSeconds(1.5f);

        if (GameManager.instance.levelIndex >= 3)
            AdsControl.Instance.ShowInterstital();

        nextBtn.interactable = true;
        x2ClaimBtn.interactable = true;
        GameManager.instance.NextLevel();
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
        nextBtn.interactable = false;
        x2ClaimBtn.interactable = false;
        GameManager.instance.AddCoin(2 * rwValue);
        StartCoroutine(NextGameIE());
    }
}
