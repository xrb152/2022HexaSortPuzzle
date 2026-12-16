using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// 彩块逐光消散 · 碎块层。
/// 方块被消除的瞬间：
///   1) 彩块炸开成同色小碎块（直接用方块自己的 mesh / 材质，形状花纹与方块一致）；
///   2) 碎块先向外弹一下，随后被上方的光牵引——水平速度被压住、持续向上加速，
///      同时颜色越来越白、自发光越来越亮，最后缩成一点光消失（"逐光消散"）。
/// 另外配一层中心爆闪 + 一圈光晕环，负责"被光点破"的瞬间。
///
/// 尺寸全部相对"方块世界尺寸"计算，不写死数值：
///   碎块边长 = 方块尺寸 × sizeMin~sizeMax
/// 所以方块变大变小、列缩放变化，碎块都会自动跟着变。
/// </summary>
public class LightDissolveBurst : MonoBehaviour
{
    [Header("碎块")]
    [Tooltip("每个方块炸出几片")]
    public int shardPerBlock = 16;
    [Tooltip("最多同时炸出多少片（多块一起消除时封顶）")]
    public int maxShardPerBurst = 72;
    public float lifeTime = 0.95f;
    [Tooltip("碎块边长相对方块尺寸。方块宽约 2.1，0.28 = 0.6 世界单位")]
    public float sizeMin = 0.26f;
    public float sizeMax = 0.5f;
    [Tooltip("厚度倍率（沿碎块自身 Y 轴拉伸）")]
    public float thicknessMin = 1.4f;
    public float thicknessMax = 2.4f;
    [Tooltip("初速度（世界单位/秒）。比星石版慢，先温柔炸开再被光带走")]
    public float speedMin = 4.5f;
    public float speedMax = 10.5f;
    [Tooltip("纵深扩散：碎块往 z 方向散开，避免全部挤在一个平面")]
    public float depthSpread = 0.45f;
    [Tooltip("初始上飘，让碎块离开平面就带一点向上的趋势")]
    public float rise = 1.3f;
    [Tooltip("残余下坠（很轻，碎块主要往上走）")]
    public float gravity = -3f;
    public float drag = 2.4f;
    [Tooltip("三轴翻滚角速度（度/秒）")]
    public float spinSpeed = 520f;
    [Tooltip("碎块自发光强度")]
    [Range(0f, 1.5f)]
    public float emission = 0.7f;

    [Header("逐光消散")]
    [Tooltip("生命进度超过这条线后开始被光牵引（向上加速、水平速度被压住）")]
    [Range(0f, 0.8f)]
    public float chaseStart = 0.22f;
    [Tooltip("追逐光的向上加速度（世界单位/秒²）")]
    public float chaseAccel = 32f;
    [Tooltip("追逐时水平速度的衰减系数，越大越像被光笔直吸上去")]
    public float chaseDamp = 6f;
    [Tooltip("生命进度超过这条线后开始缩小，到 1 缩成零")]
    [Range(0f, 0.95f)]
    public float dissolveStart = 0.42f;
    [Tooltip("从这条进度开始颜色往白里提亮")]
    public float whitenStart = 0.18f;
    [Tooltip("到这条进度完全发白（随后缩小消失）")]
    public float whitenEnd = 0.88f;
    [Tooltip("发白阶段额外的自发光强度，像烧成一粒光")]
    public float glowBoost = 1.8f;

    [Header("中心爆闪")]
    public bool useFlash = true;
    public float flashLife = 0.3f;
    [Tooltip("爆闪最大直径，相对方块尺寸")]
    public float flashSize = 3.2f;
    public float flashGrow = 2.2f;
    [Tooltip("爆闪向白色偏移的比例，0=纯方块色，1=纯白")]
    [Range(0f, 1f)]
    public float flashWhiten = 0.3f;

    [Header("光晕环")]
    public bool useShockwave = true;
    public float shockwaveLife = 0.34f;
    [Tooltip("光晕环最终直径，相对方块尺寸")]
    public float shockwaveSize = 3.6f;

    [Header("排序")]
    public int sortingOrder = 60;

    [Header("贴图（只给爆闪用）")]
    public Sprite flashSprite;

    private class Shard
    {
        public Transform tr;
        public MeshRenderer mr;
        public MeshFilter mf;
        public MaterialPropertyBlock mpb;
        public Vector3 velocity;
        public Vector3 spin;
        public Vector3 scale;
        public Color baseColor;
        public float life;
        public float maxLife;
        public bool busy;
    }

