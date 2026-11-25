using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

namespace HunterSystem.Game
{
    /// <summary>
    /// The scene's lighting and look (ticket 80). It keeps one global post-processing volume with the shared warm look (tonemapping, warm colour
    /// grading, gentle bloom, a light vignette; motion blur, film grain, lens distortion and chromatic aberration stay off), and applies the
    /// <see cref="LightingMoodAsset"/> of where the party is: the overworld's in the guild town and the open world, a gate's own inside it.
    /// A mood sets the ambient light and fog, and in a gate the sun too (outside, the day-night clock drives the sun, ticket 141); it also nudges
    /// exposure, saturation, bloom and vignette. Installs itself in every scene, so no scene needs editing. Presentation only.
    /// </summary>
    public sealed class LightingDirector : MonoBehaviour
    {
        /// <summary>Where the shared post-processing look lives (a Resources asset).</summary>
        public const string LookResource = "WarmMoodyLook";

        private SimulationRunner _runner;
        private Volume _volume;
        private VolumeProfile _look;           // this director's copy of the shared look, so moods never change the asset
        private string _appliedId;
        private bool _appliedInGate;
        private GraphicsLevel _level;
        private bool _levelChanged = true;

        public string AppliedMoodId => _appliedId;
        public Volume Volume => _volume;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        private static void Install()
        {
            if (FindAnyObjectByType<LightingDirector>() != null) return;
            var go = new GameObject("Lighting Director");
            DontDestroyOnLoad(go);
            go.AddComponent<LightingDirector>();
        }

        private void Awake()
        {
            _level = GraphicsQuality.Current;
            GraphicsQuality.Changed += OnQualityChanged;
            EnsureVolume();
        }

        private void OnDestroy() => GraphicsQuality.Changed -= OnQualityChanged;

        private void OnQualityChanged(GraphicsLevel level) { _level = level; _levelChanged = true; }

        private void EnsureVolume()
        {
            if (_volume != null) return;
            var shared = Resources.Load<VolumeProfile>(LookResource);
            _look = ScriptableObject.CreateInstance<VolumeProfile>();
            _look.hideFlags = HideFlags.DontSave;
            if (shared != null)
                foreach (var component in shared.components) _look.components.Add(Instantiate(component)); // each effect copied: a mood never edits the asset
            var holder = new GameObject("Global Look") { hideFlags = HideFlags.DontSave };
            holder.transform.SetParent(transform, false);
            _volume = holder.AddComponent<Volume>();
            _volume.isGlobal = true;
            _volume.priority = 10f;
            _volume.sharedProfile = _look;
        }

        private void Update()
        {
            if (_runner == null) _runner = FindAnyObjectByType<SimulationRunner>();
            if (_runner == null || _runner.World == null) return;
            var inGate = _runner.World.HasGate;
            var wanted = inGate ? _runner.World.Gate.Definition.MoodId : null;
            if (string.IsNullOrEmpty(wanted)) wanted = LightingMoodAsset.OverworldId;
            if (wanted == _appliedId && inGate == _appliedInGate && !_levelChanged) return;
            var content = _runner.Content;
            var mood = content != null ? content.LightingMoodById(wanted) ?? content.LightingMoodById(LightingMoodAsset.OverworldId) : null;
            if (mood != null) Apply(mood, inGate);
            _appliedId = wanted;
            _appliedInGate = inGate;
            _levelChanged = false;
        }

        /// <summary>Puts <paramref name="mood"/> on the scene: ambient and fog always, the sun when <paramref name="inGate"/>, the post nudges on the look.</summary>
        public void Apply(LightingMoodAsset mood, bool inGate)
        {
            EnsureVolume();
            RenderSettings.ambientMode = AmbientMode.Flat;
            RenderSettings.ambientLight = mood.AmbientColour;
            RenderSettings.fog = mood.Fog;
            RenderSettings.fogMode = FogMode.ExponentialSquared;
            RenderSettings.fogColor = mood.FogColour;
            RenderSettings.fogDensity = mood.FogDensity;
            if (inGate)
            {
                var sun = RenderSettings.sun;
                if (sun == null)
                    foreach (var l in FindObjectsByType<Light>(FindObjectsSortMode.None))
                        if (l.type == LightType.Directional) { sun = l; break; }
                if (sun != null)
                {
                    sun.color = mood.SunColour;
                    sun.intensity = mood.SunIntensity;
                    sun.transform.rotation = Quaternion.Euler(mood.SunAngles.x, mood.SunAngles.y, 0f);
                }
            }
            ApplyLook(mood);
        }

        private void ApplyLook(LightingMoodAsset mood)
        {
            if (_look == null) return;
            if (_look.TryGet(out ColorAdjustments colour))
            {
                colour.postExposure.Override(mood.Exposure);
                colour.saturation.Override(10f + mood.Saturation);
            }
            if (_look.TryGet(out Bloom bloom))
            {
                bloom.active = GraphicsQuality.BloomOn(GraphicsQuality.Current); // Low has no bloom
                bloom.intensity.Override(mood.Bloom);
            }
            if (_look.TryGet(out Vignette vignette)) vignette.intensity.Override(mood.Vignette);
        }

        /// <summary>Whether the look holds none of the effects it must leave off: motion blur, film grain, lens distortion, chromatic aberration.</summary>
        public bool LookIsClean() =>
            _look != null && !_look.Has<MotionBlur>() && !_look.Has<FilmGrain>() && !_look.Has<LensDistortion>() && !_look.Has<ChromaticAberration>();

        /// <summary>The look's own profile (this director's copy).</summary>
        public VolumeProfile Look => _look;
    }
}
