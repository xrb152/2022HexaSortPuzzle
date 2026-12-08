using UnityEngine;

/// <summary>
/// 流光粒子：方块炸开的瞬间，一圈细碎光点带着拖尾向上飘。
/// 粒子系统的参数全部写在代码里（Configure），所以这个组件可以：
///   1) 由编辑器菜单一键把配置烘焙成预制体；
///   2) Resources 里找不到预制体时，运行时直接代码构建，永远不会缺特效。
/// 想手调参数：把 autoConfigure 关掉，进预制体里改 ParticleSystem 就行。
/// </summary>
[RequireComponent(typeof(ParticleSystem))]
public class FlowingLightVfx : MonoBehaviour
{
    [Header("播放")]
    [Tooltip("勾上：每次 Awake 都用下面的参数覆盖粒子系统（方便统一调整）")]
    public bool autoConfigure = true;

    [Header("粒子")]
    public int burstCount = 58;
    public float lifeTimeMin = 0.6f;
    public float lifeTimeMax = 1.15f;
    public float speedMin = 2.6f;
    public float speedMax = 6.8f;
    public float sizeMin = 0.30f;
    public float sizeMax = 0.72f;
    [Tooltip("持续上浮速度，让光点像水流一样往上走")]
    public float riseSpeed = 4.2f;
    [Tooltip("锥形散开的张角")]
    public float coneAngle = 46f;
    [Tooltip("发射口半径。方块半径约 1.05，取 0.95 才铺满整个方块截面")]
    public float coneRadius = 0.95f;

    [Header("拖尾")]
    public bool useTrail = true;
    public float trailRatio = 0.75f;
    public float trailLifeMin = 0.16f;
    public float trailLifeMax = 0.32f;
    public float trailWidth = 0.78f;

    [Header("渲染")]
    public float lengthScale = 2.4f;
    public int sortingOrder = 55;
    public Material customMaterial;
    [Tooltip("白芯比例：0 = 粒子完全是方块色，越大越偏白发光。\n" +
             "深空背景偏蓝紫，加色混合下白芯过多会让所有颜色发紫，所以默认只给 0.08。")]
    [Range(0f, 0.6f)]
    public float whiteCore = 0.08f;

    private ParticleSystem ps;
    private ParticleSystemRenderer psRenderer;
    private Color tint = Color.white;

    private void Awake()
    {
        ps = GetComponent<ParticleSystem>();
        psRenderer = ps.GetComponent<ParticleSystemRenderer>();
        if (autoConfigure) Configure();
    }

    public void Configure()
    {
        if (ps == null) ps = GetComponent<ParticleSystem>();
        if (psRenderer == null) psRenderer = ps.GetComponent<ParticleSystemRenderer>();

        ps.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);

        var main = ps.main;
        main.duration = 1f;
        main.loop = false;
        main.playOnAwake = false;
        main.prewarm = false;
        main.startLifetime = new ParticleSystem.MinMaxCurve(lifeTimeMin, lifeTimeMax);
        main.startSpeed = new ParticleSystem.MinMaxCurve(speedMin, speedMax);
        main.startSize = new ParticleSystem.MinMaxCurve(sizeMin, sizeMax);
        main.startRotation = new ParticleSystem.MinMaxCurve(0f, Mathf.PI * 2f);
        main.startColor = Color.white;
        main.gravityModifier = 0f;
        main.simulationSpace = ParticleSystemSimulationSpace.World;
        main.scalingMode = ParticleSystemScalingMode.Hierarchy;
        main.maxParticles = 400;

        var emission = ps.emission;
        emission.enabled = true;
        emission.rateOverTime = 0f;
        emission.SetBursts(new[]
        {
            new ParticleSystem.Burst(0f, (short)Mathf.Clamp(burstCount, 1, 300))
        });

        var shape = ps.shape;
        shape.enabled = true;
        shape.shapeType = ParticleSystemShapeType.Cone;
        shape.angle = coneAngle;
        shape.radius = coneRadius;
        // 锥形默认朝 +Z，转成朝上
        shape.rotation = new Vector3(-90f, 0f, 0f);

        var velocity = ps.velocityOverLifetime;
        velocity.enabled = true;
        velocity.space = ParticleSystemSimulationSpace.World;
        velocity.x = new ParticleSystem.MinMaxCurve(-0.9f, 0.9f);
        velocity.y = new ParticleSystem.MinMaxCurve(riseSpeed * 0.7f, riseSpeed);
        velocity.z = new ParticleSystem.MinMaxCurve(-0.5f, 0.5f);

