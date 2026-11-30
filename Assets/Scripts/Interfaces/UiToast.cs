using DG.Tweening;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// 轻量飘字提示：运行时在 UI Canvas 上创建一个 Text，淡出后销毁。
/// 不依赖任何预制体，用于「钻石不足」这类一次性提示。
/// </summary>
public static class UiToast
{
    public static void Show(string message, float duration = 1.3f)
    {
        if (string.IsNullOrEmpty(message))
            return;

        CoinView coinView = GameManager.instance != null && GameManager.instance.uiManager != null
            ? GameManager.instance.uiManager.coinView
            : null;

        Canvas canvas = coinView != null ? coinView.uiCanvas : null;

        if (canvas == null)
        {
            Debug.Log("[Toast] " + message);
            return;
        }

        Font font = coinView.coinTxt != null ? coinView.coinTxt.font : null;

        // 画布宽度（窄屏手机只有 950~1000 单位，长文案必须按画布宽换行，否则会被屏幕两边切掉）
        RectTransform canvasRt = canvas.transform as RectTransform;
        float canvasWidth = canvasRt != null && canvasRt.rect.width > 1f ? canvasRt.rect.width : 1080f;
        float maxWidth = Mathf.Min(960f, canvasWidth - 80f);

        GameObject go = new GameObject("Toast", typeof(RectTransform), typeof(CanvasRenderer), typeof(Text));
        go.transform.SetParent(canvas.transform, false);
        go.transform.SetAsLastSibling();

        RectTransform rt = go.GetComponent<RectTransform>();
        rt.anchorMin = new Vector2(0.5f, 0.5f);
        rt.anchorMax = new Vector2(0.5f, 0.5f);
        rt.pivot = new Vector2(0.5f, 0.5f);
        rt.anchoredPosition = new Vector2(0f, -320f);
        rt.sizeDelta = new Vector2(maxWidth, 150f);

        Text text = go.GetComponent<Text>();
        text.font = font;
        text.text = message;
        text.fontSize = 48;
        text.alignment = TextAnchor.MiddleCenter;
        text.color = new Color(1f, 0.95f, 0.35f, 1f);
        text.raycastTarget = false;
        // 按画布宽自动换行 + 自动缩字：长句不会左右溢出屏幕
        text.horizontalOverflow = HorizontalWrapMode.Wrap;
        text.verticalOverflow = VerticalWrapMode.Overflow;
        text.resizeTextForBestFit = true;
        text.resizeTextMinSize = 26;
        text.resizeTextMaxSize = 48;
        text.lineSpacing = 1.05f;

        // 描边：黄字压在浅色弹窗上也看得清
        Outline outline = go.AddComponent<Outline>();
        outline.effectColor = new Color(0f, 0f, 0f, 0.75f);
        outline.effectDistance = new Vector2(2f, -2f);

        CanvasGroup group = go.AddComponent<CanvasGroup>();
        group.alpha = 1f;
        group.blocksRaycasts = false;
        group.interactable = false;

        Sequence seq = DOTween.Sequence();
        seq.Append(rt.DOAnchorPos(new Vector2(0f, -260f), duration * 0.35f).SetEase(Ease.OutQuad));
        seq.Insert(duration * 0.45f, group.DOFade(0f, duration * 0.5f));
        seq.AppendInterval(duration * 0.2f);
        seq.OnComplete(() => UnityEngine.Object.Destroy(go));
    }
}
