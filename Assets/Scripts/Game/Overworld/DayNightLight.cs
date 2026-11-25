using UnityEngine;

namespace HunterSystem.Game
{
    /// <summary>
    /// Day and night (ticket 141): turns the scene's sun by the world's clock and changes its colour and strength, and the ambient
    /// light, with the hour. Nights are darker but never black: a moon light stays on. In a gate the light is left to the gate.
    /// The numbers are fields here so they can be tuned in the Inspector.
    /// </summary>
    public sealed class DayNightLight : MonoBehaviour
    {
        [SerializeField] private Color dayColour = new Color(1f, 0.96f, 0.88f);
        [SerializeField] private Color duskColour = new Color(1f, 0.55f, 0.3f);
        [SerializeField] private Color moonColour = new Color(0.45f, 0.55f, 0.85f);
        [SerializeField, Min(0f)] private float dayIntensity = 1.1f;
        [SerializeField, Min(0f)] private float moonIntensity = 0.18f;
        [SerializeField, Min(0f)] private float dayAmbient = 1f;
        [SerializeField, Min(0f)] private float nightAmbient = 0.25f;

        private SimulationRunner _runner;
        private Light _sun;
        private Color _ambientAtStart;
        private bool _tookAmbient;

        private void Awake()
        {
            _runner = GetComponent<SimulationRunner>();
            if (_runner == null) _runner = FindAnyObjectByType<SimulationRunner>();
        }

        private void LateUpdate()
        {
            if (_runner == null || _runner.World == null) return;
            if (_runner.World.HasGate) { _tookAmbient = false; return; } // in a gate the lighting director's mood rules; take the ambient light again on coming out (ticket 80)
            if (_sun == null)
            {
                _sun = RenderSettings.sun;
                if (_sun == null)
                    foreach (var l in FindObjectsByType<Light>(FindObjectsSortMode.None))
                        if (l.type == LightType.Directional) { _sun = l; break; }
                if (_sun == null) return;
            }
            if (!_tookAmbient) { _ambientAtStart = RenderSettings.ambientLight; _tookAmbient = true; }
            Apply(_runner.World.HourOfDay);
        }

        /// <summary>Sets the sun and ambient light for <paramref name="hour"/> (0 to 24).</summary>
        public void Apply(float hour)
        {
            // Sun up from 6 to 18: its height is a half sine; the moon takes the same arc through the night.
            var dayFraction = Mathf.Clamp01((hour - 6f) / 12f);
            var height = Mathf.Sin(dayFraction * Mathf.PI); // 0 at 6 and 18, 1 at noon
            var isDay = hour >= 6f && hour < 18f;
            var nightFraction = Mathf.Clamp01(hour >= 18f ? (hour - 18f) / 12f : (hour + 6f) / 12f);
            var moonHeight = Mathf.Sin(nightFraction * Mathf.PI);

            var elevation = isDay ? 10f + height * 70f : 10f + moonHeight * 50f;
            var azimuth = 90f + (isDay ? dayFraction : nightFraction) * 180f;
            _sun.transform.rotation = Quaternion.Euler(elevation, azimuth, 0f);

            if (isDay)
            {
                var warm = 1f - Mathf.Clamp01(height * 2.5f); // dawn and dusk are warm
                _sun.color = Color.Lerp(dayColour, duskColour, warm);
                _sun.intensity = Mathf.Lerp(moonIntensity, dayIntensity, Mathf.Clamp01(height * 3f));
            }
            else
            {
                _sun.color = moonColour;
                _sun.intensity = moonIntensity;
            }
            var ambient = isDay ? Mathf.Lerp(nightAmbient, dayAmbient, Mathf.Clamp01(height * 3f)) : nightAmbient;
            RenderSettings.ambientLight = _ambientAtStart * ambient;
        }
    }
}
