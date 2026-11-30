using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

/// <summary>
/// 顶部 HUD 适配（场景里不用挂任何物体，启动后自动执行）：
/// 1) 钻石 / 爱心 / 金币三个胶囊按画布宽度等比缩放 + 右对齐，窄屏不再左右溢出、不再压到左上角设置按钮；
/// 2) 顶部 UI 按"状态栏 / 刘海 / 灵动岛"高度整体下移，爱心不会再被灵动岛挡住。
/// 编辑器里默认不下移；想看真机效果把 EditorSimulateTop 改成 150（打完包记得改回 0）。
/// </summary>
public class SafeAreaTop : MonoBehaviour
{
    // ---- 设计基准：1080x1920 编辑器（CanvasScaler 按高度匹配）下画布为 1216 x 2160 ----
    private const float DesignWidth = 1216f;          // 基准画布宽
    private const float DesignTop = 101.4f;           // 胶囊中心到画布顶部的距离
    private const float DesignRowWidth = 888f;        // 三个胶囊合起来的视觉总宽（含左边溢出的图标）
    private const float DesignFirstCenter = 155.5f;   // 第一个胶囊中心相对整行左边界
    private const float DesignGap = 308f;             // 相邻胶囊中心距
    private const float LeftReserve = 170f;           // 左上角设置按钮占的宽度，胶囊不越过这条线
    private const float RightReserve = 245f;          // 右上角抖音胶囊（⋯ / ✕）占的宽度，胶囊不越过这条线
    private const float PillScale = 1.2f;             // 胶囊原始缩放
    private const float CoinTargetOffsetX = -111.7f;  // 金币飞行终点相对金币胶囊中心的偏移

    // 只用于编辑器预览刘海，打包前保持 0
    private const float EditorSimulateTop = 0f;

    // 需要整体下移的节点（相对场景根节点）
    private static readonly string[] ShiftTargets =
    {
        "Canvas/HomeView/Content/HomeScreen", // 大厅整块：设置 / 转盘 / 日历 / 左右两侧按钮
        "Canvas2/jiliBtn",                    // 免费钻石按钮
    };

    private static SafeAreaTop instance;

    // 记录下移前的原始坐标，重复调用不会叠加
    private static readonly Dictionary<int, Vector2> basePositions = new Dictionary<int, Vector2>();

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    private static void Boot()
    {
        if (instance != null) return;
        GameObject go = new GameObject("~SafeAreaTop");
        DontDestroyOnLoad(go);
        instance = go.AddComponent<SafeAreaTop>();
    }

    private void OnEnable()
    {
        SceneManager.sceneLoaded += OnSceneLoaded;
    }

    private void OnDisable()
    {
        SceneManager.sceneLoaded -= OnSceneLoaded;
    }

    private void Start()
    {
        StartCoroutine(Watch());
    }

    private void OnSceneLoaded(Scene scene, LoadSceneMode mode)
    {
        basePositions.Clear();
        overlayHidden.Clear();
        popupGrids = null;
        popupWasOpen = false;
        StopAllCoroutines();
        StartCoroutine(Watch());
    }

    /// <summary>
    /// 每 0.3 秒校正一次：Canvas2（免费钻石那个画布）是加载完才激活的，
    /// 弹窗开关、分辨率变化、场景重载也靠这个循环兜住。
    /// </summary>
    private IEnumerator Watch()
    {
        WaitForSecondsRealtime wait = new WaitForSecondsRealtime(0.3f);
        while (true)
        {
            Apply();
            yield return wait;
        }
    }

    private void Apply()
    {
        Canvas canvas = FindCanvas("Canvas");
        if (canvas == null) return;

        RectTransform canvasRt = canvas.transform as RectTransform;
        if (canvasRt == null || canvasRt.rect.width < 1f || canvasRt.rect.height < 1f) return;

        float width = canvasRt.rect.width;
        float inset = (Application.isEditor && EditorSimulateTop > 0f)
            ? EditorSimulateTop
            : TopFraction() * canvasRt.rect.height;

        for (int i = 0; i < ShiftTargets.Length; i++)
        {
            Transform tr = FindPath(ShiftTargets[i]);
            if (tr == null) continue;
            ShiftDown(tr as RectTransform, inset);
        }

        LayoutPills(width, inset);

        bool popupOpen = AnyPopupOpen();
        UpdateOverlayButtons(popupOpen);

        if (popupOpen)
        {
            if (!popupWasOpen) popupGrids = null;                 // 重新打开时重新收集
            if (popupGrids == null) popupGrids = CollectPopupGrids();
            FitPopupGrids(popupGrids, width);
        }
        popupWasOpen = popupOpen;
    }

