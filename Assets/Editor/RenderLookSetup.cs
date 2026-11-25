using System.Linq;
using HunterSystem.Game;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

namespace HunterSystem.Editor
{
    /// <summary>
    /// The render settings behind ticket 80's warm and moody look. Makes (once) the shared post-processing look, tunes the High pipeline asset
    /// (anti-aliasing, soft shadows sized to the camera, stable cascades, SSAO on), makes the Medium and Low pipeline assets and sets the project's
    /// three quality levels, Low, Medium and High, to them. Safe to run again: what already exists keeps its values (tune them in the Inspector).
    /// Run it with Hunter System > Rendering > Set Up Warm Look, or in batch mode:
    /// Unity -batchmode -quit -projectPath . -executeMethod HunterSystem.Editor.RenderLookSetup.SetUpBatch
    /// </summary>
    public static class RenderLookSetup
    {
        public const string LookPath = "Assets/Resources/WarmMoodyLook.asset";
        public const string HighPipelinePath = "Assets/Settings/PC_RPAsset.asset";
        public const string HighRendererPath = "Assets/Settings/PC_Renderer.asset";
        public const string MediumPipelinePath = "Assets/Settings/PC_Medium_RPAsset.asset";
        public const string MediumRendererPath = "Assets/Settings/PC_Medium_Renderer.asset";
        public const string LowPipelinePath = "Assets/Settings/PC_Low_RPAsset.asset";

        [MenuItem("Hunter System/Rendering/Set Up Warm Look")]
        public static void SetUpFromMenu()
        {
            SetUp();
            Debug.Log("Render look set up: the shared look in Resources, High, Medium and Low pipeline assets, and the three quality levels.");
        }

        public static void SetUpBatch() => SetUp();

        public static void SetUp()
        {
            MakeLook();
            TuneHigh();
            var medium = MakeMedium();
            var low = MakeLow(medium.renderer);
            SetQualityLevels(AssetDatabase.LoadAssetAtPath<UniversalRenderPipelineAsset>(HighPipelinePath), medium.pipeline, low);
            TuneMaterials();
            AssetDatabase.SaveAssets();
        }

        // --- Materials ---------------------------------------------------------------------------------------

        /// <summary>The materials that glow, so bloom picks them up: skill effects, gate portals and the active checkpoint (ticket 80).</summary>
        public static bool Glows(string name) =>
            name == "Greybox_Portal" || name == "Greybox_CheckpointActive" || name == "Greybox_Fire" || name == "Greybox_SkillArea" || name == "Greybox_SkillCone" || name == "Greybox_Explosion";

        /// <summary>
        /// Smoothness and metallic set on purpose, not left at the default: the flat colours read as matte painted stone, wood and cloth, never shiny
        /// (floors and walls the most matte). A glowing material also gets its emission, in its own colour, a little brighter.
        /// </summary>
        public static void ApplyMaterialLook(Material material, string name)
        {
            if (material.HasProperty("_Smoothness")) material.SetFloat("_Smoothness", name.Contains("Floor") || name.Contains("Wall") ? 0.08f : 0.15f);
            if (material.HasProperty("_Metallic")) material.SetFloat("_Metallic", 0f);
            if (!Glows(name) || !material.HasProperty("_BaseColor")) return;
            material.EnableKeyword("_EMISSION");
            material.globalIlluminationFlags = MaterialGlobalIlluminationFlags.RealtimeEmissive;
            material.SetColor("_EmissionColor", material.GetColor("_BaseColor") * 1.6f);
        }

        /// <summary>Gives every greybox material the look above (the ones made before it too).</summary>
        private static void TuneMaterials()
        {
            foreach (var guid in AssetDatabase.FindAssets("t:Material", new[] { "Assets/Art/Materials" }))
            {
                var path = AssetDatabase.GUIDToAssetPath(guid);
                var material = AssetDatabase.LoadAssetAtPath<Material>(path);
                if (material == null || material.shader == null || !material.shader.name.StartsWith("Universal Render Pipeline")) continue;
                ApplyMaterialLook(material, System.IO.Path.GetFileNameWithoutExtension(path));
                EditorUtility.SetDirty(material);
            }
        }

        // --- The shared look -----------------------------------------------------------------------------

