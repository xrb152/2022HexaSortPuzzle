using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

/// <summary>
/// 一键生成「彩块逐光消散」特效预制体：同色碎块崩开后发白上浮 + 光尘盘旋上升。
/// 菜单：工具 / 逐光消散特效 / 生成预制体
///
/// 为什么不手写 prefab 文件：ParticleSystem 的序列化字段非常多，手写容易漏模块导致导入后参数异常。
/// 这里让 Unity 自己序列化，参数由 ChasingLightVfx.Configure() 统一给，生成后想在 Inspector 里微调也可以
/// （把组件上的 autoConfigure 关掉，否则运行时会被代码参数覆盖）。
/// </summary>
public static class StarVfxBuilder
{
    private const string VfxFolder = "Assets/Resources/Vfx";
    private const string SourceMaterial = "Assets/Material/sparkle_ADD.mat";
    private const string FlowMaterial = VfxFolder + "/FlowAdditive.mat";

    [MenuItem("工具/逐光消散特效/生成预制体", false, 1)]
    public static void BuildPrefabs()
    {
        EnsureFolder(VfxFolder);

        Material mat = EnsureFlowMaterial();

        // 碎片现在直接用方块自己的 mesh，不再需要贴图；这两张只给爆闪和流光用
        Sprite sparkSprite = LoadSprite("Vfx/Textures/vfx_spark_01");
        Texture2D streakTex = LoadTexture("Vfx/Textures/vfx_streak_01");

        if (streakTex != null && mat != null)
        {
            mat.mainTexture = streakTex;
            EditorUtility.SetDirty(mat);
        }

        // 1) 碎块崩散 → 逐光发白
        GameObject shardRoot = new GameObject("LightDissolveBurst");
        LightDissolveBurst shard = shardRoot.AddComponent<LightDissolveBurst>();
        shard.useFlash = true;
        shard.flashSprite = sparkSprite;
        GameObject shardPrefab = SaveAndDestroy(shardRoot, VfxFolder + "/LightDissolveBurst.prefab");

        // 2) 光尘盘旋上升
        GameObject flowRoot = new GameObject("ChasingLight");
        ChasingLightVfx flow = flowRoot.AddComponent<ChasingLightVfx>();
        flow.customMaterial = mat;
        flow.autoConfigure = true;
        flow.Configure();
        GameObject flowPrefab = SaveAndDestroy(flowRoot, VfxFolder + "/ChasingLight.prefab");

        // 3) 合体版（运行时优先加载这个）
        GameObject hubRoot = new GameObject("ClearVfxHub");
        ClearVfxHub hub = hubRoot.AddComponent<ClearVfxHub>();

        GameObject shardChild = (GameObject)PrefabUtility.InstantiatePrefab(shardPrefab);
        shardChild.transform.SetParent(hubRoot.transform, false);

        GameObject flowChild = (GameObject)PrefabUtility.InstantiatePrefab(flowPrefab);
        flowChild.transform.SetParent(hubRoot.transform, false);

        hub.burst = shardChild.GetComponent<LightDissolveBurst>();
        hub.chasing = flowChild.GetComponent<ChasingLightVfx>();

        GameObject hubPrefab = SaveAndDestroy(hubRoot, VfxFolder + "/ClearVfxHub.prefab");

        AssetDatabase.SaveAssets();
        AssetDatabase.Refresh();

        Selection.activeObject = hubPrefab;
        EditorGUIUtility.PingObject(hubPrefab);

        Debug.Log("[逐光消散] 预制体已生成：\n" +
                  "  " + VfxFolder + "/ClearVfxHub.prefab（合体，运行时直接加载）\n" +
                  "  " + VfxFolder + "/LightDissolveBurst.prefab（碎块逐光发白）\n" +
                  "  " + VfxFolder + "/ChasingLight.prefab（光尘盘旋上升）\n" +
                  "  " + FlowMaterial + "（粒子材质副本）");
    }

    private static int previewColorIndex;

    private const string AutoPlayKey = "XingShiVfx.AutoPlayAfterEnter";

