using System;
using UnityEngine;

namespace HunterSystem.Game
{
    /// <summary>
    /// What the overworld is dressed with (ticket 49): the nature scattered on every tile as it streams in
    /// (trees, bushes, rocks, grass), and the buildings the bake lays out in towns and villages. The art is
    /// placeholder (labelled AI, made by Hunter System > Overworld > Make Placeholder Environment Art): swap a
    /// kind's mesh and materials here for real art and nothing else changes. Tune the numbers here; the
    /// nature follows at once, the buildings at the next bake.
    /// </summary>
    [CreateAssetMenu(menuName = "Hunter System/Overworld Environment", fileName = "Environment")]
    public sealed class EnvironmentAsset : ScriptableObject
    {
        /// <summary>One kind of scattered nature: a pine, a rock, a grass tuft.</summary>
        [Serializable]
        public sealed class PropKind
        {
            public string id = "";
            public Mesh mesh;
            [Tooltip("One per submesh")] public Material[] materials = new Material[0];
            [Min(0f), Tooltip("How many per hectare (100 × 100 m) where it grows at all")] public float perHectare = 10f;
            [Range(0f, 1f), Tooltip("Share of the ground it grows on: 1 everywhere, lower for patches (woods, clearings)")] public float cover = 0.5f;
            [Min(1f), Tooltip("How big its patches are, in metres")] public float patchSize = 120f;
            [Tooltip("Patches of kinds with the same group line up (a wood's pines and bushes); different groups are independent")] public int patchGroup;
            [Min(0.01f)] public float minScale = 0.8f;
            [Min(0.01f)] public float maxScale = 1.3f;
            [Range(0f, 60f), Tooltip("Steepest ground it stands on, in degrees")] public float maxSlope = 25f;
            [Min(0f), Tooltip("Metres it keeps from roads, towns, buildings and gate entrances")] public float clearance = 4f;
            [Min(0f), Tooltip("Sunk this far into the ground, so slopes show no gap")] public float sink = 0.2f;
            [Min(10f), Tooltip("Drawn only on tiles this close to the camera")] public float drawDistance = 600f;
            public bool castShadows = true;
            [Min(0f), Tooltip("Grows only within this many metres of steep ground (mountain sides): boulders under the peaks. 0 = anywhere.")] public float nearSteepWithin;
            [Range(5f, 80f), Tooltip("What counts as steep ground for Near Steep Within, in degrees")] public float steepDegrees = 30f;
            [Tooltip("A forest tree: where its patches lie is forest, for a place's trade (ticket 85)")] public bool tree;

            [Header("Variety (ticket 173)")]
            [Range(0f, 20f), Tooltip("Most it leans from upright, in degrees, each piece its own way")] public float maxTilt = 4f;
            [Range(0f, 0.5f), Tooltip("Each piece is stretched or squashed upwards by up to this share, so no two match")] public float heightJitter = 0.15f;
            [Range(0f, 1f), Tooltip("How far into its patches it thins out at their edges (0: a hard edge; 1: thins all the way to the middle): woodland edges")] public float edgeSoftness = 0.35f;
            [Range(0f, 0.8f), Tooltip("Share of its patches left as small clearings")] public float clearings = 0.12f;
            [Min(5f), Tooltip("How big a clearing is, in metres")] public float clearingSize = 30f;
        }

        /// <summary>
        /// Small things scattered thickly round the camera (ticket 173): grass tufts, flowers, small bushes, pebbles. Never on streets, in buildings,
        /// in fields' crop rows or on water; thinned out towards its draw distance; drawn instanced and without shadows.
        /// </summary>
        [Serializable]
        public sealed class CoverKind
        {
            public string id = "";
            public Mesh mesh;
            [Tooltip("One per submesh; Enable GPU Instancing on each")] public Material[] materials = new Material[0];
            [Min(0f), Tooltip("How many per square metre where it grows at all, at full density")] public float perSquareMetre = 1f;
            [Range(0f, 1f), Tooltip("Share of the ground it grows on")] public float cover = 0.7f;
            [Min(1f), Tooltip("How big its patches are, in metres")] public float patchSize = 20f;
            public int patchGroup;
            [Min(0.01f)] public float minScale = 0.7f;
            [Min(0.01f)] public float maxScale = 1.3f;
            [Range(0f, 60f), Tooltip("Steepest ground it grows on, in degrees")] public float maxSlope = 35f;
            [Min(0f), Tooltip("Metres it keeps from roads and streets")] public float clearance = 0.5f;
            [Min(1f), Tooltip("Drawn only this close to the camera, in metres (on High; lower levels draw nearer)")] public float drawDistance = 45f;
            [Range(0f, 1f), Tooltip("Share of the draw distance at full density; it thins to nothing beyond")] public float fullWithin = 0.45f;
            [Min(0f)] public float sink = 0.03f;
        }

        /// <summary>A region's own ground (ticket 173): its grass and dirt are tinted this colour.</summary>
        [Serializable]
        public sealed class RegionGround
        {
            public string region = "";
            public Color tint = Color.white;
        }