        /// <summary>One global volume's worth of look: tonemapping, warm colour grading, gentle bloom, a light vignette; nothing else.</summary>
        private static void MakeLook()
        {
            if (AssetDatabase.LoadAssetAtPath<VolumeProfile>(LookPath) != null) return;
            if (!AssetDatabase.IsValidFolder("Assets/Resources")) AssetDatabase.CreateFolder("Assets", "Resources");
            var profile = ScriptableObject.CreateInstance<VolumeProfile>();
            AssetDatabase.CreateAsset(profile, LookPath);

            var tonemapping = Add<Tonemapping>(profile);
            tonemapping.mode.Override(TonemappingMode.ACES);

            var colour = Add<ColorAdjustments>(profile);
            colour.postExposure.Override(0f);
            colour.contrast.Override(8f);
            colour.colorFilter.Override(new Color(1f, 0.96f, 0.9f)); // warm
            colour.saturation.Override(10f);

            var bloom = Add<Bloom>(profile);
            bloom.threshold.Override(1f);
            bloom.intensity.Override(0.4f);
            bloom.scatter.Override(0.6f);
            bloom.tint.Override(new Color(1f, 0.95f, 0.85f));

            var vignette = Add<Vignette>(profile);
            vignette.intensity.Override(0.22f);
            vignette.smoothness.Override(0.4f);
            vignette.rounded.Override(false);

            EditorUtility.SetDirty(profile);
            AssetDatabase.SaveAssets();
        }

        private static T Add<T>(VolumeProfile profile) where T : VolumeComponent
        {
            var component = profile.Add<T>(true);
            AssetDatabase.AddObjectToAsset(component, profile);
            return component;
        }

        // --- Pipeline assets -----------------------------------------------------------------------------

        private static SerializedObject Open(string path) => new SerializedObject(AssetDatabase.LoadAssetAtPath<UniversalRenderPipelineAsset>(path));

        private static void Shadows(SerializedObject so, int msaa, float renderScale, float distance, int cascades, int resolution, bool soft)
        {
            so.FindProperty("m_MSAA").intValue = msaa;
            so.FindProperty("m_RenderScale").floatValue = renderScale;
            so.FindProperty("m_ShadowDistance").floatValue = distance;
            so.FindProperty("m_ShadowCascadeCount").intValue = cascades;
            so.FindProperty("m_MainLightShadowmapResolution").intValue = resolution;
            so.FindProperty("m_SoftShadowsSupported").boolValue = soft;
        }

        /// <summary>High: 4x MSAA, 90 m of soft shadows in four cascades (the template's splits, bias and enclosing-sphere cascades, which do not shimmer as the camera moves), SSAO on. Set once.</summary>
        private static void TuneHigh()
        {
            var asset = AssetDatabase.LoadAssetAtPath<UniversalRenderPipelineAsset>(HighPipelinePath);
            if (asset == null) return;
            var so = new SerializedObject(asset);
            if (so.FindProperty("m_MSAA").intValue > 1) return; // already tuned (or by hand)
            Shadows(so, 4, 1f, 90f, 4, 2048, true);
            so.ApplyModifiedPropertiesWithoutUndo();
            EditorUtility.SetDirty(asset);

            var renderer = AssetDatabase.LoadAssetAtPath<UniversalRendererData>(HighRendererPath);
            var ssao = renderer != null ? renderer.rendererFeatures.OfType<ScreenSpaceAmbientOcclusion>().FirstOrDefault() : null;
            if (ssao != null)
            {
                ssao.SetActive(true);
                var ssaoSo = new SerializedObject(ssao);
                ssaoSo.FindProperty("m_Settings.Intensity").floatValue = 0.5f; // the bases of shapes sit on the ground
                ssaoSo.FindProperty("m_Settings.Radius").floatValue = 0.4f;
                ssaoSo.ApplyModifiedPropertiesWithoutUndo();
                EditorUtility.SetDirty(ssao);
                EditorUtility.SetDirty(renderer);
            }
        }

