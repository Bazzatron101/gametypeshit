using System;
using System.Collections.Generic;
using System.Linq;

namespace HunterSystem.Simulation
{
    /// <summary>A place in the overworld where a hunter gathers one kind of material (ticket 128).</summary>
    public sealed class GatherSpot
    {
        public string Id { get; set; }
        public Vec3 Position { get; set; }
        public string MaterialId { get; set; }

        /// <summary>The material's tier ("E" or "C"): C spots only stand inside a gate's leak zone.</summary>
        public string Tier { get; set; }
    }

    /// <summary>
    /// Where gathering spots stand (ticket 128), worked out the same way on every machine from the gate sites, so the bake need not
    /// carry them. Each gate gets a ring of five (wood, stone, herb, hide, fibre): E-tier spots just outside the leak zone of an E or D
    /// gate, C-tier spots <i>inside</i> the leak zone of a higher gate, so the rarer ones carry risk. The guild town gets E-tier spots too.
    /// Not yet aware of ground type (woods for wood, hills for stone): that needs the bake.
    /// </summary>
    public static class GatherSpotPlanner
    {
        public static readonly string[] Kinds = { "wood", "stone", "herb", "hide", "fibre" };

        public static List<GatherSpot> Plan(SimulationConfig config)
        {
            var spots = new List<GatherSpot>();
            var overworld = config.Overworld;
            if (overworld == null) return spots;
            var leak = Math.Max(2f, overworld.LeakRadius);

            // Gathered ingredients (ticket 133): the town has each E-tier one; each gate has one more, in turn, its own tier, so a region has its own.
            var ingredients = (config.Materials ?? Array.Empty<MaterialDefinition>()).Where(m => m != null && m.IsIngredient && m.Gathered).OrderBy(m => m.Id, StringComparer.Ordinal).ToList();
            var commonIngredients = ingredients.Where(m => m.Tier == "E").ToList();
            var rareIngredients = ingredients.Where(m => m.Tier != "E").ToList();

            if (config.Hub != null)
            {
                for (var i = 0; i < Kinds.Length; i++)
                    spots.Add(Spot("town", i, config.Hub.Centre, Math.Max(overworld.TownRadius, 20f) + 25f, 0f, "e"));
                for (var i = 0; i < commonIngredients.Count; i++)
                    spots.Add(IngredientSpot("town", commonIngredients[i], i, commonIngredients.Count, config.Hub.Centre, Math.Max(overworld.TownRadius, 20f) + 40f));
            }

            var commonSites = 0;
            foreach (var site in overworld.Gates.Where(g => g != null).OrderBy(g => g.GateId, StringComparer.Ordinal))
            {
                var gate = config.Gates?.FirstOrDefault(g => g.Id == site.GateId);
                var rankIndex = Math.Max(0, config.Progression.RankIndexOf(gate?.Rank));
                var rare = rankIndex >= 2; // C and above
                for (var i = 0; i < Kinds.Length; i++)
                    spots.Add(rare
                        ? Spot(site.GateId, i, site.Entrance, leak * 0.7f, 0.3f, "c") // inside the leak zone
                        : Spot(site.GateId, i, site.Entrance, leak + 12f, 0.3f, "e")); // just outside it
                if (rare && rareIngredients.Count > 0)
                {
                    // A hard gate's leak zone holds every rare ingredient, so none is out of reach for want of a gate.
                    for (var r = 0; r < rareIngredients.Count; r++)
                        spots.Add(IngredientSpot(site.GateId, rareIngredients[r], r, rareIngredients.Count, site.Entrance, leak * 0.5f));
                }
                else if (commonIngredients.Count > 0)
                    spots.Add(IngredientSpot(site.GateId, commonIngredients[commonSites++ % commonIngredients.Count], 0, 1, site.Entrance, rare ? leak * 0.5f : leak + 18f));
            }
            return spots;
        }

        private static GatherSpot IngredientSpot(string place, MaterialDefinition material, int index, int count, Vec3 centre, float radius)
        {
            var angle = (index / (float)Math.Max(1, count) + 0.6f) * 2f * (float)Math.PI;
            return new GatherSpot
            {
                Id = $"spot-{place}-{material.Id}",
                Position = new Vec3(centre.X + (float)Math.Cos(angle) * radius, 0f, centre.Z + (float)Math.Sin(angle) * radius),
                MaterialId = material.Id,
                Tier = material.Tier ?? "E",
            };
        }

        private static GatherSpot Spot(string place, int kind, Vec3 centre, float radius, float turn, string tier)
        {
            var angle = (kind / (float)Kinds.Length + turn) * 2f * (float)Math.PI;
            return new GatherSpot
            {
                Id = $"spot-{place}-{Kinds[kind]}",
                Position = new Vec3(centre.X + (float)Math.Cos(angle) * radius, 0f, centre.Z + (float)Math.Sin(angle) * radius),
                MaterialId = $"{Kinds[kind]}-{tier}",
                Tier = tier.ToUpperInvariant(),
            };
        }
    }

    public sealed partial class SimulationWorld
    {
        private IReadOnlyList<GatherSpot> _gatherSpots;

