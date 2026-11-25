using System.Linq;
using HunterSystem.Editor;
using HunterSystem.Game;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

namespace HunterSystem.Tests
{
    /// <summary>Lighting and post-processing (ticket 80): the shared warm look, the render settings, per-gate moods, the graphics quality option and the glow.</summary>
    public class LightingTest
    {
        private static GameContentAsset Content() => AssetDatabase.FindAssets("t:GameContentAsset")
            .Select(g => AssetDatabase.LoadAssetAtPath<GameContentAsset>(AssetDatabase.GUIDToAssetPath(g))).Single();

        // --- The shared look ---------------------------------------------------------------------------------

        [Test]
        public void TheSharedLookHasToneMappingWarmGradingGentleBloomAndALightVignetteAndNothingElse()
        {
            var look = Resources.Load<VolumeProfile>(LightingDirector.LookResource);
            Assert.That(look, Is.Not.Null, "Hunter System > Rendering > Set Up Warm Look");

            Assert.That(look.TryGet(out Tonemapping tone), Is.True);
            Assert.That(tone.mode.value, Is.EqualTo(TonemappingMode.ACES));
            Assert.That(look.TryGet(out ColorAdjustments colour), Is.True);
            Assert.That(colour.colorFilter.value.r, Is.GreaterThan(colour.colorFilter.value.b), "a warm filter");
            Assert.That(look.TryGet(out Bloom bloom), Is.True);
            Assert.That(bloom.intensity.value, Is.InRange(0.1f, 0.8f), "gentle");
            Assert.That(look.TryGet(out Vignette vignette), Is.True);
            Assert.That(vignette.intensity.value, Is.InRange(0.05f, 0.35f), "light");
            Assert.That(look.Has<MotionBlur>() || look.Has<FilmGrain>() || look.Has<LensDistortion>() || look.Has<ChromaticAberration>(), Is.False,
                "motion blur, film grain, lens distortion and chromatic aberration stay off");
        }

        // --- The render settings -----------------------------------------------------------------------------

        private static UniversalRenderPipelineAsset Pipeline(string path) => AssetDatabase.LoadAssetAtPath<UniversalRenderPipelineAsset>(path);

        [Test]
        public void HighHasAntiAliasingSoftShadowsSizedToTheCameraAndSSAOOnTheRenderer()
        {
            var high = Pipeline(RenderLookSetup.HighPipelinePath);

            Assert.That(high.msaaSampleCount, Is.GreaterThan(1), "edges are clean on the hard facets");
            Assert.That(high.supportsSoftShadows, Is.True);
            Assert.That(high.shadowDistance, Is.InRange(60f, 150f), "sized to a third-person camera");
            Assert.That(high.shadowCascadeCount, Is.GreaterThanOrEqualTo(3));
            var renderer = AssetDatabase.LoadAssetAtPath<UniversalRendererData>(RenderLookSetup.HighRendererPath);
            var ssao = renderer.rendererFeatures.OfType<ScreenSpaceAmbientOcclusion>().Single();
            Assert.That(ssao.isActive, Is.True, "the bases of shapes sit on the ground");
        }

        [Test]
        public void TheThreeQualityLevelsAreLowMediumAndHighEachWithItsOwnPipeline()
        {
            Assert.That(QualitySettings.names, Is.EqualTo(new[] { "Low", "Medium", "High" }));
            var high = Pipeline(RenderLookSetup.HighPipelinePath);
            var medium = Pipeline(RenderLookSetup.MediumPipelinePath);
            var low = Pipeline(RenderLookSetup.LowPipelinePath);

            Assert.That(new[] { high, medium, low }.Distinct().Count(), Is.EqualTo(3));
            var mediumRenderer = AssetDatabase.LoadAssetAtPath<UniversalRendererData>(RenderLookSetup.MediumRendererPath);
            Assert.That(mediumRenderer.rendererFeatures.OfType<ScreenSpaceAmbientOcclusion>().All(f => !f.isActive), Is.True, "Medium: SSAO off");
            Assert.That(medium.shadowDistance, Is.LessThan(high.shadowDistance), "Medium: shorter shadows");
            Assert.That(medium.mainLightShadowmapResolution, Is.LessThan(high.mainLightShadowmapResolution), "and lower resolution");
            Assert.That(low.renderScale, Is.LessThan(1f), "Low: a lower render scale");
            Assert.That(low.shadowDistance, Is.LessThanOrEqualTo(medium.shadowDistance));
            Assert.That(GraphicsQuality.BloomOn(GraphicsLevel.Low), Is.False, "Low: bloom off");
            Assert.That(GraphicsQuality.BloomOn(GraphicsLevel.Medium) && GraphicsQuality.BloomOn(GraphicsLevel.High), Is.True);
        }

