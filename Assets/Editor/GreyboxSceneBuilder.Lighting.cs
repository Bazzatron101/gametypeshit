using System.Linq;
using HunterSystem.Game;
using UnityEditor;
using UnityEngine;

namespace HunterSystem.Editor
{
    /// <summary>
    /// The lighting moods (ticket 80), all inside one warm and moody look: golden and soft in the guild town and the open world; darker, closer and
    /// lit like torchlight in the gates, with the ambient light kept high enough that fights stay easy to read. Each gate is given its mood once, while it
    /// has none; after that the Inspector's choice stands (changing a gate's lighting is its Lighting Mood field).
    /// </summary>
    public static partial class GreyboxSceneBuilder
    {
        private static LightingMoodAsset Mood(string id, string name, Color sun, float sunStrength, Vector2 angles, Color ambient, Color fog, float density,
            float exposure, float saturation, float bloom, float vignette) =>
            GetOrCreate<LightingMoodAsset>("LightingMoods", name, a => a.Set(id, name, sun, sunStrength, angles, ambient, true, fog, density, exposure, saturation, bloom, vignette));

        private static void MakeLightingMoods(GameContentAsset content)
        {
            var overworld = Mood(LightingMoodAsset.OverworldId, "Overworld", new Color(1f, 0.82f, 0.58f), 1.15f, new Vector2(28f, 60f), new Color(0.62f, 0.55f, 0.5f),
                new Color(0.8f, 0.72f, 0.6f), 0.0006f, 0.05f, 8f, 0.35f, 0.18f); // a golden, low sun; a soft warm ambient; a light haze far off
            var warren = Mood("warren", "Goblin Warren", new Color(1f, 0.7f, 0.42f), 0.55f, new Vector2(60f, 25f), new Color(0.34f, 0.25f, 0.19f),
                new Color(0.16f, 0.1f, 0.06f), 0.016f, -0.1f, 4f, 0.45f, 0.3f);
            var hollow = Mood("hollow", "Thornwood Hollow", new Color(0.72f, 0.84f, 0.66f), 0.5f, new Vector2(55f, 150f), new Color(0.27f, 0.33f, 0.28f),
                new Color(0.1f, 0.15f, 0.11f), 0.015f, -0.1f, 2f, 0.4f, 0.3f);
            var trial = Mood("trial", "Class Trial", new Color(0.96f, 0.8f, 0.6f), 0.75f, new Vector2(50f, 70f), new Color(0.4f, 0.34f, 0.3f),
                new Color(0.18f, 0.14f, 0.11f), 0.009f, -0.05f, 5f, 0.4f, 0.26f);
            var battlefield = Mood("battlefield", "Battlefield", new Color(1f, 0.62f, 0.36f), 0.95f, new Vector2(22f, 200f), new Color(0.42f, 0.32f, 0.3f),
                new Color(0.36f, 0.23f, 0.16f), 0.007f, 0f, 6f, 0.5f, 0.24f); // a low red sun over open ground
            content.SetLightingMoods(WithEveryProjectAsset(content.LightingMoods, new[] { overworld, warren, hollow, trial, battlefield }));

            foreach (var gate in content.Gates)
            {
                if (gate == null || gate.LightingMood != null) continue;
                var mood = gate.Id == "thornwood-hollow" ? hollow : gate.Id == "battlefield" ? battlefield : gate.Id == "goblin-warren" || gate.Id == "cellar-warren" ? warren : trial;
                gate.SetLightingMood(mood);
                EditorUtility.SetDirty(gate);
            }
        }
    }
}
