using UnityEngine;

namespace HunterSystem.Game
{
    /// <summary>
    /// A lighting mood (ticket 80): the sun, the ambient light, the fog and a few post-processing nudges a place has. A gate names one
    /// by id (<see cref="GateDefinitionAsset"/>'s Lighting Mood field), so changing a gate's look is one field with no scene editing; the
    /// hub and the overworld use the mood called <see cref="OverworldId"/>. All the colours and numbers are here to tune in the Inspector.
    /// </summary>
    [CreateAssetMenu(menuName = "Hunter System/Lighting Mood", fileName = "NewLightingMood")]
    public sealed class LightingMoodAsset : ScriptableObject
    {
        /// <summary>The mood of the guild town and the open world.</summary>
        public const string OverworldId = "overworld";

        [SerializeField, Tooltip("Stable id a gate names it by")] private string id = "new-mood";
        [SerializeField] private string displayName = "New mood";

        [Header("Sun (in a gate; the open world's sun follows its clock, ticket 141)")]
        [SerializeField] private Color sunColour = new Color(1f, 0.82f, 0.6f);
        [SerializeField, Min(0f)] private float sunIntensity = 1f;
        [SerializeField, Tooltip("Elevation, then direction, in degrees")] private Vector2 sunAngles = new Vector2(40f, 40f);

        [Header("Ambient light")]
        [SerializeField] private Color ambientColour = new Color(0.55f, 0.5f, 0.45f);

        [Header("Fog")]
        [SerializeField] private bool fog = true;
        [SerializeField] private Color fogColour = new Color(0.7f, 0.62f, 0.52f);
        [SerializeField, Min(0f), Tooltip("Exponential squared density: 0.001 is a haze far off, 0.02 a thick murk close by")] private float fogDensity = 0.0008f;

        [Header("Post-processing nudges (the shared look is in Resources/WarmMoodyLook)")]
        [SerializeField, Tooltip("Added to the exposure, in stops")] private float exposure;
        [SerializeField, Tooltip("Added to the saturation")] private float saturation;
        [SerializeField, Range(0f, 1.5f), Tooltip("Bloom strength")] private float bloom = 0.4f;
        [SerializeField, Range(0f, 0.6f), Tooltip("Vignette strength")] private float vignette = 0.22f;

        public string Id => id;
        public string DisplayName => displayName;
        public Color SunColour => sunColour;
        public float SunIntensity => sunIntensity;
        public Vector2 SunAngles => sunAngles;
        public Color AmbientColour => ambientColour;
        public bool Fog => fog;
        public Color FogColour => fogColour;
        public float FogDensity => fogDensity;
        public float Exposure => exposure;
        public float Saturation => saturation;
        public float Bloom => bloom;
        public float Vignette => vignette;

        /// <summary>For editor tooling and tests.</summary>
        public void Set(string moodId, string name, Color sun, float sunStrength, Vector2 angles, Color ambient, bool useFog, Color fogTint, float density,
            float exposureStops, float extraSaturation, float bloomStrength, float vignetteStrength)
        {
            id = moodId; displayName = name; sunColour = sun; sunIntensity = sunStrength; sunAngles = angles; ambientColour = ambient;
            fog = useFog; fogColour = fogTint; fogDensity = density; exposure = exposureStops; saturation = extraSaturation; bloom = bloomStrength; vignette = vignetteStrength;
        }
    }
}
