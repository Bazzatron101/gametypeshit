using System.Collections.Generic;

namespace HunterSystem.Simulation
{
    /// <summary>
    /// The walkable world (ADR 0015, ticket 38): where each gate's entrance stands, which region it is
    /// in, and the rules for finding and entering gates out in the world. The ground itself is
    /// <see cref="SimulationConfig.Ground"/>. With an overworld the guild town (the hub) is part of
    /// the world, not a walled room: the party walks out of it, and the board and the ready check
    /// work anywhere outside a gate.
    /// </summary>
    public sealed class OverworldDefinition
    {
        /// <summary>Gathering spots (ticket 128), when placed by hand. Empty with <see cref="PlanGatherSpots"/> set uses the planner's.</summary>
        public List<GatherSpot> GatherSpots { get; } = new List<GatherSpot>();

        /// <summary>Recipe pages lying in the world (ticket 145), when placed by hand. Empty with <see cref="PlanRecipePages"/> set uses the planner's.</summary>
        public List<RecipePage> RecipePages { get; } = new List<RecipePage>();

        /// <summary>Let <see cref="RecipePagePlanner"/> place a page for every recipe no smith teaches and no kitchen sells (ticket 145).</summary>
        public bool PlanRecipePages { get; set; }

        /// <summary>Let <see cref="GatherSpotPlanner"/> place the gathering spots from the gate sites (ticket 128).</summary>
        public bool PlanGatherSpots { get; set; }

        /// <summary>The map's south-west corner and size in metres, for the revealed grid (ticket 136). A width of 0 means no map.</summary>
        public float MapOriginX { get; set; }
        public float MapOriginZ { get; set; }
        public float MapWidth { get; set; }
        public float MapDepth { get; set; }

        /// <summary>How towns develop as gates are cleared and the story moves on (ticket 91).</summary>
        public TownDevelopmentDefinition TownDevelopment { get; set; } = new TownDevelopmentDefinition();

        /// <summary>Settlements to find (ticket 136).</summary>
        public List<PlaceSite> Places { get; } = new List<PlaceSite>();

        /// <summary>Revealed-grid cell size, and the radii a reveal uncovers, in metres (ticket 136).</summary>
        public float RevealCellSize { get; set; } = 32f;
        public float WalkReveal { get; set; } = 100f;
        public float VillageReveal { get; set; } = 300f;
        public float TownReveal { get; set; } = 500f;
        public float CastleReveal { get; set; } = 800f;
        public float GuildTownReveal { get; set; } = 500f;
        public float KnownGateReveal { get; set; } = 100f;

        /// <summary>Every gate placed in the world. A gate with no site here is not on the map, and the board offers it as before.</summary>
        public List<GateSite> Gates { get; } = new List<GateSite>();

        /// <summary>Regions open from the start (the Greenmarch). Others open by rank and story (ticket 25), kept in the host's world.</summary>
        public List<string> StartingRegions { get; } = new List<string>();

        /// <summary>How far the guild town reaches from the hub's centre: nobody rides inside it (ticket 42).</summary>
        public float TownRadius { get; set; } = 40f;

        /// <summary>How close the host must stand to a gate's entrance to take the party in.</summary>
        public float EntranceRadius { get; set; } = 3f;

        /// <summary>How close a player must come to a hidden gate to find it.</summary>
        public float FindRadius { get; set; } = 20f;

        /// <summary>Monsters each gate keeps round its entrance (ticket 43): its own kinds, while its tile is loaded and it is not cleared. Ticket 171: more.</summary>
        public int LeakCount { get; set; } = 5;

        /// <summary>How far from the entrance a leaked monster appears (ticket 171: wider).</summary>
        public float LeakRadius { get; set; } = 16f;

        /// <summary>A leaked monster only chases players within this many metres of its gate, and walks back otherwise (ticket 171: further).</summary>
        public float LeakLeash { get; set; } = 45f;

        /// <summary>Each settlement's spots for its townsfolk (ticket 171). A place with none has no townsfolk.</summary>
        public List<TownLayout> Towns { get; } = new List<TownLayout>();

        /// <summary>Where herds of wild animals live (ticket 171), planned at bake time.</summary>
        public List<WildSite> WildSites { get; } = new List<WildSite>();

        /// <summary>Wild animals' numbers (ticket 171).</summary>
        public WildlifeDefinition Wildlife { get; set; } = new WildlifeDefinition();

        /// <summary>Roaming packs of monsters, not tied to a gate (ticket 171, ADR 0038). Null for none (the overworld asset always sets them).</summary>
        public RoamingPacksDefinition Packs { get; set; }

        /// <summary>How long after one is killed before the gate leaks another.</summary>
        public float LeakRespawnSeconds { get; set; } = 60f;

        /// <summary>A gate in a region that is not open: XP from its enemies, as a percentage (ADR 0015). Loot is not cut.</summary>
        public int UnopenedRegionXpPercent { get; set; } = 25;

        /// <summary>The site of <paramref name="gateId"/>, or null when it is not on the map.</summary>
        public GateSite SiteOf(string gateId)
        {
            foreach (var site in Gates) if (site != null && site.GateId == gateId) return site;
            return null;
        }
    }

    /// <summary>A gate's place in the world.</summary>
    public sealed class GateSite
    {
        /// <summary>The gate, by its id in <see cref="SimulationConfig.Gates"/>.</summary>
        public string GateId { get; set; }

        /// <summary>Where its entrance stands.</summary>
        public Vec3 Entrance { get; set; }

        public string Region { get; set; }

        /// <summary>Known to the guild from the start (story gates, each region's first gate): never hidden.</summary>
        public bool KnownFromStart { get; set; }

        /// <summary>A story scene that must have played before the gate can be entered (ticket 111: the Watchtower after the Battlefield). Null for none.</summary>
        public string RequiresSceneId { get; set; }
    }
}