        /// <summary>Medium: a copy of High with no SSAO and shorter, lower-resolution shadows.</summary>
        private static (UniversalRenderPipelineAsset pipeline, UniversalRendererData renderer) MakeMedium()
        {
            if (AssetDatabase.LoadAssetAtPath<UniversalRendererData>(MediumRendererPath) == null) AssetDatabase.CopyAsset(HighRendererPath, MediumRendererPath);
            var renderer = AssetDatabase.LoadAssetAtPath<UniversalRendererData>(MediumRendererPath);
            foreach (var ssao in renderer.rendererFeatures.OfType<ScreenSpaceAmbientOcclusion>()) { ssao.SetActive(false); EditorUtility.SetDirty(ssao); }
            EditorUtility.SetDirty(renderer);

            var created = AssetDatabase.LoadAssetAtPath<UniversalRenderPipelineAsset>(MediumPipelinePath) == null;
            if (created) AssetDatabase.CopyAsset(HighPipelinePath, MediumPipelinePath);
            var pipeline = AssetDatabase.LoadAssetAtPath<UniversalRenderPipelineAsset>(MediumPipelinePath);
            if (created)
            {
                var so = new SerializedObject(pipeline);
                Shadows(so, 2, 1f, 35f, 2, 1024, true);
                PointAt(so, renderer);
                so.ApplyModifiedPropertiesWithoutUndo();
            }
            EditorUtility.SetDirty(pipeline);
            return (pipeline, renderer);
        }

        /// <summary>Low: Medium's renderer with no anti-aliasing, a lower render scale and short, small shadows.</summary>
        private static UniversalRenderPipelineAsset MakeLow(UniversalRendererData renderer)
        {
            var created = AssetDatabase.LoadAssetAtPath<UniversalRenderPipelineAsset>(LowPipelinePath) == null;
            if (created) AssetDatabase.CopyAsset(HighPipelinePath, LowPipelinePath);
            var pipeline = AssetDatabase.LoadAssetAtPath<UniversalRenderPipelineAsset>(LowPipelinePath);
            if (created)
            {
                var so = new SerializedObject(pipeline);
                Shadows(so, 1, 0.75f, 20f, 1, 512, false);
                PointAt(so, renderer);
                so.ApplyModifiedPropertiesWithoutUndo();
            }
            EditorUtility.SetDirty(pipeline);
            return pipeline;
        }

        private static void PointAt(SerializedObject pipeline, UniversalRendererData renderer)
        {
            var list = pipeline.FindProperty("m_RendererDataList");
            list.arraySize = 1;
            list.GetArrayElementAtIndex(0).objectReferenceValue = renderer;
        }

        // --- Quality levels --------------------------------------------------------------------------------

        /// <summary>The project's quality levels become Low, Medium and High (this is a PC game), each with its pipeline asset; High is the default.</summary>
        private static void SetQualityLevels(UniversalRenderPipelineAsset high, UniversalRenderPipelineAsset medium, UniversalRenderPipelineAsset low)
        {
            var asset = AssetDatabase.LoadAllAssetsAtPath("ProjectSettings/QualitySettings.asset").FirstOrDefault();
            if (asset == null) return;
            var so = new SerializedObject(asset);
            var levels = so.FindProperty("m_QualitySettings");
            var names = Enumerable.Range(0, levels.arraySize).Select(i => levels.GetArrayElementAtIndex(i).FindPropertyRelative("name").stringValue).ToList();
            if (!(names.Count == 3 && names[0] == "Low" && names[1] == "Medium" && names[2] == "High"))
            {
                var pc = names.IndexOf("PC");
                if (pc < 0) pc = names.Count - 1;
                // Keep the PC level's settings as the base: three copies of it.
                levels.MoveArrayElement(pc, 0);
                levels.arraySize = 1;
                levels.InsertArrayElementAtIndex(0);
                levels.InsertArrayElementAtIndex(0);
            }
            var assets = new[] { low, medium, high };
            var shadowDistance = new[] { 20f, 35f, 90f };
            var cascades = new[] { 0, 2, 4 };
            for (var i = 0; i < 3; i++)
            {
                var level = levels.GetArrayElementAtIndex(i);
                level.FindPropertyRelative("name").stringValue = new[] { "Low", "Medium", "High" }[i];
                level.FindPropertyRelative("customRenderPipeline").objectReferenceValue = assets[i];
                level.FindPropertyRelative("excludedTargetPlatforms").arraySize = 0; // every level is for the PC
                level.FindPropertyRelative("shadowDistance").floatValue = shadowDistance[i];
                level.FindPropertyRelative("shadowCascades").intValue = cascades[i];
            }
            so.FindProperty("m_CurrentQuality").intValue = 2; // High
            so.ApplyModifiedPropertiesWithoutUndo();
            EditorUtility.SetDirty(asset);
            AssetDatabase.SaveAssets();
        }
    }
}