    [MenuItem("工具/逐光消散特效/在当前场景试播", false, 2)]
    public static void PreviewInScene()
    {
        // 碎裂/流光全靠 Update 驱动。停在编辑器里播放，碎片不会飞也不会淡出，
        // 结果就是屏幕中间卡着一坨、还跟着场景存盘。所以这里强制先进 Play。
        if (!Application.isPlaying)
        {
            CleanupPreviewObjects();

            if (EditorUtility.DisplayDialog("先进 Play 模式",
                "碎裂飞散和流光粒子都由 Update 驱动。编辑器停在这里播放，碎片不会动、也不会消失，" +
                "会卡成一坨并可能被存进场景。\n\n点「进入 Play 并试播」：自动进入播放模式，" +
                "约 0.6 秒后在画面中间放一次。",
                "进入 Play 并试播", "取消"))
            {
                SessionState.SetBool(AutoPlayKey, true);
                EditorApplication.EnterPlaymode();
            }
            return;
        }

        Camera cam = Camera.main;
        Vector3 pos = cam != null ? cam.transform.position + cam.transform.forward * 8f : new Vector3(0f, 0f, -1f);

        Sprite sprite = null;
        Color color = Color.white;

        ColorConfig config = null;
        if (Application.isPlaying && GameManager.instance != null)
            config = GameManager.instance.colorConfig;
        if (config == null)
            config = AssetDatabase.LoadAssetAtPath<ColorConfig>("Assets/Resources/GameConfigs/ColorConfigSO.asset");

        if (config != null && config.colorList != null && config.colorList.Count > 0)
        {
            // 每点一次换一种颜色，别写死成紫色——之前这里是固定的 (0.85, 0.55, 1)，
            // 颜色表没读到时看着就是"特效永远是紫的"。
            int i = previewColorIndex % config.colorList.Count;
            previewColorIndex = (i + 1) % config.colorList.Count;

            ColorItem item = config.colorList[i];
            color = item.colorValue;
            sprite = item.surfaceSpr;

            Debug.Log("[逐光消散] 试播第 " + (i + 1) + "/" + config.colorList.Count +
                      " 色 colorID=" + item.colorID + "  #" + ColorUtility.ToHtmlStringRGB(color));
        }
        else
        {
            Debug.LogWarning("[逐光消散] 没找到 ColorConfigSO，试播用白色。");
        }

        // 试播也尽量用真实方块：拿场景里现成的 HexaCell 的 mesh / 材质，
        // 这样碎片形状和游戏里一致；场景里没有就用组件内置的立方体兜底。
        Mesh blockMesh = null;
        Material blockMaterial = null;
        float blockSize = 0f;
        HexaCell sample = Object.FindObjectOfType<HexaCell>();
        if (sample != null && sample.meshRenderer != null)
        {
            MeshFilter mf = sample.meshRenderer.GetComponent<MeshFilter>();
            if (mf != null) blockMesh = mf.sharedMesh;
            blockMaterial = sample.meshRenderer.sharedMaterial;

            Vector3 b = sample.meshRenderer.bounds.size;
            blockSize = Mathf.Max(b.x, Mathf.Max(b.y, b.z));
        }

        ClearVfxHub.PlayClear(pos, color, sprite, 2, blockSize, blockMesh, blockMaterial);
        Debug.Log("[逐光消散] 已在场景里试播一次（位置 " + pos + "）。");
    }

    /// <summary>清掉编辑器里残留的 ~ClearVfxHub（试播、或运行时工具在编辑模式下生成的）。</summary>
    public static int CleanupPreviewObjects()
    {
        int count = 0;
        for (int i = 0; i < SceneManager.sceneCount; i++)
        {
            Scene sc = SceneManager.GetSceneAt(i);
            if (!sc.isLoaded) continue;

            GameObject[] roots = sc.GetRootGameObjects();
            for (int r = 0; r < roots.Length; r++)
            {
                GameObject go = roots[r];
                if (go == null) continue;
                if (go.name.TrimStart('~').StartsWith("ClearVfxHub"))
                {
                    Object.DestroyImmediate(go);
                    count++;
                }
            }
        }

        if (count > 0) Debug.Log("[逐光消散] 清掉 " + count + " 个残留特效对象。记得 Ctrl+S 保存场景。");
        return count;
    }

    [MenuItem("工具/逐光消散特效/清理场景里的试播残留", false, 4)]
    public static void CleanupMenu()
    {
        int n = CleanupPreviewObjects();
        if (n == 0) Debug.Log("[逐光消散] 场景里没有残留。");
    }