    private readonly List<Shard> pool = new List<Shard>();
    private SpriteRenderer flash;
    private SpriteRenderer shock;
    private float flashLifeLeft, flashMaxLife, flashScale;
    private Color flashColor;
    private float shockLifeLeft, shockMaxLife, shockScale;
    private Color shockColor;

    private static Mesh fallbackMesh;
    private static Sprite glowSprite;
    private static Sprite ringSprite;
    private static Material fallbackMat;

    private void Awake()
    {
        if (flash == null)
        {
            GameObject go = new GameObject("flash");
            go.transform.SetParent(transform, false);
            flash = go.AddComponent<SpriteRenderer>();
            flash.sprite = flashSprite != null ? flashSprite : GlowSprite;
            flash.sortingOrder = sortingOrder + 2;
            flash.enabled = false;
        }

        if (shock == null)
        {
            GameObject go = new GameObject("shockwave");
            go.transform.SetParent(transform, false);
            shock = go.AddComponent<SpriteRenderer>();
            shock.sprite = RingSprite;
            shock.sortingOrder = sortingOrder + 1;
            shock.enabled = false;
        }

        int warm = Mathf.Clamp(maxShardPerBurst, 8, 40);
        for (int i = 0; i < warm; i++) Rent();
    }

    /// <summary>
    /// 原地炸开。
    /// </summary>
    /// <param name="worldPos">炸开位置</param>
    /// <param name="color">方块颜色（碎块/爆闪/光晕环都用它，随后往白里提亮）</param>
    /// <param name="sprite">方块的表面贴图（仅在没有材质时给回退材质用，可空）</param>
    /// <param name="blocks">这次一起消掉几块，影响碎块数量</param>
    /// <param name="scaleMul">整体尺寸倍率，来自 ClearVfxHub.effectScale</param>
    /// <param name="mesh">方块的 mesh，传空则用内置立方体</param>
    /// <param name="material">方块的材质，传空则用内置 unlit 材质</param>
    public void Play(Vector3 worldPos, Color color, Sprite sprite, int blocks, float scaleMul = 1f,
                     Mesh mesh = null, Material material = null)
    {
        if (color.a < 0.02f) color.a = 1f;
        if (scaleMul <= 0.01f) scaleMul = 1f;

        Mesh useMesh = mesh != null ? mesh : FallbackMesh;
        Material useMat = material != null ? material : FallbackMaterial;

        // 设计基准：方块世界尺寸。sizeMin/sizeMax 是"相对方块的比例"，
        // 所以碎块一定能跟着方块大小走，不会因为换了贴图或缩放就变小。
        const float designBlock = 2f;
        float unit = designBlock * scaleMul;

        int count = Mathf.Clamp(shardPerBlock * Mathf.Max(1, blocks), shardPerBlock, maxShardPerBurst);

        // mesh 自带的尺寸（方块 mesh 本身半径约 1.06，不是 1），
        // 碎块要缩到"方块尺寸 × 比例"，所以先换算成 mesh 空间的比例。
        Vector3 mb = useMesh.bounds.size;
        float meshSpan = Mathf.Max(mb.x, Mathf.Max(mb.y, mb.z));
        if (meshSpan < 0.0001f) meshSpan = 1f;
        float baseScale = unit / meshSpan;

        for (int i = 0; i < count; i++)
        {
            Shard shard = Rent();
            if (shard == null) break;

            shard.busy = true;
            shard.life = 0f;
            shard.maxLife = lifeTime * Random.Range(0.85f, 1.15f);
            shard.baseColor = color;

            if (shard.mf.sharedMesh != useMesh) shard.mf.sharedMesh = useMesh;
            if (shard.mr.sharedMaterial != useMat) shard.mr.sharedMaterial = useMat;

            // 碎块尺寸：相对方块边长，再随机压扁/拉长成不规则小块
            float s = baseScale * (sizeMin + (sizeMax - sizeMin) * Random.value);
            shard.scale = new Vector3(
                s * Random.Range(0.62f, 1.15f),
                s * Random.Range(thicknessMin, thicknessMax),
                s * Random.Range(0.62f, 1.15f));

            // 颜色：用 MaterialPropertyBlock 单独染色，不污染共享材质
            shard.mpb.SetColor("_Color", new Color(color.r, color.g, color.b, 1f));
            shard.mpb.SetColor("_EmissionColor", new Color(
                color.r * emission, color.g * emission, color.b * emission, 1f));
            shard.mr.SetPropertyBlock(shard.mpb);

            // 从方块体积内部起爆，而不是从一个点喷出来
            shard.tr.position = worldPos + new Vector3(
                Random.Range(-0.22f, 0.22f),
                Random.Range(-0.12f, 0.16f),
                Random.Range(-0.12f, 0.12f)) * unit;

            // 球面撒开 + 轻微偏上：先散开，随后被光吸走
            Vector3 dir = Random.onUnitSphere;
            dir.z *= depthSpread;
            dir.y = dir.y * 0.7f + 0.22f;
            shard.velocity = dir.normalized * Random.Range(speedMin, speedMax) * (unit / designBlock)
                             + Vector3.up * rise;

            shard.spin = new Vector3(
                Random.Range(-1f, 1f),
                Random.Range(-1f, 1f),
                Random.Range(-1f, 1f)).normalized * spinSpeed * Random.Range(0.6f, 1.2f);

            shard.tr.localRotation = Random.rotation;
            shard.tr.localScale = shard.scale;
            shard.mr.enabled = true;
        }

        if (useFlash && flash != null)
        {
            flashColor = Color.Lerp(color, Color.white, flashWhiten);
            flashMaxLife = flashLife;
            flashLifeLeft = flashLife;
            flashScale = unit * flashSize;
            flash.transform.position = worldPos;
            flash.transform.localScale = Vector3.one * flashScale * 0.25f;
            flash.color = new Color(flashColor.r, flashColor.g, flashColor.b, 0.95f);
            flash.enabled = true;
        }

        if (useShockwave && shock != null)
        {
            shockColor = Color.Lerp(color, Color.white, flashWhiten * 0.8f);
            shockMaxLife = shockwaveLife;
            shockLifeLeft = shockwaveLife;
            shockScale = unit * shockwaveSize;
            shock.transform.position = worldPos;
            shock.transform.localScale = Vector3.one * shockScale * 0.18f;
            shock.color = new Color(shockColor.r, shockColor.g, shockColor.b, 0.85f);
            shock.enabled = true;
        }
    }

