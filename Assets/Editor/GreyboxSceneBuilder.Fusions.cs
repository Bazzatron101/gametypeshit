using System.Collections.Generic;
using System.Linq;
using HunterSystem.Game;
using HunterSystem.Simulation;
using UnityEditor;
using UnityEngine;

namespace HunterSystem.Editor
{
    /// <summary>
    /// The first scroll fusions (ticket 132): two per class, each making a new, stronger skill from two existing ones. A fused skill takes
    /// the first parent's shape, the better of both parents' numbers raised by 40 %, both parents' tags, and a longer cooldown. Its scroll
    /// is never in a gate's drop list: it comes only from fusing. Working names; numbers are first guesses.
    /// </summary>
    public static partial class GreyboxSceneBuilder
    {
        private sealed class FusionData
        {
            public string Id, Name, ParentA, ParentB, Catalyst;
            public string[] Classes;
        }

        private static readonly FusionData[] FusionTable =
        {
            new FusionData { Id = "cleaving-quake", Name = "Cleaving Quake", ParentA = "rending-slash", ParentB = "ground-slam", Catalyst = "iron", Classes = new[] { "warrior" } },
            new FusionData { Id = "rampage", Name = "Rampage", ParentA = "whirlwind", ParentB = "shield-bash", Catalyst = "steel", Classes = new[] { "warrior" } },
            new FusionData { Id = "piercing-rain", Name = "Piercing Rain", ParentA = "hunters-javelin", ParentB = "arrow-rain", Catalyst = "wolf-pelt", Classes = new[] { "archer" } },
            new FusionData { Id = "hail-of-arrows", Name = "Arrow Deluge", ParentA = "arrow-rain", ParentB = "volley", Catalyst = "boar-tusk", Classes = new[] { "archer" } },
            new FusionData { Id = "searing-orb", Name = "Searing Orb", ParentA = "arcane-orb", ParentB = "flame-burst", Catalyst = "starmetal", Classes = new[] { "wizard" } },
            new FusionData { Id = "sunfall", Name = "Sunfall", ParentA = "monarchs-decree", ParentB = "inferno-wave", Catalyst = "dragon-scale", Classes = new[] { "wizard" } },
            new FusionData { Id = "death-blossom", Name = "Death Blossom", ParentA = "eviscerate", ParentB = "throwing-knives", Catalyst = "goblin-trinket", Classes = new[] { "rogue" } },
            new FusionData { Id = "shadow-volley", Name = "Shadow Volley", ParentA = "throwing-knives", ParentB = "hunters-javelin", Catalyst = "wolf-pelt", Classes = new[] { "rogue", "archer" } },
            new FusionData { Id = "phoenix-fist", Name = "Phoenix Fist", ParentA = "rising-kick", ParentB = "flurry-of-fists", Catalyst = "steel", Classes = new[] { "monk" } },
            new FusionData { Id = "quake-palm", Name = "Quake Palm", ParentA = "force-wave", ParentB = "hundred-palms", Catalyst = "boar-tusk", Classes = new[] { "monk" } },
            new FusionData { Id = "radiant-verdict", Name = "Radiant Verdict", ParentA = "holy-nova", ParentB = "judgement", Catalyst = "mermaid-pearl", Classes = new[] { "cleric" } },
            new FusionData { Id = "lance-of-dawn", Name = "Lance of Dawn", ParentA = "radiant-lance", ParentB = "judgement", Catalyst = "fish-scale", Classes = new[] { "cleric" } },
            new FusionData { Id = "withering-nova", Name = "Withering Nova", ParentA = "hex-nova", ParentB = "drain-touch", Catalyst = "bone-dust", Classes = new[] { "warlock" } },
            new FusionData { Id = "maw-of-the-abyss", Name = "Maw of the Abyss", ParentA = "abyssal-wave", ParentB = "soul-siphon", Catalyst = "rotten-ichor", Classes = new[] { "warlock" } },
            new FusionData { Id = "spirit-storm", Name = "Spirit Storm", ParentA = "soul-burst", ParentB = "spirit-lash", Catalyst = "bone-dust", Classes = new[] { "summoner" } },
            new FusionData { Id = "phantom-pack", Name = "Phantom Pack", ParentA = "call-wraith", ParentB = "call-wolves", Catalyst = "goblin-trinket", Classes = new[] { "summoner" } },
        };

        private static string FusedSkillId(FusionData f) => "fused-" + f.Id;

        private static SkillDefinition[] _fusedSkills;

        /// <summary>The skill each fusion makes, worked out from its two parents.</summary>
        private static SkillDefinition[] FusedSkillData => _fusedSkills ??= FusionTable.Select(MakeFusedSkill).ToArray();