        // --- The quality option -------------------------------------------------------------------------------

        [Test]
        public void TheQualityIsHighUntilPickedIsKeptAndTakesEffectAtOnce()
        {
            var had = PlayerPrefs.HasKey(GraphicsQuality.PrefsKey) ? PlayerPrefs.GetInt(GraphicsQuality.PrefsKey) : (int?)null;
            var level = QualitySettings.GetQualityLevel();
            var heard = new System.Collections.Generic.List<GraphicsLevel>();
            void Hear(GraphicsLevel l) => heard.Add(l);
            try
            {
                PlayerPrefs.DeleteKey(GraphicsQuality.PrefsKey);
                Assert.That(GraphicsQuality.Current, Is.EqualTo(GraphicsLevel.High), "High by default");

                GraphicsQuality.Changed += Hear;
                GraphicsQuality.Set(GraphicsLevel.Low);
                Assert.That(GraphicsQuality.Current, Is.EqualTo(GraphicsLevel.Low), "saved between sessions");
                Assert.That(PlayerPrefs.GetInt(GraphicsQuality.PrefsKey), Is.EqualTo((int)GraphicsLevel.Low));
                Assert.That(QualitySettings.GetQualityLevel(), Is.EqualTo(0), "the Low quality level, at once, with no restart");
                GraphicsQuality.Set(GraphicsLevel.Medium);
                Assert.That(QualitySettings.GetQualityLevel(), Is.EqualTo(1));
                Assert.That(heard, Is.EqualTo(new[] { GraphicsLevel.Low, GraphicsLevel.Medium }));
            }
            finally
            {
                GraphicsQuality.Changed -= Hear;
                if (had.HasValue) PlayerPrefs.SetInt(GraphicsQuality.PrefsKey, had.Value); else PlayerPrefs.DeleteKey(GraphicsQuality.PrefsKey);
                QualitySettings.SetQualityLevel(level, true);
            }
        }

        [Test]
        public void TheNextLevelWrapsRoundFromHighToLow()
        {
            Assert.That(GraphicsQuality.Next(GraphicsLevel.Low), Is.EqualTo(GraphicsLevel.Medium));
            Assert.That(GraphicsQuality.Next(GraphicsLevel.Medium), Is.EqualTo(GraphicsLevel.High));
            Assert.That(GraphicsQuality.Next(GraphicsLevel.High), Is.EqualTo(GraphicsLevel.Low));
        }

        // --- Moods ---------------------------------------------------------------------------------------------

        private static float Luminance(Color c) => 0.299f * c.r + 0.587f * c.g + 0.114f * c.b;

        [Test]
        public void EveryGateNamesAMoodThatExistsAndTheOverworldHasOne()
        {
            var content = Content();
            var overworld = content.LightingMoodById(LightingMoodAsset.OverworldId);
            Assert.That(overworld, Is.Not.Null, "the guild town and the open world's mood");

            foreach (var gate in content.Gates)
            {
                Assert.That(gate.LightingMood, Is.Not.Null, $"{gate.Id} has a mood");
                Assert.That(content.LightingMoodById(gate.ToDefinition(new System.Collections.Generic.Dictionary<ScriptableObject, HunterSystem.Simulation.EnemyDefinition>()).MoodId), Is.SameAs(gate.LightingMood), $"{gate.Id}: the definition carries its id");
            }
            Assert.That(content.Gates.Select(g => g.LightingMood.Id).Distinct().Count(), Is.GreaterThanOrEqualTo(4), "the warren, the hollow, the trials and the battlefield each look their own way");
        }