    private Shard Rent()
    {
        for (int i = 0; i < pool.Count; i++)
        {
            if (!pool[i].busy) return pool[i];
        }

        if (pool.Count >= maxShardPerBurst * 2) return null;

        GameObject go = new GameObject("shard");
        go.transform.SetParent(transform, false);

        MeshFilter mf = go.AddComponent<MeshFilter>();
        MeshRenderer mr = go.AddComponent<MeshRenderer>();
        mr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        mr.receiveShadows = false;
        mr.lightProbeUsage = UnityEngine.Rendering.LightProbeUsage.Off;
        mr.reflectionProbeUsage = UnityEngine.Rendering.ReflectionProbeUsage.Off;
        mr.enabled = false;

        Shard shard = new Shard();
        shard.tr = go.transform;
        shard.mr = mr;
        shard.mf = mf;
        shard.mpb = new MaterialPropertyBlock();
        pool.Add(shard);
        return shard;
    }

    private void Update()
    {
        float dt = Time.deltaTime;
        if (dt <= 0f) return;

        Color white = Color.white;

        for (int i = 0; i < pool.Count; i++)
        {
            Shard shard = pool[i];
            if (!shard.busy) continue;

            shard.life += dt;
            float t = shard.life / shard.maxLife;
            if (t >= 1f)
            {
                shard.busy = false;
                shard.mr.enabled = false;
                continue;
            }

            // ---- 逐光：被上方的光牵引 ----
            Vector3 v = shard.velocity;
            if (t > chaseStart)
            {
                float ct = Mathf.Clamp01((t - chaseStart) / (1f - chaseStart));
                v.y += chaseAccel * ct * dt;
                float damp = 1f / (1f + chaseDamp * ct * dt);
                v.x *= damp;
                v.z *= damp;
            }
            v.y += gravity * dt;
            v /= 1f + drag * dt;
            shard.velocity = v;

            shard.tr.position += v * dt;
            shard.tr.Rotate(shard.spin * dt, Space.Self);

            // ---- 消散：缩小 + 发白提亮（不透明材质没法淡出，靠发白和缩小收尾）----
            float k;
            if (t <= dissolveStart)
            {
                k = 1f - 0.1f * Mathf.Clamp01(t / Mathf.Max(0.001f, dissolveStart));
            }
            else
            {
                float u = Mathf.Clamp01((t - dissolveStart) / (1f - dissolveStart));
                k = Mathf.Pow(1f - u, 1.35f) * 0.9f;
            }
            shard.tr.localScale = shard.scale * k;

            float w = Mathf.Clamp01((t - whitenStart) / Mathf.Max(0.001f, whitenEnd - whitenStart));
            w = w * w * (3f - 2f * w);
            Color c = Color.Lerp(shard.baseColor, white, w);
            shard.mpb.SetColor("_Color", new Color(c.r, c.g, c.b, 1f));
            Color e0 = shard.baseColor * emission;
            Color e1 = white * (emission + glowBoost);
            Color e = Color.Lerp(e0, e1, w);
            shard.mpb.SetColor("_EmissionColor", new Color(e.r, e.g, e.b, 1f));
            shard.mr.SetPropertyBlock(shard.mpb);
        }

        if (flash != null && flashLifeLeft > 0f)
        {
            flashLifeLeft -= dt;
            float t = 1f - Mathf.Clamp01(flashLifeLeft / Mathf.Max(0.0001f, flashMaxLife));

            float scale = flashScale * Mathf.Lerp(0.25f, flashGrow, Mathf.Sqrt(t));
            flash.transform.localScale = Vector3.one * scale;

            Color c = flashColor;
            c.a = Mathf.Pow(1f - t, 2.2f) * 0.95f;
            flash.color = c;

            if (flashLifeLeft <= 0f) flash.enabled = false;
        }

        if (shock != null && shockLifeLeft > 0f)
        {
            shockLifeLeft -= dt;
            float t = 1f - Mathf.Clamp01(shockLifeLeft / Mathf.Max(0.0001f, shockMaxLife));

            // 光晕环快速外扩，边扩边淡，并逐渐偏白
            float scale = shockScale * Mathf.Lerp(0.18f, 1f, Mathf.Sqrt(t));
            shock.transform.localScale = Vector3.one * scale;

            Color c = Color.Lerp(shockColor, white, 0.35f * t);
            float fade = 1f - t;
            c.a = fade * fade * 0.8f;
            shock.color = c;

            if (shockLifeLeft <= 0f) shock.enabled = false;
        }
    }