    private static GridLayoutGroup[] popupGrids;
    private static bool popupWasOpen;

    private static GridLayoutGroup[] CollectPopupGrids()
    {
        Transform popupRoot = FindPath("Canvas/PopupUI");
        return popupRoot == null ? new GridLayoutGroup[0] : popupRoot.GetComponentsInChildren<GridLayoutGroup>(true);
    }

    /// <summary>
    /// 弹窗里的网格（商店金币 / 体力 / 道具、每日奖励）是按 1216 宽的设计稿排的：
    /// 3 列 280 + 间距 35 = 910，在 996 宽的画布上两侧只剩 40 多单位，第三列会顶到屏幕圆角上。
    /// 这里只在"放不下"时收窄：列表宽度和格子宽度一起缩，永远保留左右边距。
    /// </summary>
    private void FitPopupGrids(GridLayoutGroup[] grids, float canvasWidth)
    {
        if (grids == null || grids.Length == 0) return;

        float margin = Mathf.Max(40f, canvasWidth * 0.06f);
        float maxWidth = canvasWidth - margin * 2f;

        for (int i = 0; i < grids.Length; i++)
        {
            GridLayoutGroup grid = grids[i];
            if (grid == null) continue;

            RectTransform listRt = grid.transform as RectTransform;
            if (listRt == null || !listRt.gameObject.activeInHierarchy) continue;

            float currentWidth = listRt.rect.width;
            if (currentWidth < 1f) continue; // 布局还没跑，下一轮再说

            int columns = grid.constraint == GridLayoutGroup.Constraint.FixedColumnCount
                ? Mathf.Max(1, grid.constraintCount)
                : Mathf.Max(1, Mathf.FloorToInt((currentWidth + grid.spacing.x) / (grid.cellSize.x + grid.spacing.x)));

            float targetWidth = Mathf.Min(currentWidth, maxWidth);
            float cellWidth = Mathf.Clamp((targetWidth - (columns - 1) * grid.spacing.x) / columns, 80f, grid.cellSize.x);

            if (Mathf.Abs(cellWidth - grid.cellSize.x) > 0.5f)
                grid.cellSize = new Vector2(cellWidth, grid.cellSize.y);

            if (Mathf.Abs(targetWidth - currentWidth) > 0.5f)
                SetWidth(listRt, targetWidth);
        }
    }

    /// <summary>改宽度时区分"固定宽"和"拉伸锚点"两种情况</summary>
    private static void SetWidth(RectTransform rt, float width)
    {
        if (rt == null) return;

        Vector2 size = rt.sizeDelta;
        if (Mathf.Abs(rt.anchorMax.x - rt.anchorMin.x) < 0.001f)
        {
            size.x = width;
        }
        else
        {
            RectTransform parent = rt.parent as RectTransform;
            float parentWidth = parent != null ? parent.rect.width : width;
            size.x = width - parentWidth;
        }
        rt.sizeDelta = size;
    }

    // Canvas2 是最上层画布，这些按钮会盖在弹窗上、还会截走点击
    private static readonly string[] OverlayButtons =
    {
        "Canvas2/jiliBtn",    // 免费钻石
        "Canvas2/cebianBtn",  // 左侧边栏入口（粉色小页签）
    };

    private static readonly Dictionary<int, bool> overlayHidden = new Dictionary<int, bool>();

    /// <summary>
    /// Canvas2（最上层画布）上的悬浮按钮在弹窗打开时会压住弹窗内容：
    /// 「免费钻石」盖住商店的「开礼包」，左侧页签正好压在商品卡上。
    /// 所以有弹窗时统一藏起来，弹窗关掉再恢复。
    /// </summary>
    private void UpdateOverlayButtons(bool popupOpen)
    {
        for (int i = 0; i < OverlayButtons.Length; i++)
        {
            Transform tr = FindPath(OverlayButtons[i]);
            if (tr == null) continue;

            int id = tr.GetInstanceID();
            bool hidden;
            overlayHidden.TryGetValue(id, out hidden);

            if (popupOpen && tr.gameObject.activeSelf)
            {
                tr.gameObject.SetActive(false);
                overlayHidden[id] = true;
            }
            else if (!popupOpen && hidden)
            {
                tr.gameObject.SetActive(true);
                overlayHidden[id] = false;
            }
        }
    }

