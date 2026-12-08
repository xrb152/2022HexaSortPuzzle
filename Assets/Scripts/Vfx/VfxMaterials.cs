using UnityEngine;

/// <summary>
/// 特效材质取用入口。
/// 优先用 Resources/Vfx/FlowAdditive（编辑器菜单会从 Assets/Material/sparkle_ADD.mat 复制一份过来），
/// 万一没生成，再按内置 shader 名兜底创建，保证任何情况下都有材质可用。
/// </summary>
public static class VfxMaterials
{
    private static Material additive;

    public static Material Additive
    {
        get
        {
            if (additive != null) return additive;

            additive = Resources.Load<Material>("Vfx/FlowAdditive");
            if (additive != null) return additive;

            Shader shader = FindShader(
                "Legacy Shaders/Particles/Additive",
                "Particles/Additive",
                "Mobile/Particles/Additive",
                "Legacy Shaders/Particles/Alpha Blended",
                "Sprites/Default");

            if (shader != null)
            {
                additive = new Material(shader);
                additive.name = "FlowAdditive(runtime)";

                // 没跑过「生成预制体」菜单时，直接从 Resources 里拿流光贴图，效果才完整
                Texture2D streak = Resources.Load<Texture2D>("Vfx/Textures/vfx_streak_01");
                if (streak != null) additive.mainTexture = streak;
            }
            else
            {
                Debug.LogWarning("[特效] 找不到加色混合 shader，流光会退回默认材质。");
            }

            return additive;
        }
    }

    private static Shader FindShader(params string[] names)
    {
        for (int i = 0; i < names.Length; i++)
        {
            Shader shader = Shader.Find(names[i]);
            if (shader != null) return shader;
        }
        return null;
    }
}
