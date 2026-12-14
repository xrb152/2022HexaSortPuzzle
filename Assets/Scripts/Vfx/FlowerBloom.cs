using UnityEngine;

/// <summary>
/// 消除一摞方块时，在消除位置开出一朵花。
/// 用来把「同名不同内容的玩法」和游戏名「庭前静候花开」绑在一起：
/// 玩家每清掉一摞，庭院里就开一朵花，名字里的「花开」在玩法上有实际落点。
/// 纯表现层，不影响任何判定；拿不到贴图时直接跳过。
/// </summary>
public static class FlowerBloom
{
    // 多张变体随机取一张，每次开花形态不同；末尾的 flower_bloom 是单张兜底。
    static readonly string[] SpriteResPaths =
    {
        "ArtTheme/flower_bloom_1",
        "ArtTheme/flower_bloom_2",
        "ArtTheme/flower_bloom_3",
        "ArtTheme/flower_bloom_4",
        "ArtTheme/flower_bloom",
    };

    static Sprite[] _sprites;
    static bool _tried;

    /// <param name="worldPos">消除位置</param>
    /// <param name="color">方块颜色，花朵会按它染色</param>
    /// <param name="size">花朵可见直径（世界单位）。贴图四周留了 8% 空白，
    /// 所以这里取 2.05，实际画出来的花约 1.9，略小于方块面内直径 2.13</param>
    public static void Play(Vector3 worldPos, Color color, float size = 2.05f)
    {
        try
        {
            if (!_tried)
            {
                _tried = true;
                var list = new System.Collections.Generic.List<Sprite>(SpriteResPaths.Length);
                for (int i = 0; i < SpriteResPaths.Length; i++)
                {
                    var s = Resources.Load<Sprite>(SpriteResPaths[i]);
                    if (s != null)
                        list.Add(s);
                }
                _sprites = list.ToArray();
                if (_sprites.Length == 0)
                    Debug.LogWarning("[花开] 找不到 Resources/ArtTheme/flower_bloom*，本次不开花");
            }
            if (_sprites == null || _sprites.Length == 0)
                return;

            var sprite = _sprites[Random.Range(0, _sprites.Length)];

            var cam = Camera.main;
            var go = new GameObject("~FlowerBloom");
            var sr = go.AddComponent<SpriteRenderer>();
            sr.sprite = sprite;
            sr.sortingOrder = 200;

            Color tint = Color.Lerp(color, Color.white, 0.45f);
            tint.a = 1f;
            sr.color = tint;

            float spriteW = Mathf.Max(0.0001f, sr.sprite.bounds.size.x);
            float baseScale = size / spriteW;

            Vector3 pos = worldPos;
            if (cam != null)
            {
                // 往镜头方向挪一点，避免被方块挡住
                pos -= cam.transform.forward * 0.8f;
                go.transform.rotation = cam.transform.rotation;
            }
            go.transform.position = pos;
            go.transform.localScale = Vector3.one * baseScale * 0.15f;

            var anim = go.AddComponent<BloomAnim>();
            anim.Init(sr, baseScale, tint);
        }
        catch (System.Exception e)
        {
            Debug.LogWarning("[花开] 播放异常：" + e.Message);
        }
    }

    class BloomAnim : MonoBehaviour
    {
        SpriteRenderer _sr;
        float _baseScale;
        Color _tint;
        float _t;
        const float Life = 1.0f;

        public void Init(SpriteRenderer sr, float baseScale, Color tint)
        {
            _sr = sr;
            _baseScale = baseScale;
            _tint = tint;
        }

        void Update()
        {
            if (_sr == null)
            {
                Destroy(gameObject);
                return;
            }

            _t += Time.deltaTime;

            // 0 ~ 0.13s 迅速撑开（带一点过冲），0.13 ~ 0.22s 回弹
            float s;
            if (_t < 0.13f)
            {
                float k = Mathf.Clamp01(_t / 0.13f);
                s = Mathf.Lerp(0.15f, 1.22f, Mathf.SmoothStep(0f, 1f, k));
            }
            else if (_t < 0.22f)
            {
                float k = Mathf.Clamp01((_t - 0.13f) / 0.09f);
                s = Mathf.Lerp(1.22f, 1.0f, k);
            }
            else
            {
                s = 1.0f;
            }
            transform.localScale = Vector3.one * _baseScale * s;

            // 轻微上浮 + 自转，像花从土里顶出来
            transform.position += Vector3.up * (0.35f * Time.deltaTime);
            transform.Rotate(0f, 0f, 12f * Time.deltaTime, Space.Self);

            // 后半段淡出
            if (_t > Life * 0.55f)
            {
                float k = Mathf.Clamp01((_t - Life * 0.55f) / (Life * 0.45f));
                Color c = _tint;
                c.a = 1f - k;
                _sr.color = c;
            }

            if (_t >= Life)
                Destroy(gameObject);
        }
    }
}
