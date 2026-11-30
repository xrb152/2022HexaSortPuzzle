using System;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// 激励广告弹窗
/// </summary>
public class AdConfirm : MonoBehaviour
{
    private static AdConfirm instance;

    [SerializeField] private Button btnClose;
    [SerializeField] private Button btnConfirm;
    private Action onCompleted;

    public static void Show(Action callBack)
    {
        if (callBack == null)
        {
            // 场景里如果有按钮直接 SetActive 这个弹窗，就绕过了 Show()，onCompleted 会是空的，
            // 表现为「广告看完了但什么都没发」。这里提前报出来，方便定位。
            Debug.LogError("[广告] AdConfirm.Show 没有传发奖回调，看完广告不会发放任何奖励");
        }

        if (instance == null)
        {
            // 加载 AdConfirm 预制体
            GameObject prefab = Resources.Load<GameObject>("AdConfirm");
            if (prefab == null)
            {
                Debug.LogError("AdConfirm 预制体未找到，请确保其位于 Resources 文件夹中。");
                return;
            }

            // 实例化 AdConfirm
            GameObject adConfirmInstance = Instantiate(prefab);

            // 这个预制体自己不带 Canvas，必须挂到一个已有 Canvas 下面，
            // 否则它只是一个渲染不出来、也点不到的空物体（表现为「点了没反应」）。
            Canvas parentCanvas = null;
            if (GameManager.instance != null && GameManager.instance.uiManager != null
                && GameManager.instance.uiManager.coinView != null)
            {
                parentCanvas = GameManager.instance.uiManager.coinView.uiCanvas;
            }
            if (parentCanvas == null) parentCanvas = FindObjectOfType<Canvas>();
            if (parentCanvas != null)
            {
                adConfirmInstance.transform.SetParent(parentCanvas.transform, false);
            }
            else
            {
                Debug.LogWarning("[广告] 场景里找不到 Canvas，激励视频确认框可能显示不出来");
            }

            instance = adConfirmInstance.GetComponent<AdConfirm>();

            if (instance == null)
            {
                Debug.LogError("AdConfirm 脚本未附加到预制体上，请检查预制体设置。");
                Destroy(adConfirmInstance);
                return;
            }
        }

        // 设置回调并显示弹窗
        instance.onCompleted = callBack;
        instance.gameObject.SetActive(true);
    }

    private void Awake()
    {
        if (instance != null && instance != this)
        {
            Destroy(gameObject);
            return;
        }

        instance = this;
        gameObject.SetActive(false);
        btnClose?.onClick.AddListener(this.OnClose);
        btnConfirm?.onClick.AddListener(this.OnConfirm);
    }


    private void OnClose()
    {
        // 关掉弹窗就丢弃本次的发奖回调：下次如果被「直接 SetActive」打开，
        // 宁可什么都不发（并有报错日志），也不要拿上一次的旧回调发错奖励。
        onCompleted = null;
        this.gameObject.SetActive(false);
    }

    void OnConfirm()
    {
#if UNITY_EDITOR
        onCompleted?.Invoke();
        this.OnClose();
#else
        if (AdManager.Instance == null)
        {
            Debug.LogError("[广告] 场景里没有 AdManager，无法播放广告");
            OnAdError("广告服务未初始化");
            return;
        }
        AdManager.Instance.ShowRewardedVideoAd(OnAdWatched, OnAdError);
#endif
    }

    private void OnAdWatched()
    {
        Debug.Log("广告观看完成");
        if (onCompleted == null)
        {
            // 弹窗被「直接 SetActive」打开时没有奖励回调，这里必须报错，
            // 否则就是静默失败：广告播完、弹窗关闭，玩家什么都没拿到。
            Debug.LogError("[广告] 激励视频已看完，但发奖回调为空，本次不发放奖励（弹窗未经过 AdConfirm.Show）");
        }
        else
        {
            Action reward = onCompleted;
            onCompleted = null; // 防止重复发奖
            reward.Invoke();
        }

        OnClose();
    }

    private void OnAdError(string errorMessage)
    {
        Debug.LogError($"广告播放失败: {errorMessage}");

        // 失败也要给玩家一个明确反馈，否则表现就是「点了没反应 / 看完没发奖」
        UiToast.Show(string.IsNullOrEmpty(errorMessage) ? "广告暂时不可用，请稍后再试" : errorMessage);

        // 关闭确认框，避免玩家卡在一个点不动的弹窗上
        OnClose();

        // 加载 AdError 预制体
        GameObject adErrorPrefab = Resources.Load<GameObject>("AdError");
        if (adErrorPrefab != null)
        {
            // 实例化 AdError
            GameObject adErrorInstance = Instantiate(adErrorPrefab, transform.position, Quaternion.identity);
            // 1 秒后销毁实例
            Destroy(adErrorInstance, 1.5f);
        }
        else
        {
            Debug.LogError("AdError 预制体未找到，请确保其位于 Resources 文件夹中。");
        }
    }
}