        /// <summary>How the ground is painted (ticket 173, ADR 0037): the colours it blends between and the rules for each.</summary>
        [Serializable]
        public sealed class GroundLook
        {
            public Color grass = new Color(0.45f, 0.62f, 0.29f);
            public Color dryGrass = new Color(0.62f, 0.63f, 0.33f);
            public Color dirt = new Color(0.47f, 0.37f, 0.25f);
            public Color rock = new Color(0.5f, 0.48f, 0.45f);
            public Color sand = new Color(0.86f, 0.79f, 0.58f);
            public Color mud = new Color(0.33f, 0.27f, 0.19f);
            public Color road = new Color(0.6f, 0.53f, 0.41f);
            [Tooltip("The trodden ground under a building")] public Color plot = new Color(0.52f, 0.45f, 0.35f);
            public Color climbable = new Color(0.55f, 0.42f, 0.3f);
            [Range(0f, 90f), Tooltip("Slope where bare rock starts to show, in degrees")] public float rockFrom = 26f;
            [Range(0f, 90f), Tooltip("Slope that is all rock, in degrees")] public float rockFull = 40f;
            [Min(0f), Tooltip("How far a river's or lake's muddy bank reaches, in metres")] public float mudReach = 4f;
            [Range(0f, 1f), Tooltip("Share of the grass in dry patches")] public float dryPatches = 0.35f;
            [Min(1f)] public float patchSize = 40f;
            [Range(0f, 0.5f), Tooltip("How much each spot is lightened or darkened at random")] public float colourNoise = 0.06f;
            public RegionGround[] regions =
            {
                new RegionGround { region = "greenmarch", tint = Color.white },
                new RegionGround { region = "brokenstone", tint = new Color(0.92f, 0.9f, 0.82f) },
                new RegionGround { region = "saltreach", tint = new Color(1.05f, 1f, 0.85f) },
                new RegionGround { region = "fenward", tint = new Color(0.78f, 0.82f, 0.7f) },
                new RegionGround { region = "ashen", tint = new Color(0.72f, 0.66f, 0.62f) },
                new RegionGround { region = "riftlands", tint = new Color(0.85f, 0.8f, 0.9f) },
            };

            public GroundMesh.Palette ToPalette() => new GroundMesh.Palette
            {
                Grass = grass, DryGrass = dryGrass, Dirt = dirt, Rock = rock, Sand = sand, Mud = mud, Road = road, Plot = plot, Climbable = climbable,
                RockFrom = rockFrom, RockFull = Mathf.Max(rockFrom + 1f, rockFull), MudReach = mudReach, DryPatches = dryPatches, PatchSize = patchSize, ColourNoise = colourNoise,
            };

            public Color TintOf(string region)
            {
                foreach (var r in regions ?? new RegionGround[0]) if (r != null && r.region == region) return r.tint;
                return Color.white;
            }
        }

        /// <summary>One kind of building, for town layouts.</summary>
        [Serializable]
        public sealed class BuildingKind
        {
            public string id = "";
            public Mesh mesh;
            [Tooltip("One per submesh")] public Material[] materials = new Material[0];
            [Tooltip("Width (X) and depth (Z) of the ground it blocks, in metres. Its door faces +Z.")] public Vector2 footprint = new Vector2(6f, 6f);
            [Tooltip("What it is in a layout: hall, inn, shop, house, well, tower, keep, or a trade's (ticket 85): sawmill, mine, net-shed…")] public string role = "house";
            [Tooltip("Walked over rather than round (a stump, a cart track): the bake leaves its ground open (ticket 85)")] public bool walkable;
            [Tooltip("A small prop (lamp, crate, fence…) drawn with GPU instancing, one call per kind, instead of one object each (ticket 87). Its materials need Enable GPU Instancing.")] public bool instanced;
            [Min(10f), Tooltip("An instanced prop is drawn only this close to the camera, in metres")] public float drawDistance = 220f;
            [Min(50f), Tooltip("A whole building is drawn only this close to the camera on High, in metres; the lower graphics levels draw nearer (ticket 170). Castles and walls keep a long reach so towns read from afar")] public float farDistance = 900f;

            [Header("Walked into (ticket 172)")]
            [Tooltip("For a building you walk into: its mesh is the shell (walls with the door gap, and the floor), and this its roof, hidden while a hunter is inside")] public Mesh roof;
            [Tooltip("Its door, hinged at its left edge: swings open as someone comes near")] public Mesh door;
            [Min(0f), Tooltip("How high its walls are, in metres: they are cut down to the cut-away height while a hunter is inside")] public float wallHeight = 3f;
        }

        /// <summary>One kind of furniture inside the buildings (ticket 172), drawn instanced near the camera. Its mesh stands on a 1 × 1 m footprint, stretched to each piece's size.</summary>
        [Serializable]
        public sealed class InteriorKind
        {
            public string id = "";
            public Mesh mesh;
            [Tooltip("One per submesh; Enable GPU Instancing on each")] public Material[] materials = new Material[0];
        }