        [Test]
        public void GatesAreDarkerAndCloserThanTheOverworldButFightsStayReadable()
        {
            var content = Content();
            var overworld = content.LightingMoodById(LightingMoodAsset.OverworldId);

            foreach (var gate in content.Gates)
            {
                var mood = gate.LightingMood;
                Assert.That(Luminance(mood.AmbientColour), Is.LessThan(Luminance(overworld.AmbientColour)), $"{mood.Id}: darker");
                Assert.That(mood.FogDensity, Is.GreaterThan(overworld.FogDensity), $"{mood.Id}: closer");
                Assert.That(Luminance(mood.AmbientColour) + mood.SunIntensity * Luminance(mood.SunColour), Is.GreaterThan(0.5f), $"{mood.Id}: still lit enough to read a fight");
                Assert.That(mood.AmbientColour.r, Is.GreaterThanOrEqualTo(mood.AmbientColour.b - 0.05f), $"{mood.Id}: warm and moody, not icy blue");
            }
        }

        [Test]
        public void TheDirectorPutsAMoodOnTheSceneAndTheSunOnlyInAGate()
        {
            var ambient = RenderSettings.ambientLight;
            var fog = (RenderSettings.fog, RenderSettings.fogColor, RenderSettings.fogDensity, RenderSettings.fogMode, RenderSettings.ambientMode);
            var sunGo = new GameObject("Test sun");
            var sun = sunGo.AddComponent<Light>();
            sun.type = LightType.Directional;
            var previousSun = RenderSettings.sun;
            RenderSettings.sun = sun;
            sun.color = Color.white;
            sun.intensity = 3f;
            var directorGo = new GameObject("Test director");
            try
            {
                var director = directorGo.AddComponent<LightingDirector>();
                var mood = ScriptableObject.CreateInstance<LightingMoodAsset>();
                mood.Set("t", "T", new Color(1f, 0.5f, 0.2f), 0.6f, new Vector2(30f, 100f), new Color(0.3f, 0.2f, 0.1f), true, new Color(0.1f, 0.05f, 0f), 0.02f, -0.2f, 4f, 0.7f, 0.33f);

                director.Apply(mood, inGate: false);
                Assert.That(RenderSettings.ambientLight, Is.EqualTo(mood.AmbientColour), "ambient");
                Assert.That(RenderSettings.fog, Is.True);
                Assert.That(RenderSettings.fogDensity, Is.EqualTo(0.02f).Within(1e-6f));
                Assert.That(sun.intensity, Is.EqualTo(3f), "outside a gate the day-night clock owns the sun");

                director.Apply(mood, inGate: true);
                Assert.That(sun.intensity, Is.EqualTo(0.6f).Within(1e-5f), "in a gate the mood's sun");
                Assert.That(sun.color, Is.EqualTo(mood.SunColour));
                Assert.That(sun.transform.rotation.eulerAngles.x, Is.EqualTo(30f).Within(0.01f));

                director.Look.TryGet(out Vignette vignette);
                director.Look.TryGet(out ColorAdjustments colour);
                director.Look.TryGet(out Bloom bloom);
                Assert.That(vignette.intensity.value, Is.EqualTo(0.33f).Within(1e-5f), "the mood's nudges ride on the shared look");
                Assert.That(colour.postExposure.value, Is.EqualTo(-0.2f).Within(1e-5f));
                Assert.That(bloom.intensity.value, Is.EqualTo(0.7f).Within(1e-5f));
                Assert.That(director.Volume.isGlobal, Is.True, "one global volume");
                Assert.That(director.LookIsClean(), Is.True);
                Assert.That(Resources.Load<VolumeProfile>(LightingDirector.LookResource).TryGet(out Vignette shared) && Mathf.Abs(shared.intensity.value - 0.33f) > 1e-4f, Is.True, "the asset itself is never changed");
                Object.DestroyImmediate(mood);
            }
            finally
            {
                Object.DestroyImmediate(directorGo);
                RenderSettings.sun = previousSun;
                Object.DestroyImmediate(sunGo);
                RenderSettings.ambientLight = ambient;
                RenderSettings.fog = fog.fog; RenderSettings.fogColor = fog.fogColor; RenderSettings.fogDensity = fog.fogDensity; RenderSettings.fogMode = fog.fogMode; RenderSettings.ambientMode = fog.ambientMode;
            }
        }

