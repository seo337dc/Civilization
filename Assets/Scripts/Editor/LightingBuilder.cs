using System.Collections.Generic;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

namespace CivEditor
{
    /// <summary>Sun, sky, fog and colour grading of each episode, on top of one shared setup.</summary>
    public static partial class EP1SceneBuilder
    {
        static void ConfigurePipeline()
        {
            var assets = new List<UniversalRenderPipelineAsset>();
            if (GraphicsSettings.defaultRenderPipeline is UniversalRenderPipelineAsset d) assets.Add(d);
            for (int i = 0; i < QualitySettings.count; i++)
                if (QualitySettings.GetRenderPipelineAssetAt(i) is UniversalRenderPipelineAsset q && !assets.Contains(q))
                    assets.Add(q);

            foreach (var a in assets)
            {
                a.shadowDistance = 140f;
                var so = new SerializedObject(a);
                var p = so.FindProperty("m_AdditionalLightShadowsSupported");
                if (p != null) p.boolValue = true;
                var s = so.FindProperty("m_SoftShadowsSupported");
                if (s != null) s.boolValue = true;
                so.ApplyModifiedPropertiesWithoutUndo();
                EditorUtility.SetDirty(a);
            }
        }

        // ============================================================ the two moods

        /// <summary>EP.1: sunset.</summary>
        static Light BuildLighting()
        {
            var sun = SunLight(new Color(1f, 0.72f, 0.46f), 2.6f, new Vector3(12f, 180f, 0f), 0.85f); // low sun straight down the street → backlit hero
            var sky = ProceduralSky("SunsetSky", 1.2f, 1.75f, 0.06f, 4f, new Color(0.55f, 0.5f, 0.5f), new Color(0.32f, 0.26f, 0.22f));
            SetSky(sun, sky, new Color(0.85f, 0.76f, 0.72f), new Color(0.8f, 0.62f, 0.48f), new Color(0.34f, 0.28f, 0.22f));
            SetFog(new Color(0.8f, 0.6f, 0.44f), 18f, 230f);
            NoBakedLight("Lighting");
            AddPostProcess("PostProcess", new Grade
            {
                bloom = 0.75f, bloomScatter = 0.72f, bloomTint = new Color(1f, 0.85f, 0.7f),
                exposure = 0.55f, contrast = 14f, saturation = -10f, filter = new Color(1f, 0.94f, 0.86f),
                shadows = new Color(0.48f, 0.5f, 0.54f), highlights = new Color(1f, 0.72f, 0.48f), balance = 10f,
                vignette = 0.32f, grain = 0.18f,
            });
            return sun;
        }

        /// <summary>EP.0: cold misty morning.</summary>
        static Light BuildMorningLighting()
        {
            var sun = SunLight(new Color(1f, 0.88f, 0.74f), 2.4f, new Vector3(24f, 205f, 0f), 0.8f); // low morning sun, lights the shop facade
            var sky = ProceduralSky("MorningSky", 1.15f, 1.05f, 0.045f, 5f, new Color(0.52f, 0.56f, 0.6f), new Color(0.36f, 0.35f, 0.33f));
            SetSky(sun, sky, new Color(0.74f, 0.79f, 0.86f), new Color(0.56f, 0.58f, 0.6f), new Color(0.26f, 0.25f, 0.23f));
            SetFog(new Color(0.72f, 0.75f, 0.78f), 15f, 270f);
            NoBakedLight("Lighting_EP0");
            AddPostProcess("PostProcess_EP0", new Grade
            {
                bloom = 0.6f, bloomScatter = 0.75f, bloomTint = Color.white,
                exposure = 0.7f, contrast = 12f, saturation = -20f, filter = new Color(0.95f, 0.98f, 1f),
                shadows = new Color(0.45f, 0.52f, 0.58f), highlights = new Color(1f, 0.9f, 0.78f), balance = 0f,
                vignette = 0.3f, grain = 0.2f,
            });
            return sun;
        }

        // ============================================================ shared setup

