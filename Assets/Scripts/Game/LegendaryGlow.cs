using UnityEngine;

namespace HunterSystem.Game
{
    /// <summary>
    /// The special look of a worn Legendary (ticket 61): a soft gold light that pulses on the piece.
    /// Added by <see cref="GearLooks.Wear"/>; presentation only.
    /// </summary>
    public sealed class LegendaryGlow : MonoBehaviour
    {
        public static readonly Color Gold = new Color(1f, 0.74f, 0.2f);

        private static readonly int EmissionColorId = Shader.PropertyToID("_EmissionColor");

        private Light _light;
        private float _phase;
        private Renderer[] _renderers = new Renderer[0];
        private MaterialPropertyBlock _props;

        /// <summary>Puts a glow on <paramref name="look"/>.</summary>
        public static LegendaryGlow AddTo(GameObject look)
        {
            var holder = new GameObject("Legendary glow");
            holder.transform.SetParent(look.transform, false);
            holder.transform.localPosition = new Vector3(0f, 0.3f, 0f);
            var light = holder.AddComponent<Light>();
            light.type = LightType.Point;
            light.color = Gold;
            light.range = 1.6f;
            light.intensity = 1.5f;
            light.shadows = LightShadows.None;
            var glow = holder.AddComponent<LegendaryGlow>();
            glow._light = light;
            glow._phase = Random.value * Mathf.PI * 2f;
            glow._renderers = look.GetComponentsInChildren<Renderer>(); // the piece itself glows too, so bloom picks it up (ticket 80)
            foreach (var r in glow._renderers) foreach (var m in r.sharedMaterials) if (m != null) m.EnableKeyword("_EMISSION");
            return glow;
        }

        private void Update()
        {
            var pulse = Mathf.Sin(Time.time * 2.5f + _phase);
            if (_light != null) _light.intensity = 1.2f + 0.6f * pulse;
            if (_renderers.Length == 0) return;
            _props ??= new MaterialPropertyBlock();
            foreach (var r in _renderers)
            {
                if (r == null) continue;
                r.GetPropertyBlock(_props); // keep the piece's own colour
                _props.SetColor(EmissionColorId, Gold * (1.1f + 0.5f * pulse));
                r.SetPropertyBlock(_props);
            }
        }
    }
}