    private static bool AnyPopupOpen()
    {
        Transform root = FindPath("Canvas/PopupUI");
        if (root == null) return false;

        for (int i = 0; i < root.childCount; i++)
        {
            Transform child = root.GetChild(i);
            if (!child.gameObject.activeInHierarchy) continue;

            BaseView view = child.GetComponent<BaseView>();
            if (view != null && view.isShow) return true;
        }
        return false;
    }

    /// <summary>顶部安全区占屏幕高度的比例</summary>
    private float TopFraction()
    {
        if (Screen.height > 0)
        {
            float topPixels = Screen.height - Screen.safeArea.yMax;
            float fraction = topPixels / Screen.height;
            if (fraction > 0.004f) return fraction; // 真机 / 安卓拿到了安全区
        }

        // WebGL 下 Screen.safeArea 恒等于全屏，只能按屏幕比例估算：
        // 19.5:9 及以上基本都是刘海 / 灵动岛机，状态栏约 6.9% 屏高（iPhone 15 Pro 为 59pt/852pt）
        float aspect = (float)Screen.height / Mathf.Max(1, Screen.width);
        if (aspect >= 2.02f) return 0.069f;
        if (aspect >= 1.90f) return 0.045f;
        return 0f;
    }

    /// <summary>三个胶囊：等比缩放 + 右对齐，保证任何画布宽度都完整显示</summary>
    private void LayoutPills(float width, float inset)
    {
        Transform root = FindPath("Canvas/CoinPanel/Root");
        if (root == null) return;

        float rightLimit = width - RightReserve;   // 右边让出抖音胶囊（⋯ / ✕）
        float allow = rightLimit - LeftReserve;

        float k = Mathf.Min(1f, width / DesignWidth);
        if (DesignRowWidth * k > allow)
            k = Mathf.Max(0.4f, allow / DesignRowWidth);

        float rowLeft = rightLimit - DesignRowWidth * k;
        float y = -(inset + DesignTop * k);

        float coinX = rowLeft + (DesignFirstCenter + 2f * DesignGap) * k;

        Place(root, "DiamondImage", rowLeft + DesignFirstCenter * k, y, k);
        Place(root, "HeartImage", rowLeft + (DesignFirstCenter + DesignGap) * k, y, k);
        Place(root, "CoinImage", coinX, y, k);

        // 金币飞行动画的目标点跟着金币胶囊走（CoinView.targetRoot）
        Place(root, "coinTargetPos", coinX + CoinTargetOffsetX * k, y, 0f);
    }

    /// <summary>缩放 k 传 0 表示不改缩放</summary>
    private static void Place(Transform parent, string name, float x, float y, float k)
    {
        Transform tr = parent.Find(name);
        if (tr == null) return;

        RectTransform rt = tr as RectTransform;
        if (rt == null) return;

        rt.anchorMin = new Vector2(0f, 1f);
        rt.anchorMax = new Vector2(0f, 1f);
        rt.pivot = new Vector2(0.5f, 0.5f);
        rt.anchoredPosition = new Vector2(x, y);

        if (k > 0f) rt.localScale = new Vector3(PillScale * k, PillScale * k, 1f);
    }

    private static Canvas FindCanvas(string name)
    {
        GameObject[] roots = SceneManager.GetActiveScene().GetRootGameObjects();
        for (int i = 0; i < roots.Length; i++)
        {
            if (roots[i].name != name) continue;
            return roots[i].GetComponent<Canvas>();
        }
        return null;
    }

    /// <summary>按路径查找节点（能找到未激活的子物体）</summary>
    private static Transform FindPath(string path)
    {
        string[] parts = path.Split('/');
        GameObject[] roots = SceneManager.GetActiveScene().GetRootGameObjects();
        for (int r = 0; r < roots.Length; r++)
        {
            if (roots[r].name != parts[0]) continue;

            Transform cur = roots[r].transform;
            for (int i = 1; i < parts.Length && cur != null; i++)
                cur = cur.Find(parts[i]);

            if (cur != null) return cur;
        }
        return null;
    }

    /// <summary>记住原始位置再下移，重复调用不会叠加</summary>
    private static void ShiftDown(RectTransform rt, float units)
    {
        if (rt == null) return;

        int id = rt.GetInstanceID();
        Vector2 basePosition;
        if (!basePositions.TryGetValue(id, out basePosition))
        {
            basePosition = rt.anchoredPosition;
            basePositions[id] = basePosition;
        }

        rt.anchoredPosition = new Vector2(basePosition.x, basePosition.y - units);
    }
}