        static Light SunLight(Color c, float intensity, Vector3 euler, float shadowStrength = 1f)
        {
            var sun = AddLight("Sun", null, Vector3.zero, LightType.Directional, c, intensity, 10f);
            sun.shadows = LightShadows.Soft;
            sun.shadowStrength = shadowStrength;
            sun.transform.rotation = Quaternion.Euler(euler);
            return sun;
        }

        static Material ProceduralSky(string asset, float exposure, float atmosphere, float sunSize, float sunConvergence, Color tint, Color ground)
        {
            var sky = new Material(Shader.Find("Skybox/Procedural"));
            sky.SetFloat("_SunDisk", 2f);
            sky.SetFloat("_SunSize", sunSize);
            sky.SetFloat("_SunSizeConvergence", sunConvergence);
            sky.SetFloat("_AtmosphereThickness", atmosphere);
            sky.SetColor("_SkyTint", tint);
            sky.SetColor("_GroundColor", ground);
            sky.SetFloat("_Exposure", exposure);
            AssetDatabase.CreateAsset(sky, $"{Gen}/Materials/{asset}.mat");
            return sky;
        }

        static void SetSky(Light sun, Material sky, Color ambientSky, Color ambientEquator, Color ambientGround)
        {
            RenderSettings.skybox = sky;
            RenderSettings.sun = sun;
            RenderSettings.ambientMode = AmbientMode.Trilight;
            RenderSettings.ambientSkyColor = ambientSky;
            RenderSettings.ambientEquatorColor = ambientEquator;
            RenderSettings.ambientGroundColor = ambientGround;
        }

        static void SetFog(Color c, float start, float end)
        {
            RenderSettings.fog = true;
            RenderSettings.fogMode = FogMode.Linear;
            RenderSettings.fogStartDistance = start;
            RenderSettings.fogEndDistance = end;
            RenderSettings.fogColor = c;
        }

        static void NoBakedLight(string asset)
        {
            var ls = new LightingSettings { bakedGI = false };
            AssetDatabase.CreateAsset(ls, $"{Gen}/{asset}.lighting");
            Lightmapping.lightingSettings = ls;
        }

        struct Grade
        {
            public float bloom, bloomScatter, exposure, contrast, saturation, balance, vignette, grain;
            public Color bloomTint, filter, shadows, highlights;
        }

        static Volume AddVolume(VolumeProfile profile)
        {
            var vol = new GameObject("PostProcess").AddComponent<Volume>();
            vol.isGlobal = true;
            vol.sharedProfile = profile;
            return vol;
        }

        static void AddPostProcess(string asset, Grade g)
        {
            var prof = ScriptableObject.CreateInstance<VolumeProfile>();
            AssetDatabase.CreateAsset(prof, $"{Gen}/{asset}.asset");
            prof.Add<Tonemapping>(true).mode.Override(TonemappingMode.ACES);
            var bloom = prof.Add<Bloom>(true);
            bloom.intensity.Override(g.bloom);
            bloom.threshold.Override(1f);
            bloom.scatter.Override(g.bloomScatter);
            bloom.tint.Override(g.bloomTint);
            var ca = prof.Add<ColorAdjustments>(true);
            ca.postExposure.Override(g.exposure);
            ca.contrast.Override(g.contrast);
            ca.saturation.Override(g.saturation);
            ca.colorFilter.Override(g.filter);
            var st = prof.Add<SplitToning>(true);
            st.shadows.Override(g.shadows);
            st.highlights.Override(g.highlights);
            st.balance.Override(g.balance);
            var vg = prof.Add<Vignette>(true);
            vg.intensity.Override(g.vignette);
            vg.smoothness.Override(0.45f);
            var fg = prof.Add<FilmGrain>(true);
            fg.type.Override(FilmGrainLookup.Thin1);
            fg.intensity.Override(g.grain);
            foreach (var c in prof.components) AssetDatabase.AddObjectToAsset(c, prof);
            EditorUtility.SetDirty(prof);
            AddVolume(prof);
        }
    }
}
