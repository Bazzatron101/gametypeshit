using System.Linq;
using HunterSystem.Game;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

namespace HunterSystem.Tests
{
    /// <summary>Rendering headroom (ticket 170): the GPU Resident Drawer, STP upscaling on Low and Medium, shadows spent carefully, and buildings that stop at a distance.</summary>
    public class RenderHeadroomTest
    {
        private static UniversalRenderPipelineAsset Pipeline(string name) => AssetDatabase.LoadAssetAtPath<UniversalRenderPipelineAsset>($"Assets/Settings/{name}.asset");

        [TestCase("PC_Low_RPAsset")]
        [TestCase("PC_Medium_RPAsset")]
        [TestCase("PC_RPAsset")]
        public void EveryPcLevelUsesTheGpuResidentDrawer(string name)
        {
            Assert.That(new SerializedObject(Pipeline(name)).FindProperty("m_GPUResidentDrawerMode").intValue, Is.EqualTo(1), "instanced drawing");
        }

        [TestCase("PC_Medium_RPAsset")]
        [TestCase("PC_RPAsset")]
        public void MediumAndHighCullWithTheGpu(string name)
        {
            Assert.That(new SerializedObject(Pipeline(name)).FindProperty("m_GPUResidentDrawerEnableOcclusionCullingInCameras").boolValue, Is.True);
        }

        [TestCase("PC_Low_RPAsset", 0.67f)]
        [TestCase("PC_Medium_RPAsset", 0.75f)]
        public void LowAndMediumUpscaleWithStpAndDrawNoMsaa(string name, float scale)
        {
            var asset = Pipeline(name);
            Assert.That(asset.upscalingFilter, Is.EqualTo(UpscalingFilterSelection.STP));
            Assert.That(asset.msaaSampleCount, Is.EqualTo(1), "STP does its own anti-aliasing");
            Assert.That(asset.renderScale, Is.EqualTo(scale).Within(0.001f));
        }

        [Test]
        public void HighStaysAtFullSizeWithMsaaAndThreeCascades()
        {
            var asset = Pipeline("PC_RPAsset");
            Assert.That(asset.renderScale, Is.EqualTo(1f));
            Assert.That(asset.msaaSampleCount, Is.EqualTo(4));
            Assert.That(asset.shadowCascadeCount, Is.EqualTo(3));
        }

        [Test]
        public void TheLowerLevelsDrawBuildingsNearer()
        {
            var levels = new[] { "Low", "Medium", "High" };
            var bias = levels.Select(n => { QualitySettings.SetQualityLevel(System.Array.IndexOf(QualitySettings.names, n), false); return QualitySettings.lodBias; }).ToArray();
            Assert.That(bias[0], Is.LessThan(bias[1]));
            Assert.That(bias[1], Is.LessThan(bias[2]));
            Assert.That(bias[2], Is.EqualTo(EnvironmentView.HighLodBias), "the cut-off height is worked out for High");
        }

        [Test]
        public void ABuildingIsCulledPastItsDistanceAndKeptInsideIt()
        {
            // A 10 m building with a 900 m reach on High (bias 2): hidden when its screen height, times the bias, falls below the cut-off.
            var cut = EnvironmentView.CullHeight(10f, 900f);
            float HeightAt(float distance) => 10f / (2f * distance * Mathf.Tan(30f * Mathf.Deg2Rad));
            Assert.That(HeightAt(800f) * EnvironmentView.HighLodBias, Is.GreaterThan(cut), "drawn inside its reach");
            Assert.That(HeightAt(1000f) * EnvironmentView.HighLodBias, Is.LessThan(cut), "culled past it");
            Assert.That(EnvironmentView.CullHeight(10f, 2500f), Is.LessThan(cut), "a castle with a long reach is cut later (a smaller height)");
        }

        [Test]
        public void SmallDressingCastsNoShadowAndTreesAndBuildingsStillDo()
        {
            var environment = AssetDatabase.FindAssets("t:EnvironmentAsset").Select(g => AssetDatabase.LoadAssetAtPath<EnvironmentAsset>(AssetDatabase.GUIDToAssetPath(g))).FirstOrDefault();
            if (environment == null) Assert.Ignore("no environment asset in this project");
            foreach (var id in new[] { "grass", "bush", "rock" })
                foreach (var kind in environment.props.Where(p => p.id == id)) Assert.That(kind.castShadows, Is.False, $"{id} casts no shadow");
            foreach (var id in new[] { "pine", "leafy-tree", "boulder" })
                foreach (var kind in environment.props.Where(p => p.id == id)) Assert.That(kind.castShadows, Is.True, $"{id} keeps its shadow");
        }

        [Test]
        public void TheKeepAndTheTowerReachFartherThanAHouse()
        {
            var environment = AssetDatabase.FindAssets("t:EnvironmentAsset").Select(g => AssetDatabase.LoadAssetAtPath<EnvironmentAsset>(AssetDatabase.GUIDToAssetPath(g))).FirstOrDefault();
            if (environment == null) Assert.Ignore("no environment asset in this project");
            var house = environment.buildings.First(b => b.role == "house");
            foreach (var role in new[] { "keep", "tower" })
                foreach (var kind in environment.buildings.Where(b => b.role == role && !b.instanced)) Assert.That(kind.farDistance, Is.GreaterThan(house.farDistance), role);
        }
    }
}
