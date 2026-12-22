using System.Collections.Generic;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;

namespace CivEditor
{
    /// <summary>Material makers shared by every builder. The name is also the asset path, so it must be unique.</summary>
    public static partial class EP1SceneBuilder
    {
        /// <summary>World-space tile size of textured materials (used when <see cref="MergeGroup"/> lays out UVs).</summary>
        static readonly Dictionary<Material, float> worldUV = new();

        static Material Mat(string name, Color c, float smooth = 0.12f, float metal = 0f)
        {
            var m = new Material(Shader.Find("Universal Render Pipeline/Lit"));
            m.SetColor("_BaseColor", c);
            m.SetFloat("_Smoothness", smooth);
            m.SetFloat("_Metallic", metal);
            AssetDatabase.CreateAsset(m, $"{Gen}/Materials/{name}.mat");
            return m;
        }

        static Material TexMat(string name, Texture2D albedo, Texture2D normal, Color tint, float tile, float smooth = 0.06f)
        {
            var m = Mat(name, tint, smooth);
            m.SetTexture("_BaseMap", albedo);
            m.SetTexture("_BumpMap", normal);
            m.SetFloat("_BumpScale", 1f);
            m.EnableKeyword("_NORMALMAP");
            worldUV[m] = tile;
            EditorUtility.SetDirty(m);
            return m;
        }

        static Material CutoutMat(string name, Texture2D tex, Color tint)
        {
            var m = Mat(name, tint, 0.12f);
            m.SetTexture("_BaseMap", tex);
            m.SetFloat("_AlphaClip", 1f);
            m.SetFloat("_Cutoff", 0.45f);
            m.EnableKeyword("_ALPHATEST_ON");
            m.SetFloat("_Cull", 0f);
            m.doubleSidedGI = true;
            m.renderQueue = (int)RenderQueue.AlphaTest;
            m.SetOverrideTag("RenderType", "TransparentCutout");
            EditorUtility.SetDirty(m);
            return m;
        }

        static Material TransparentMat(string name, Texture2D tex, Color tint)
        {
            var m = Mat(name, tint, 0.05f);
            m.SetTexture("_BaseMap", tex);
            SetTransparent(m, false);
            EditorUtility.SetDirty(m);
            return m;
        }

        static Material MeshTexMat(string name, Texture2D albedo, Texture2D normal, Color tint, float smooth = 0.05f)
        {
            var m = Mat(name, tint, smooth);
            m.SetTexture("_BaseMap", albedo);
            if (normal)
            {
                m.SetTexture("_BumpMap", normal);
                m.EnableKeyword("_NORMALMAP");
            }
            EditorUtility.SetDirty(m);
            return m;
        }

        static Material UnlitMat(string name, Color c)
        {
            var m = new Material(Shader.Find("Universal Render Pipeline/Unlit")) { name = name };
            m.SetColor("_BaseColor", c);
            AssetDatabase.CreateAsset(m, $"{Gen}/Materials/{name}.mat");
            return m;
        }

        static Material ParticleMat(string name, Texture2D tex, Color c, bool additive)
        {
            var m = new Material(Shader.Find("Universal Render Pipeline/Particles/Unlit"));
            m.SetTexture("_BaseMap", tex);
            m.SetColor("_BaseColor", c);
            SetTransparent(m, additive);
            AssetDatabase.CreateAsset(m, $"{Gen}/Materials/{name}.mat");
            return m;
        }

        static void SetTransparent(Material m, bool additive)
        {
            m.SetFloat("_Surface", 1f);
            m.SetFloat("_Blend", additive ? 2f : 0f);
            m.SetFloat("_SrcBlend", (float)BlendMode.SrcAlpha);
            m.SetFloat("_DstBlend", (float)(additive ? BlendMode.One : BlendMode.OneMinusSrcAlpha));
            m.SetFloat("_SrcBlendAlpha", (float)BlendMode.One);
            m.SetFloat("_DstBlendAlpha", (float)(additive ? BlendMode.One : BlendMode.OneMinusSrcAlpha));
            m.SetFloat("_ZWrite", 0f);
            m.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");
            m.SetOverrideTag("RenderType", "Transparent");
            m.renderQueue = (int)RenderQueue.Transparent;
        }
    }
}