        // 颜色只用 alpha 曲线，实际色相由 startColor 决定，所以能跟着方块颜色走
        var colorOverLifetime = ps.colorOverLifetime;
        colorOverLifetime.enabled = true;
        Gradient fade = new Gradient();
        fade.SetKeys(
            new[] { new GradientColorKey(Color.white, 0f), new GradientColorKey(Color.white, 1f) },
            new[]
            {
                new GradientAlphaKey(0f, 0f),
                new GradientAlphaKey(1f, 0.12f),
                new GradientAlphaKey(0.85f, 0.45f),
                new GradientAlphaKey(0f, 1f)
            });
        colorOverLifetime.color = new ParticleSystem.MinMaxGradient(fade);

        var sizeOverLifetime = ps.sizeOverLifetime;
        sizeOverLifetime.enabled = true;
        AnimationCurve sizeCurve = new AnimationCurve(
            new Keyframe(0f, 0.45f),
            new Keyframe(0.25f, 1f),
            new Keyframe(1f, 0.15f));
        sizeOverLifetime.size = new ParticleSystem.MinMaxCurve(1f, sizeCurve);

        var limit = ps.limitVelocityOverLifetime;
        limit.enabled = true;
        limit.limit = 14f;
        limit.dampen = 0.15f;

        var trails = ps.trails;
        trails.enabled = useTrail;
        if (useTrail)
        {
            trails.mode = ParticleSystemTrailMode.PerParticle;
            trails.ratio = trailRatio;
            trails.lifetime = new ParticleSystem.MinMaxCurve(trailLifeMin, trailLifeMax);
            trails.minVertexDistance = 0.02f;
            trails.worldSpace = true;
            trails.dieWithParticles = true;
            trails.sizeAffectsWidth = true;
            trails.widthOverTrail = new ParticleSystem.MinMaxCurve(trailWidth, 0.02f);

            Gradient trailFade = new Gradient();
            trailFade.SetKeys(
                new[] { new GradientColorKey(Color.white, 0f), new GradientColorKey(Color.white, 1f) },
                new[] { new GradientAlphaKey(0.85f, 0f), new GradientAlphaKey(0f, 1f) });
            trails.colorOverLifetime = new ParticleSystem.MinMaxGradient(trailFade);
        }

        if (psRenderer != null)
        {
            psRenderer.renderMode = ParticleSystemRenderMode.Stretch;
            psRenderer.alignment = ParticleSystemRenderSpace.World;
            psRenderer.lengthScale = lengthScale;
            psRenderer.velocityScale = 0.12f;
            psRenderer.sortingOrder = sortingOrder;

            Material mat = customMaterial != null ? customMaterial : VfxMaterials.Additive;
            if (mat != null)
            {
                psRenderer.sharedMaterial = mat;
                // 拖尾槽必须一起给材质。出厂默认是 Default-ParticleSystem（白色），
                // 在深色背景上会拖出一条灰白雾，看起来跟粒子不是一套颜色。
                psRenderer.trailMaterial = mat;
            }
        }
    }

    /// <summary>播放一次，color 是这个方块的颜色。</summary>
    public void Play(Color color)
    {
        if (ps == null) ps = GetComponent<ParticleSystem>();

        var main = ps.main;
        main.startColor = Brighten(color);

        ps.Clear();
        ps.Play();
    }

    /// <summary>
    /// 提亮但保住色相。
    /// 之前是 color * 1.25 + 0.1，等于每个通道都加同样的白：蓝通道本来就低，
    /// 加水后相对涨得最多，红/橙方块会变成粉紫，再叠上深紫背景就更紫了。
    /// 现在先按最大通道归一化（色相不变），只用 whiteCore 加一点点白芯。
    /// </summary>
    private Color Brighten(Color c)
    {
        if (c.a <= 0.01f) c.a = 1f;

        float max = Mathf.Max(c.r, Mathf.Max(c.g, c.b));
        if (max < 0.001f) return new Color(1f, 1f, 1f, c.a);

        const float gain = 1.15f;
        Color pure = new Color(
            Mathf.Clamp01(c.r / max * gain),
            Mathf.Clamp01(c.g / max * gain),
            Mathf.Clamp01(c.b / max * gain),
            c.a);

        float w = Mathf.Clamp01(whiteCore);
        return new Color(
            Mathf.Lerp(pure.r, 1f, w),
            Mathf.Lerp(pure.g, 1f, w),
            Mathf.Lerp(pure.b, 1f, w),
            c.a);
    }
}