    // ---------- 程序生成的兜底资源 ----------

    /// <summary>没有传入方块 mesh 时的兜底：单位立方体（每面独立法线）。</summary>
    private static Mesh FallbackMesh
    {
        get
        {
            if (fallbackMesh != null) return fallbackMesh;

            Vector3[][] faces =
            {
                new[] { new Vector3(-.5f, -.5f,  .5f), new Vector3( .5f, -.5f,  .5f), new Vector3( .5f,  .5f,  .5f), new Vector3(-.5f,  .5f,  .5f) },
                new[] { new Vector3( .5f, -.5f, -.5f), new Vector3(-.5f, -.5f, -.5f), new Vector3(-.5f,  .5f, -.5f), new Vector3( .5f,  .5f, -.5f) },
                new[] { new Vector3( .5f, -.5f,  .5f), new Vector3( .5f, -.5f, -.5f), new Vector3( .5f,  .5f, -.5f), new Vector3( .5f,  .5f,  .5f) },
                new[] { new Vector3(-.5f, -.5f, -.5f), new Vector3(-.5f, -.5f,  .5f), new Vector3(-.5f,  .5f,  .5f), new Vector3(-.5f,  .5f, -.5f) },
                new[] { new Vector3(-.5f,  .5f,  .5f), new Vector3( .5f,  .5f,  .5f), new Vector3( .5f,  .5f, -.5f), new Vector3(-.5f,  .5f, -.5f) },
                new[] { new Vector3(-.5f, -.5f, -.5f), new Vector3( .5f, -.5f, -.5f), new Vector3( .5f, -.5f,  .5f), new Vector3(-.5f, -.5f,  .5f) },
            };
            Vector3[] normals = { Vector3.forward, Vector3.back, Vector3.right, Vector3.left, Vector3.up, Vector3.down };

            Vector3[] v = new Vector3[24];
            Vector3[] nrm = new Vector3[24];
            Vector2[] uv = new Vector2[24];
            int[] tris = new int[36];

            for (int f = 0; f < 6; f++)
            {
                int b = f * 4;
                for (int k = 0; k < 4; k++)
                {
                    v[b + k] = faces[f][k];
                    nrm[b + k] = normals[f];
                    uv[b + k] = new Vector2(k == 1 || k == 2 ? 1f : 0f, k >= 2 ? 1f : 0f);
                }
                tris[f * 6 + 0] = b + 0; tris[f * 6 + 1] = b + 2; tris[f * 6 + 2] = b + 1;
                tris[f * 6 + 3] = b + 0; tris[f * 6 + 4] = b + 3; tris[f * 6 + 5] = b + 2;
            }

            Mesh m = new Mesh();
            m.name = "vfx_dissolve_cube";
            m.vertices = v;
            m.normals = nrm;
            m.uv = uv;
            m.triangles = tris;
            m.RecalculateBounds();
            fallbackMesh = m;
            return m;
        }
    }