        /// <summary>
        /// A region's look for its buildings (ticket 84): each material listed is swapped for another, so the same
        /// house is thatch and timber in one region and stone and slate in the next.
        /// </summary>
        [Serializable]
        public sealed class RegionLook
        {
            [Tooltip("The region's id, as gates and places name it: greenmarch, brokenstone, saltreach, fenward, ashen, riftlands")] public string region = "";
            public MaterialSwap[] swaps = new MaterialSwap[0];
        }

        [Serializable]
        public sealed class MaterialSwap
        {
            public Material from;
            public Material to;
        }

        [Tooltip("Changes every tile's scatter at once")] public int seed = 49;
        public PropKind[] props = new PropKind[0];
        public BuildingKind[] buildings = new BuildingKind[0];
        [Tooltip("Each region's materials for its buildings (ticket 84); a region not listed keeps the kinds' own")] public RegionLook[] regionLooks = new RegionLook[0];

        [Header("Ground (ticket 173)")]
        public GroundLook ground = new GroundLook();
        [Tooltip("Thick small cover round the camera: tufts, flowers, pebbles")] public CoverKind[] cover = new CoverKind[0];
        [Tooltip("Ground cover's density on Low, Medium and High (a share of each kind's)")] public float[] coverDensityByLevel = { 0.35f, 0.7f, 1f };
        [Tooltip("Ground cover's draw distance on Low, Medium and High (a share of each kind's)")] public float[] coverDistanceByLevel = { 0.6f, 0.85f, 1f };
        [Tooltip("Scattered nature's density on Low, Medium and High (a share of each kind's); trees and rocks keep theirs")] public float[] smallNatureByLevel = { 0.5f, 0.8f, 1f };

        /// <summary>A per-level number (Low, Medium, High) for the running graphics level, the last for any level past the list.</summary>
        public static float ForLevel(float[] byLevel, int level, float fallback = 1f)
        {
            if (byLevel == null || byLevel.Length == 0) return fallback;
            return byLevel[Mathf.Clamp(level, 0, byLevel.Length - 1)];
        }

        [Header("Insides (ticket 172)")]
        [Tooltip("The furniture: one kind per id the interior kits name")] public InteriorKind[] interiors = new InteriorKind[0];
        [Tooltip("Furniture is drawn only this close to the camera on Low, Medium and High, in metres")] public float[] interiorDistanceByLevel = { 25f, 40f, 60f };
        [Min(0.3f), Tooltip("How high the walls of the building a hunter is in are cut down to, in metres, so the camera sees in")] public float cutAwayHeight = 1.1f;
        [Tooltip("Lights inside lit at night, at most, on Low, Medium and High: the nearest buildings get them")] public int[] nightLightsByLevel = { 3, 6, 10 };
        [Min(0.5f)] public float nightLightRange = 7f;
        [Min(0f)] public float nightLightIntensity = 2.5f;
        public Color nightLightColour = new Color(1f, 0.72f, 0.4f);

        public InteriorKind Interior(string id)
        {
            foreach (var k in interiors ?? new InteriorKind[0]) if (k != null && k.id == id) return k;
            return null;
        }

        [Header("Towns")]
        [Min(0f), Tooltip("Open ground kept round a town's centre (the square, the board, where players stand)")] public float squareRadius = 12f;
        [Min(0f), Tooltip("Metres a building keeps from a road's edge")] public float roadClearance = 3f;
        [Min(0f), Tooltip("Metres between buildings")] public float buildingGap = 3f;

        /// <summary>A building kind's materials as they look in <paramref name="region"/>.</summary>
        public Material[] MaterialsFor(BuildingKind kind, string region)
        {
            if (kind == null) return new Material[0];
            RegionLook look = null;
            foreach (var l in regionLooks ?? new RegionLook[0]) if (l != null && l.region == region) { look = l; break; }
            if (look == null || look.swaps == null || look.swaps.Length == 0) return kind.materials;
            var result = (Material[])kind.materials.Clone();
            for (var i = 0; i < result.Length; i++)
                foreach (var swap in look.swaps)
                    if (swap != null && swap.from != null && swap.to != null && result[i] == swap.from) { result[i] = swap.to; break; }
            return result;
        }

        /// <summary>
        /// Whether (x, z) lies in a forest (ticket 85): under the patches of a tree kind that grows thick (at least
        /// <see cref="forestPerHectare"/> a hectare). The patches alone: the ground there is not checked.
        /// </summary>
        public bool IsWoodland(float x, float z)
        {
            foreach (var k in props)
                if (k != null && k.tree && k.perHectare >= forestPerHectare && k.patchSize > 0f &&
                    EnvironmentScatter.Patch(seed, k.patchGroup, x / k.patchSize, z / k.patchSize) <= k.cover)
                    return true;
            return false;
        }

        [Tooltip("A tree kind this thick a hectare or more makes forest, for a place's trade (ticket 85)")] [Min(0f)] public float forestPerHectare = 80f;

        public BuildingKind Building(string id)
        {
            foreach (var b in buildings) if (b != null && b.id == id) return b;
            return null;
        }
    }
}
