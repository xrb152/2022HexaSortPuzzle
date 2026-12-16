using UnityEngine;

/// <summary>
/// 消除特效总入口（彩块逐光消散：同色碎块崩开 → 被光牵引上浮发白 → 光尘盘旋消散）。
/// 业务代码只需要一行：
///     ClearVfxHub.PlayClear(世界坐标, 方块颜色, 方块贴图, 一起消掉几块);
///
/// 场景里不需要手动挂：第一次调用（或进场景时）会自动创建一个 "~ClearVfxHub" 常驻物体，
/// 它优先实例化 Resources/Vfx/ClearVfxHub.prefab（菜单生成，参数可在预制体里调），
/// 预制体不存在时直接代码构建，所以没跑过菜单也不会缺特效。
/// </summary>
[DefaultExecutionOrder(-50)]
public class ClearVfxHub : MonoBehaviour
{
    [Header("子特效")]
    public LightDissolveBurst burst;
    public ChasingLightVfx chasing;

    [Header("强度")]
    [Tooltip("整体效果强度，0 关闭全部消除特效")]
    [Range(0f, 2f)]
    public float intensity = 1f;

    [Header("尺寸")]
    [Tooltip("整体尺寸倍率。1 = 按方块面内直径 2.0 设计的默认大小；嫌小往上调，0.5 减半")]
    [Range(0.3f, 3f)]
    public float effectScale = 1f;

    [Header("调试")]
    [Tooltip("勾上后每次消除都在 Console 打印这次用的颜色，用来确认特效颜色有没有跟方块对上")]
    public bool verbose;

    private static ClearVfxHub instance;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    private static void Boot()
    {
        Ensure();
    }

    /// <summary>保证单例存在（切场景后也还在，因为挂了 DontDestroyOnLoad）。</summary>
    public static ClearVfxHub Ensure()
    {
        // 编辑器里不是运行状态时不许创建：没有 Update 驱动，碎片不会飞也不会自己消失，
        // 结果就是屏幕中间卡着一坨白块，还会跟着场景一起被存盘。
        if (!Application.isPlaying)
        {
            Debug.LogWarning("[消除特效] 非运行状态不创建特效实例（否则会残留到场景里）。请进入 Play 模式后再试播。");
            return null;
        }

        if (instance != null) return instance;

        ClearVfxHub found = FindObjectOfType<ClearVfxHub>();
        if (found != null)
        {
            instance = found;
            instance.EnsureParts();
            return instance;
        }

        GameObject prefab = Resources.Load<GameObject>("Vfx/ClearVfxHub");
        GameObject go = prefab != null ? Instantiate(prefab) : BuildRuntime();

        go.name = "~ClearVfxHub";
        DontDestroyOnLoad(go);

        instance = go.GetComponent<ClearVfxHub>();
        if (instance == null) instance = go.AddComponent<ClearVfxHub>();
        instance.EnsureParts();
        return instance;
    }

    private void Awake()
    {
        if (instance == null) instance = this;
        EnsureParts();
    }

    private void EnsureParts()
    {
        if (burst == null) burst = GetComponentInChildren<LightDissolveBurst>(true);
        if (burst == null) burst = CreateBurst(transform);

        if (chasing == null) chasing = GetComponentInChildren<ChasingLightVfx>(true);
        if (chasing == null) chasing = CreateChasingLight(transform);
    }

    /// <summary>
    /// 播一次消除特效：彩块崩散发白 + 光尘盘旋上升。
    /// </summary>
    /// <param name="worldPos">方块被消除的位置（世界坐标）</param>
    /// <param name="color">方块颜色</param>
    /// <param name="sprite">方块的表面贴图，碎片直接复用它；可为空</param>
    /// <param name="blocks">这次一起消掉几块（影响碎片数量）</param>
    /// <param name="blockSize">方块的实测世界尺寸（取包围盒长边）。传 0 则按设计基准 2.0 处理。
    /// 这一项决定特效相对方块的大小，比写死数值可靠——方块换尺寸、列缩放变化都能自动跟随。</param>
    /// <param name="mesh">方块的 mesh，碎片直接拿它碎成小块（同形状），传空则用内置立方体</param>
    /// <param name="material">方块的材质，碎片直接复用（同材质同色），传空则用内置 unlit</param>
    public static void PlayClear(Vector3 worldPos, Color color, Sprite sprite, int blocks = 1, float blockSize = 0f,
                                 Mesh mesh = null, Material material = null)
    {
        ClearVfxHub hub = Ensure();
        if (hub == null || hub.intensity <= 0.001f) return;

        float strength = hub.intensity;

        // 以"方块面内直径 2.0"为设计基准，实际方块多大就等比放缩
        const float designBlockSize = 2f;
        float fit = blockSize > 0.01f ? Mathf.Clamp(blockSize / designBlockSize, 0.15f, 3f) : 1f;
        float sizeMul = Mathf.Clamp(hub.effectScale, 0.05f, 4f) * fit;

        if (hub.burst != null)
        {
            hub.burst.Play(worldPos, color, sprite, Mathf.Max(1, blocks), sizeMul, mesh, material);
        }

        if (hub.chasing != null)
        {
            hub.chasing.transform.position = worldPos;
            // 粒子是子物体且 scalingMode = Hierarchy，父级缩放可以整体控制大小
            hub.chasing.transform.localScale = Vector3.one * sizeMul * Mathf.Lerp(0.6f, 1f, strength);
            hub.chasing.Play(color);
        }

        if (hub.verbose)
        {
            Debug.Log("[消除特效] color=#" + ColorUtility.ToHtmlStringRGBA(color) +
                      "  sprite=" + (sprite != null ? sprite.name : "null") +
                      "  blocks=" + blocks + "  blockSize=" + blockSize + "  sizeMul=" + sizeMul);
        }
    }

    /// <summary>整列清空时额外补一层：更密的光尘 + 更多碎块。</summary>
    public static void PlayColumnClear(Vector3 worldPos, Color color, Sprite sprite)
    {
        PlayClear(worldPos, color, sprite, 3);
    }

    private static GameObject BuildRuntime()
    {
        GameObject go = new GameObject("~ClearVfxHub");
        go.AddComponent<ClearVfxHub>();
        return go;
    }

    public static LightDissolveBurst CreateBurst(Transform parent)
    {
        GameObject go = new GameObject("LightDissolveBurst");
        go.transform.SetParent(parent, false);
        return go.AddComponent<LightDissolveBurst>();
    }

    public static ChasingLightVfx CreateChasingLight(Transform parent)
    {
        GameObject go = new GameObject("ChasingLight");
        go.transform.SetParent(parent, false);
        ChasingLightVfx vfx = go.AddComponent<ChasingLightVfx>();
        vfx.autoConfigure = true;
        vfx.Configure();
        return vfx;
    }
}