    private static Material FallbackMaterial
    {
        get
        {
            if (fallbackMat != null) return fallbackMat;

            Shader shader = Shader.Find("Sprites/Default");
            if (shader == null) shader = Shader.Find("Unlit/Texture");
            if (shader == null) shader = Shader.Find("Legacy Shaders/Particles/Alpha Blended");
            if (shader == null) return null;

            fallbackMat = new Material(shader);
            fallbackMat.name = "ShardFallback(runtime)";
            return fallbackMat;
        }
    }

    /// <summary>没有传入贴图时的兜底：程序生成的径向柔光点。</summary>
    public static Sprite GlowSprite
    {
        get
        {
            if (glowSprite != null) return glowSprite;

            const int size = 64;
            Texture2D tex = new Texture2D(size, size, TextureFormat.RGBA32, false);
            tex.name = "vfx_glow_runtime";
            tex.wrapMode = TextureWrapMode.Clamp;
            tex.filterMode = FilterMode.Bilinear;

            Vector2 center = new Vector2((size - 1) * 0.5f, (size - 1) * 0.5f);
            float radius = size * 0.5f;
            Color[] pixels = new Color[size * size];

            for (int y = 0; y < size; y++)
            {
                for (int x = 0; x < size; x++)
                {
                    float d = Vector2.Distance(new Vector2(x, y), center) / radius;
                    float a = Mathf.Clamp01(1f - d);
                    a *= a;
                    pixels[y * size + x] = new Color(1f, 1f, 1f, a);
                }
            }

            tex.SetPixels(pixels);
            tex.Apply(false, false);

            glowSprite = Sprite.Create(tex, new Rect(0f, 0f, size, size), new Vector2(0.5f, 0.5f), size);
            glowSprite.name = "vfx_glow";
            return glowSprite;
        }
    }

    /// <summary>光晕环贴图：一圈中间空、边缘硬的环。</summary>
    public static Sprite RingSprite
    {
        get
        {
            if (ringSprite != null) return ringSprite;

            const int size = 128;
            Texture2D tex = new Texture2D(size, size, TextureFormat.RGBA32, false);
            tex.name = "vfx_ring_runtime";
            tex.wrapMode = TextureWrapMode.Clamp;
            tex.filterMode = FilterMode.Bilinear;

            Vector2 center = new Vector2((size - 1) * 0.5f, (size - 1) * 0.5f);
            float radius = size * 0.5f;
            Color[] pixels = new Color[size * size];

            const float ring = 0.80f;
            const float halfWidth = 0.13f;

            for (int y = 0; y < size; y++)
            {
                for (int x = 0; x < size; x++)
                {
                    float d = Vector2.Distance(new Vector2(x, y), center) / radius;
                    float a = Mathf.Clamp01(1f - Mathf.Abs(d - ring) / halfWidth);
                    a = a * a * a;
                    if (d > 1f) a = 0f;
                    pixels[y * size + x] = new Color(1f, 1f, 1f, a);
                }
            }

            tex.SetPixels(pixels);
            tex.Apply(false, false);

            ringSprite = Sprite.Create(tex, new Rect(0f, 0f, size, size), new Vector2(0.5f, 0.5f), size);
            ringSprite.name = "vfx_ring";
            return ringSprite;
        }
    }
}