        [Test]
        public void BloomIsOffOnLowOnlyAndTheLookStaysTheSameOtherwise()
        {
            var had = PlayerPrefs.HasKey(GraphicsQuality.PrefsKey) ? PlayerPrefs.GetInt(GraphicsQuality.PrefsKey) : (int?)null;
            var level = QualitySettings.GetQualityLevel();
            var directorGo = new GameObject("Test director");
            try
            {
                GraphicsQuality.Set(GraphicsLevel.Low);
                var director = directorGo.AddComponent<LightingDirector>();
                var mood = Content().LightingMoodById(LightingMoodAsset.OverworldId);
                director.Apply(mood, false);
                director.Look.TryGet(out Bloom bloom);
                Assert.That(bloom.active, Is.False, "Low: no bloom");

                GraphicsQuality.Set(GraphicsLevel.High);
                director.Apply(mood, false);
                Assert.That(bloom.active, Is.True, "High: bloom");
            }
            finally
            {
                Object.DestroyImmediate(directorGo);
                if (had.HasValue) PlayerPrefs.SetInt(GraphicsQuality.PrefsKey, had.Value); else PlayerPrefs.DeleteKey(GraphicsQuality.PrefsKey);
                QualitySettings.SetQualityLevel(level, true);
            }
        }

        // --- Materials and glow ----------------------------------------------------------------------------------

        [Test]
        public void GreyboxMaterialsHaveSmoothnessAndMetallicSetOnPurposeAndTheGlowingOnesEmit()
        {
            var checkedAny = 0;
            foreach (var guid in AssetDatabase.FindAssets("t:Material", new[] { "Assets/Art/Materials" }))
            {
                var path = AssetDatabase.GUIDToAssetPath(guid);
                var material = AssetDatabase.LoadAssetAtPath<Material>(path);
                if (!material.HasProperty("_Smoothness") || !material.HasProperty("_Metallic") || !material.shader.name.StartsWith("Universal Render Pipeline")) continue;
                var name = System.IO.Path.GetFileNameWithoutExtension(path);
                checkedAny++;
                Assert.That(material.GetFloat("_Metallic"), Is.EqualTo(0f), $"{name}: not metal");
                Assert.That(material.GetFloat("_Smoothness"), Is.InRange(0.05f, 0.2f), $"{name}: matte, set on purpose");
                if (RenderLookSetup.Glows(name))
                {
                    Assert.That(material.IsKeywordEnabled("_EMISSION"), Is.True, $"{name} glows");
                    Assert.That(material.GetColor("_EmissionColor").maxColorComponent, Is.GreaterThan(material.GetColor("_BaseColor").maxColorComponent), $"{name}: brighter than its colour, so bloom picks it up");
                }
            }
            Assert.That(checkedAny, Is.GreaterThan(5));
            Assert.That(RenderLookSetup.Glows("Greybox_Portal"), Is.True, "gate portals glow");
            Assert.That(SkillEffectsView.EmissionBoost, Is.GreaterThan(1f), "skill effects glow");
        }

        [Test]
        public void ALegendaryPieceGlowsAndKeepsItsOwnColour()
        {
            var piece = GameObject.CreatePrimitive(PrimitiveType.Cube);
            try
            {
                var renderer = piece.GetComponent<Renderer>();
                var block = new MaterialPropertyBlock();
                block.SetColor("_BaseColor", Color.red);
                renderer.SetPropertyBlock(block);

                var glow = LegendaryGlow.AddTo(piece);
                typeof(LegendaryGlow).GetMethod("Update", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance).Invoke(glow, null);

                var read = new MaterialPropertyBlock();
                renderer.GetPropertyBlock(read);
                Assert.That(read.GetColor("_BaseColor"), Is.EqualTo(Color.red), "its own colour is kept");
                Assert.That(read.GetColor("_EmissionColor").maxColorComponent, Is.GreaterThan(0.5f), "and it glows gold");
            }
            finally { Object.DestroyImmediate(piece); }
        }
    }
}
