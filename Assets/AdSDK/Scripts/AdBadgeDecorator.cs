using System.Collections;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// 给所有「看视频得奖励」的按钮，在右上角统一补一个广告标记。
/// 图形沿用工程里原有的「胶片 + 播放三角」图标，纯图形不带文字。
/// 审核要求：广告按钮必须有清晰的视频广告标识，避免用户误以为是直接领取。
/// 运行期注入，UI 结构重建也不影响；角标不参与点击（raycastTarget = false）。
/// </summary>
public static class AdBadgeDecorator
{
    const string BadgeName = "AdBadge";
    const string BadgeResPath = "ArtTheme/ad_badge_video";

    // 需要打标的按钮（场景内路径，从 Canvas 根开始）
    static readonly string[] Targets = new string[]
    {
        "PopupUI/PopupWin/Content/BG/Content/ButtonAD",              // 结算 · 看视频双倍
        "PopupUI/PopupLose/Content/BG/Content/ButtonAD",            // 失败 · 看视频复活
        "PopupUI/PopupCoinNotEnough/Content/ButtonAD",              // 金币不足 · 看视频领取
        "PopupUI/PopupRefillLive/Content/ButtonAd",                 // 体力不足 · 看视频补满
        "PopupUI/PopupDaily/Content/ListCells/ButtonCell2/ButtonAdCollect",
        "PopupUI/PopupDaily/Content/ListCells/ButtonCell3/ButtonAdCollect",
        "PopupUI/PopupDaily/Content/ListCells/ButtonCell4/ButtonAdCollect",
        "PopupUI/PopupDaily/Content/ListCells/ButtonCell5/ButtonAdCollect",
        "PopupUI/PopupDaily/Content/ListCells/ButtonCell6/ButtonAdCollect",
        "LuckyWheelDialog/Root/BtnGroup/AdsBtn",                    // 幸运转盘 · 看视频再抽一次
    };

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    static void Boot()
    {
        var runner = new GameObject("~AdBadgeRunner");
        Object.DontDestroyOnLoad(runner);
        runner.AddComponent<Runner>();
    }

    class Runner : MonoBehaviour
    {
        IEnumerator Start()
        {
            // 等 Canvas / 弹窗完成 Awake，再挂角标
            for (int i = 0; i < 5; i++)
                yield return null;
            ApplyAll();
        }
    }

    public static void ApplyAll()
    {
        Sprite badge = null;
        try
        {
            badge = Resources.Load<Sprite>(BadgeResPath);
        }
        catch (System.Exception e)
        {
            Debug.LogWarning("[广告标识] 加载角标贴图失败：" + e.Message);
        }

        if (badge == null)
        {
            Debug.LogWarning("[广告标识] 找不到 Resources/" + BadgeResPath + "，跳过打标");
            return;
        }

        int done = 0;
        for (int i = 0; i < Targets.Length; i++)
        {
            if (Attach("Canvas", Targets[i], badge))
                done++;
        }
        Debug.Log("[广告标识] 已为 " + done + "/" + Targets.Length + " 个广告按钮添加角标");
    }

    static bool Attach(string rootName, string path, Sprite badge)
    {
        try
        {
            var root = GameObject.Find(rootName);
            if (root == null)
                return false;

            var target = root.transform.Find(path);
            if (target == null)
            {
                Debug.LogWarning("[广告标识] 未找到按钮：" + path);
                return false;
            }

            if (target.Find(BadgeName) != null)
                return true; // 已经打过

            HideLegacyAdIcon(target);

            var go = new GameObject(BadgeName, typeof(RectTransform), typeof(Image));
            var rt = (RectTransform)go.transform;
            rt.SetParent(target, false);

            var img = go.GetComponent<Image>();
            img.sprite = badge;
            img.raycastTarget = false;
            img.preserveAspect = true;
            img.type = Image.Type.Simple;

            float btnW = (target as RectTransform) != null ? ((RectTransform)target).rect.width : 200f;
            float btnH = (target as RectTransform) != null ? ((RectTransform)target).rect.height : 120f;

            // 用原有那个「胶片 + 播放三角」的图形（无文字），贴按钮右上角。
            // 尺寸按按钮短边自适应，小按钮（每日签到那种）不会盖住内容。
            float h = Mathf.Clamp(Mathf.Min(btnW, btnH) * 0.26f, 20f, 42f);
            float w = h * (73f / 78f);
            float inset = Mathf.Clamp(h * 0.12f, 3f, 6f);

            rt.anchorMin = new Vector2(1f, 1f);
            rt.anchorMax = new Vector2(1f, 1f);
            rt.pivot = new Vector2(1f, 1f);
            rt.sizeDelta = new Vector2(w, h);
            rt.anchoredPosition = new Vector2(-inset, -inset);
            rt.localScale = Vector3.one;
            go.transform.SetAsLastSibling();
            return true;
        }
        catch (System.Exception e)
        {
            Debug.LogWarning("[广告标识] 打标异常：" + path + " -> " + e.Message);
            return false;
        }
    }

    /// <summary>隐藏原来那个很小的 AD 角标，避免和新角标重复。</summary>
    static void HideLegacyAdIcon(Transform target)
    {
        var images = target.GetComponentsInChildren<Image>(true);
        for (int i = 0; i < images.Length; i++)
        {
            if (images[i].gameObject.name == BadgeName)
                continue;
            var sp = images[i].sprite;
            if (sp != null && sp.name.StartsWith("Icon_ImageIcon_Ad"))
                images[i].gameObject.SetActive(false);
        }
    }
}