    // 点了「进入 Play 并试播」后，等播放模式真正起来，再延迟一点放一次。
    [InitializeOnLoadMethod]
    private static void HookPlayMode()
    {
        EditorApplication.playModeStateChanged -= OnPlayModeChanged;
        EditorApplication.playModeStateChanged += OnPlayModeChanged;
    }

    private static void OnPlayModeChanged(PlayModeStateChange state)
    {
        if (state != PlayModeStateChange.EnteredPlayMode) return;
        if (!SessionState.GetBool(AutoPlayKey, false)) return;

        SessionState.SetBool(AutoPlayKey, false);
        double target = EditorApplication.timeSinceStartup + 0.6;

        EditorApplication.CallbackFunction tick = null;
        tick = () =>
        {
            if (EditorApplication.timeSinceStartup < target) return;
            EditorApplication.update -= tick;
            PreviewInScene();
        };
        EditorApplication.update += tick;
    }

    [MenuItem("工具/逐光消散特效/打开特效预制体", false, 3)]
    public static void OpenHubPrefab()
    {
        GameObject hub = AssetDatabase.LoadAssetAtPath<GameObject>(VfxFolder + "/ClearVfxHub.prefab");
        if (hub == null)
        {
            EditorUtility.DisplayDialog("还没生成", "请先执行「工具 / 逐光消散特效 / 生成预制体」。", "好");
            return;
        }
        AssetDatabase.OpenAsset(hub);
    }

    /// <summary>
    /// 从 Assets/Resources/&lt;路径&gt;.png 取 Sprite。
    /// 3D 工程里 png 默认导入成 Texture，这里顺手改成 Sprite，省得手动一张张设。
    /// </summary>
    private static Sprite LoadSprite(string resourcePath)
    {
        string assetPath = "Assets/Resources/" + resourcePath + ".png";
        ConfigureImporter(assetPath, true, false);
        Sprite sprite = AssetDatabase.LoadAssetAtPath<Sprite>(assetPath);
        if (sprite != null) Debug.Log("[逐光消散] 已认领贴图：" + assetPath);
        return sprite;
    }

    /// <summary>给粒子材质用的贴图：保持 Texture 类型，开 mipmap（缩小拉伸时不闪）。</summary>
    private static Texture2D LoadTexture(string resourcePath)
    {
        string assetPath = "Assets/Resources/" + resourcePath + ".png";
        ConfigureImporter(assetPath, false, true);
        Texture2D tex = AssetDatabase.LoadAssetAtPath<Texture2D>(assetPath);
        if (tex != null) Debug.Log("[逐光消散] 已认领贴图：" + assetPath);
        return tex;
    }

    private static void ConfigureImporter(string assetPath, bool asSprite, bool mipmap)
    {
        TextureImporter importer = AssetImporter.GetAtPath(assetPath) as TextureImporter;
        if (importer == null) return;

        TextureImporterType wantType = asSprite ? TextureImporterType.Sprite : TextureImporterType.Default;
        bool dirty = false;

        if (importer.textureType != wantType)
        {
            importer.textureType = wantType;
            if (asSprite) importer.spriteImportMode = SpriteImportMode.Single;
            dirty = true;
        }
        if (asSprite)
        {
            // 让 sprite 的长边等于 1 个世界单位，代码里 localScale 0.05~0.11 才是"格子大小的几十分之一"
            Texture2D tex = AssetDatabase.LoadAssetAtPath<Texture2D>(assetPath);
            if (tex != null)
            {
                float ppu = Mathf.Max(1, Mathf.Max(tex.width, tex.height));
                if (!Mathf.Approximately(importer.spritePixelsPerUnit, ppu))
                {
                    importer.spritePixelsPerUnit = ppu;
                    dirty = true;
                }
            }
        }
        if (importer.mipmapEnabled != mipmap)
        {
            importer.mipmapEnabled = mipmap;
            dirty = true;
        }
        if (!importer.alphaIsTransparency)
        {
            importer.alphaIsTransparency = true;
            dirty = true;
        }
        if (importer.wrapMode != TextureWrapMode.Clamp)
        {
            importer.wrapMode = TextureWrapMode.Clamp;
            dirty = true;
        }

        if (dirty) importer.SaveAndReimport();
    }