        /// <summary>Every gathering spot in the overworld: the configured ones, or the planner's when the overworld asks for them.</summary>
        public IReadOnlyList<GatherSpot> GatherSpots
        {
            get
            {
                if (_gatherSpots != null) return _gatherSpots;
                var overworld = _config.Overworld;
                _gatherSpots = overworld == null ? Array.Empty<GatherSpot>()
                    : overworld.GatherSpots.Count > 0 ? overworld.GatherSpots
                    : overworld.PlanGatherSpots ? GatherSpotPlanner.Plan(_config) : (IReadOnlyList<GatherSpot>)Array.Empty<GatherSpot>();
                return _gatherSpots;
            }
        }

        private int TicksIntoWorld => (_day - 1) * TicksPerDay + TickOfDay;

        /// <summary>Whether <paramref name="player"/> can gather <paramref name="spot"/> now: they have not, or did so a game day ago.</summary>
        public bool IsSpotFull(PlayerId player, GatherSpot spot) => IsSpotFull(FindPlayer(player), spot);

        private bool IsSpotFull(Player player, GatherSpot spot) =>
            !player.GatheredAt.TryGetValue(spot.Id, out var at) || TicksIntoWorld >= at + TicksPerDay;

        /// <summary>The nearest spot within reach of the player, or null. Never in a gate.</summary>
        public GatherSpot GatherSpotInReach(PlayerId id)
        {
            if (!InOverworld) return null;
            var at = FindPlayer(id).Position;
            GatherSpot best = null;
            var bestDistance = _config.GatherReach;
            foreach (var spot in GatherSpots)
            {
                var d = Flat(at - spot.Position).Length;
                if (d <= bestDistance) { best = spot; bestDistance = d; }
            }
            return best;
        }

        /// <summary>The gather command (the sell command's text "gather"): takes 2 to 4 of the nearest spot's material, once per game day per hunter.</summary>
        private bool TryGather(Player player, string text, int tick)
        {
            if (text != "gather") return false;
            var spot = GatherSpotInReach(player.Id);
            if (spot == null || !IsSpotFull(player, spot) || MaterialById(spot.MaterialId) == null) return true;
            var index = GatherSpots.ToList().IndexOf(spot);
            var count = 2 + (int)(Mix((uint)tick, (uint)player.Id.Value, (uint)index) % 3);
            AddMaterial(player, spot.MaterialId, count);
            player.GatheredAt[spot.Id] = TicksIntoWorld;
            return true;
        }
    }
}

namespace HunterSystem.Simulation
{
    /// <summary>An ore vein in the running gate (ticket 129).</summary>
    public readonly struct GateVein
    {
        public readonly string Id;
        public readonly Vec3 Position;

        public GateVein(string id, Vec3 position)
        {
            Id = id;
            Position = position;
        }
    }

    public sealed partial class SimulationWorld
    {
        /// <summary>The ore veins in the gate being run, with where they are; none outside a gate.</summary>
        public IReadOnlyList<GateVein> GateVeins()
        {
            var veins = new List<GateVein>();
            if (_gate == null) return veins;
            for (var room = 0; room < _gate.Definition.Rooms.Count; room++)
            {
                var offsets = _gate.Definition.Rooms[room].Veins;
                for (var i = 0; i < offsets.Count; i++)
                    veins.Add(new GateVein($"vein:{_gate.Definition.Id}:{room}:{i}", _gate.Layout.InRoom(room, offsets[i])));
            }
            return veins;
        }

        /// <summary>Whether the hunter can mine the vein now: they have not, or did so a game day ago (across runs of the gate).</summary>
        public bool IsVeinFull(PlayerId player, string veinId) => IsVeinFull(FindPlayer(player), veinId);

        private bool IsVeinFull(Player player, string veinId) =>
            !player.GatheredAt.TryGetValue(veinId, out var at) || TicksIntoWorld >= at + TicksPerDay;

        /// <summary>The ore a gate's rank gives: iron for E and D, steel for C and B, starmetal above (ticket 129).</summary>
        private string OreFor(GateDefinition gate)
        {
            var rank = Math.Max(0, _config.Progression.RankIndexOf(gate.Rank));
            return rank <= 1 ? "iron" : rank <= 3 ? "steel" : "starmetal";
        }

        /// <summary>The nearest vein within reach of the player, or null.</summary>
        public GateVein? VeinInReach(PlayerId id)
        {
            if (_gate == null) return null;
            var at = FindPlayer(id).Position;
            GateVein? best = null;
            var bestDistance = _config.GatherReach;
            foreach (var vein in GateVeins())
            {
                var d = Flat(at - vein.Position).Length;
                if (d <= bestDistance) { best = vein; bestDistance = d; }
            }
            return best;
        }

        /// <summary>The mine command (the sell command's text "mine"): 2 to 4 ore, once per vein per hunter per game day.</summary>
        private bool TryMine(Player player, string text, int tick)
        {
            if (text != "mine") return false;
            var vein = VeinInReach(player.Id);
            if (vein == null || !IsVeinFull(player, vein.Value.Id)) return true;
            var ore = OreFor(_gate.Definition);
            if (MaterialById(ore) == null) return true;
            var count = 2 + (int)(Mix((uint)tick, (uint)player.Id.Value, StableHash(vein.Value.Id)) % 3);
            AddMaterial(player, ore, count);
            player.GatheredAt[vein.Value.Id] = TicksIntoWorld;
            return true;
        }

        /// <summary>A string hash that is the same on every machine (string.GetHashCode is not).</summary>
        private static uint StableHash(string text)
        {
            var h = 2166136261u;
            foreach (var c in text) h = (h ^ c) * 16777619u;
            return h;
        }
    }
}