        private static SkillDefinition MakeFusedSkill(FusionData f)
        {
            var a = SkillData.First(s => s.Id == f.ParentA);
            var b = SkillData.First(s => s.Id == f.ParentB);
            int Up(int x) => Mathf.RoundToInt(x * 1.4f);
            var skill = new SkillDefinition
            {
                Id = FusedSkillId(f), Name = f.Name, ClassId = a.ClassId, Effect = a.Effect, ScalingStat = a.ScalingStat,
                Damage = Up(Mathf.Max(a.Damage, b.Damage)),
                Range = Mathf.Max(a.Range, b.Range), ArcDegrees = Mathf.Max(a.ArcDegrees, b.ArcDegrees), Radius = Mathf.Max(a.Radius, b.Radius),
                ProjectileSpeed = Mathf.Max(a.ProjectileSpeed, b.ProjectileSpeed), Pierces = a.Pierces || b.Pierces,
                LifeStealPercent = Mathf.Max(a.LifeStealPercent, b.LifeStealPercent),
                CooldownSeconds = Mathf.Round(Mathf.Max(a.CooldownSeconds, b.CooldownSeconds) * 1.25f * 2f) / 2f,
                Tags = a.Tags.Union(b.Tags).ToArray(),
            };
            if (a.Effect == SkillEffectKind.Summon)
            {
                skill.SummonHealth = Up(Mathf.Max(a.SummonHealth, b.SummonHealth));
                skill.SummonLifetimeSeconds = Mathf.Max(a.SummonLifetimeSeconds, b.SummonLifetimeSeconds);
                skill.SummonAttackRange = Mathf.Max(a.SummonAttackRange, b.SummonAttackRange);
                skill.SummonAttackSeconds = Mathf.Min(a.SummonAttackSeconds, b.SummonAttackSeconds);
                skill.SummonMoveSpeed = Mathf.Max(a.SummonMoveSpeed, b.SummonMoveSpeed);
                skill.SummonCount = Mathf.Min(SimulationWorld.MaxSummonsPerPlayer, Mathf.Max(a.SummonCount, b.SummonCount) + 1);
            }
            return skill;
        }

        private static bool IsFusedSkill(string skillId) => skillId != null && skillId.StartsWith("fused-");

        /// <summary>
        /// Makes the fused skills' scrolls (locked as each fusion says, Epic since nothing drops them), the fusions and the scribe, once each.
        /// </summary>
        private static void MakeFusions(GameContentAsset content, HubAsset hub, SkillDefinitionAsset[] skillAssets)
        {
            var scrollAssets = content.Scrolls.Where(s => s != null).ToList();
            var classAssets = content.Classes.Where(c => c != null).ToList();
            ScrollDefinitionAsset ScrollOfSkill(string skillId) => scrollAssets.FirstOrDefault(s => s.Skill != null && s.Skill.Id == skillId);
            var fusionAssets = new List<FusionAsset>();
            foreach (var f in FusionTable)
            {
                var skill = skillAssets.First(s => s.Id == FusedSkillId(f));
                var locked = f.Classes.Select(id => classAssets.First(c => c.Id == id)).ToArray();
                var result = GetOrCreate<ScrollDefinitionAsset>("Scrolls", "Scroll of " + f.Name, a =>
                    a.Set("scroll-" + FusedSkillId(f), "Scroll of " + f.Name, "Fused from two scrolls. Read it to learn " + f.Name + ".", skill, locked, new string[0], 200, Rarity.Epic));
                if (!scrollAssets.Contains(result)) scrollAssets.Add(result);
                var parentA = ScrollOfSkill(f.ParentA);
                var parentB = ScrollOfSkill(f.ParentB);
                var catalyst = content.Materials.First(m => m != null && m.Id == f.Catalyst);
                fusionAssets.Add(GetOrCreate<FusionAsset>("Fusions", f.Name, a => a.Set("fusion-" + f.Id, parentA, parentB, catalyst, result)));
            }
            content.SetScrolls(scrollAssets.ToArray());
            var scribe = GetOrCreate<ScribeAsset>("Scribes", "Guild Scribe", a =>
            {
                var centre = hub.ToDefinition().Centre;
                a.Set("guild-scribe", "Guild Scribe", new Vector3(centre.X - 7f, 0f, centre.Z + 5f), 2.5f);
            });
            content.SetFusions(WithEveryProjectAsset(content.Fusions, fusionAssets), WithEveryProjectAsset(content.Scribes, new[] { scribe }));
        }
    }
}