    [MenuItem("工具/逐光消散特效/替换大厅标题", false, 4)]
    public static void ReplaceHomeTitle()
    {
        Sprite sprite = LoadSprite("Vfx/Textures/title_caikuai_zhuguang");
        if (sprite == null)
        {
            EditorUtility.DisplayDialog("找不到标题图",
                "请把标题图放到 Assets/Resources/Vfx/Textures/title_caikuai_zhuguang.png", "好");
            return;
        }

        const string scenePath = "Assets/Scenes/Game.unity";
        Scene scene = SceneManager.GetActiveScene();

        if (scene.path != scenePath)
        {
            if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;
            scene = EditorSceneManager.OpenScene(scenePath, OpenSceneMode.Single);
        }

        Transform title = FindTitle(scene);
        if (title == null)
        {
            EditorUtility.DisplayDialog("找不到标题节点",
                "场景里没找到 Canvas/HomeView/Content/HomeScreen/Title。", "好");
            return;
        }

        Image image = title.GetComponent<Image>();
        RectTransform rt = title as RectTransform;
        if (image == null || rt == null) return;

        image.sprite = sprite;
        image.type = Image.Type.Simple;
        image.preserveAspect = true;

        // 新标题是横排单行（2048x640），按宽度换算高度，别拉变形。
        // 宽度沿用原书法标题的 808（大厅画布 1216 设计宽，两侧各留约 200），高度约 252
        float ratio = sprite.rect.height / Mathf.Max(1f, sprite.rect.width);
        const float width = 808f;
        rt.sizeDelta = new Vector2(width, width * ratio);
        rt.anchoredPosition = new Vector2(0f, 45f);

        EditorUtility.SetDirty(image);
        EditorSceneManager.MarkSceneDirty(scene);
        EditorSceneManager.SaveScene(scene);
        AssetDatabase.SaveAssets();

        Selection.activeObject = sprite;
        Debug.Log("[逐光消散] 大厅标题已替换为「彩块逐光消散」，尺寸 " + rt.sizeDelta);
    }

    private static Transform FindTitle(Scene scene)
    {
        GameObject[] roots = scene.GetRootGameObjects();
        for (int i = 0; i < roots.Length; i++)
        {
            Transform t = roots[i].transform.Find("Canvas/HomeView/Content/HomeScreen/Title");
            if (t == null && roots[i].name == "Canvas")
                t = roots[i].transform.Find("HomeView/Content/HomeScreen/Title");
            if (t != null) return t;
        }
        return null;
    }

    private static Material EnsureFlowMaterial()
    {
        Material existing = AssetDatabase.LoadAssetAtPath<Material>(FlowMaterial);
        if (existing != null) return existing;

        if (AssetDatabase.LoadAssetAtPath<Material>(SourceMaterial) == null)
        {
            Debug.LogWarning("[逐光消散] 找不到 " + SourceMaterial + "，改用内置加色 shader 新建材质。");
            Shader shader = Shader.Find("Legacy Shaders/Particles/Additive");
            if (shader == null) shader = Shader.Find("Sprites/Default");
            Material created = new Material(shader);
            AssetDatabase.CreateAsset(created, FlowMaterial);
            return created;
        }

        if (!AssetDatabase.CopyAsset(SourceMaterial, FlowMaterial))
        {
            Debug.LogWarning("[逐光消散] 复制材质失败，直接引用原材质。");
            return AssetDatabase.LoadAssetAtPath<Material>(SourceMaterial);
        }

        AssetDatabase.ImportAsset(FlowMaterial);
        return AssetDatabase.LoadAssetAtPath<Material>(FlowMaterial);
    }

    private static GameObject SaveAndDestroy(GameObject root, string path)
    {
        GameObject prefab = PrefabUtility.SaveAsPrefabAsset(root, path, out bool success);
        Object.DestroyImmediate(root);

        if (!success)
        {
            Debug.LogError("[逐光消散] 保存失败：" + path);
            return null;
        }
        return prefab;
    }

    private static void EnsureFolder(string folder)
    {
        if (AssetDatabase.IsValidFolder(folder)) return;

        string parent = Path.GetDirectoryName(folder).Replace('\\', '/');
        string leaf = Path.GetFileName(folder);
        if (!AssetDatabase.IsValidFolder(parent)) EnsureFolder(parent);
        AssetDatabase.CreateFolder(parent, leaf);
    }
}
