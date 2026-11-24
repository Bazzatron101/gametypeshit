using System.Linq;
using HunterSystem.Game;
using UnityEditor;
using UnityEngine;

namespace HunterSystem.Editor
{
    /// <summary>
    /// The first dungeon theme kits (ticket 77): the goblin warren (earth browns, torches, bone piles, a ragged banner) and the beast cave (grey-green
    /// stone, stalagmites, mushrooms, bones). Flat colours and placeholder props made in code. Each gate is given its kit once, while it has none;
    /// after that the Inspector's choice stands (changing a gate's look is its Theme Kit field).
    /// </summary>
    public static partial class GreyboxSceneBuilder
    {
        private static void MakeThemeKits(GameContentAsset content)
        {
            var warren = GetOrCreate<GateThemeKitAsset>("ThemeKits", "Goblin Warren", a => a.Set("goblin-warren", "Goblin Warren",
                new Color(0.31f, 0.25f, 0.17f), new Color(0.17f, 0.13f, 0.09f), new Color(0.26f, 0.21f, 0.14f), new Color(0.42f, 0.34f, 0.22f), new Color(0.46f, 0.38f, 0.25f), new Color(0.7f, 0.5f, 0.2f),
                new[] { new GateThemeKitAsset.Prop { kind = KitProp.Torch, perRoom = 2 }, new GateThemeKitAsset.Prop { kind = KitProp.BonePile, perRoom = 1 }, new GateThemeKitAsset.Prop { kind = KitProp.Banner, perRoom = 1 } }));
            var cave = GetOrCreate<GateThemeKitAsset>("ThemeKits", "Beast Cave", a => a.Set("beast-cave", "Beast Cave",
                new Color(0.27f, 0.31f, 0.28f), new Color(0.17f, 0.2f, 0.18f), new Color(0.23f, 0.27f, 0.24f), new Color(0.4f, 0.43f, 0.39f), new Color(0.42f, 0.46f, 0.38f), new Color(0.5f, 0.4f, 0.25f),
                new[] { new GateThemeKitAsset.Prop { kind = KitProp.Stalagmite, perRoom = 3 }, new GateThemeKitAsset.Prop { kind = KitProp.Mushroom, perRoom = 2 }, new GateThemeKitAsset.Prop { kind = KitProp.BonePile, perRoom = 1 } }));
            content.SetThemeKits(WithEveryProjectAsset(content.ThemeKits, new[] { warren, cave }));
            foreach (var gate in content.Gates)
            {
                if (gate == null || gate.ThemeKit != null) continue;
                var kit = gate.Id == "thornwood-hollow" ? cave : gate.Id == "goblin-warren" || gate.Id == "cellar-warren" || gate.Id == "battlefield" ? warren : null;
                if (kit == null) continue;
                gate.SetThemeKit(kit);
                EditorUtility.SetDirty(gate);
            }
        }
    }
}
