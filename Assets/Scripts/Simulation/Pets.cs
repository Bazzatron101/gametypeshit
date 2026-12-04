using System;
using System.Collections.Generic;
using System.Linq;

namespace HunterSystem.Simulation
{
    /// <summary>A pet a hunter has (ticket 157): which one, and what it has earned. Saved with the character.</summary>
    public sealed class OwnedPet
    {
        public PetDefinition Definition;
        public int Xp;

        /// <summary>1 up; set by <see cref="SimulationWorld"/> from the config's curve.</summary>
        public int Level = 1;
    }

    /// <summary>What a screen sees of one of a hunter's pets (ticket 157).</summary>
    public sealed class PetState
    {
        public PetDefinition Definition { get; }
        public int Level { get; }
        public int Xp { get; }
        public bool IsOut { get; }

        /// <summary>This pet's perk amount at its level.</summary>
        public float PerkAmount => Definition.AmountAt(Level);

        public PetState(PetDefinition definition, int level, int xp, bool isOut)
        {
            Definition = definition;
            Level = level;
            Xp = xp;
            IsOut = isOut;
        }
    }

    /// <summary>A wild pet standing in the overworld (ticket 157), waiting to be offered its food. Each hunter tames their own: it stays for others.</summary>
    public sealed class WildPet
    {
        public string Id { get; set; }
        public string PetId { get; set; }
        public Vec3 Position { get; set; }
    }

    /// <summary>
    /// Where the wild pets stand (ticket 157), worked out the same way on every machine from the gate sites, as the recipe pages are:
    /// each pet that has a region goes beside a gate in that region (or, with none there, the first gate), off to the side of its entrance.
    /// </summary>
    public static class WildPetPlanner
    {
        public static List<WildPet> Plan(SimulationConfig config)
        {
            var wild = new List<WildPet>();
            var overworld = config.Overworld;
            if (overworld == null || overworld.Gates.Count == 0) return wild;
            var perSite = new Dictionary<string, int>();
            var distance = Math.Max(2f, overworld.LeakRadius) + 18f;
            foreach (var pet in (config.Pets ?? Array.Empty<PetDefinition>()).Where(p => p != null && p.WildRegion != null).OrderBy(p => p.Id, StringComparer.Ordinal))
            {
                var sites = overworld.Gates.Where(g => g != null && g.Region == pet.WildRegion).OrderBy(g => g.GateId, StringComparer.Ordinal).ToList();
                if (sites.Count == 0) sites = overworld.Gates.Where(g => g != null).OrderBy(g => g.GateId, StringComparer.Ordinal).ToList();
                var site = sites[Math.Abs(StableHash(pet.Id)) % sites.Count];
                perSite.TryGetValue(site.GateId, out var n);
                perSite[site.GateId] = n + 1;
                var angle = (0.6f + n * 0.31f) * 2f * (float)Math.PI;
                wild.Add(new WildPet
                {
                    Id = $"wild-{pet.Id}", PetId = pet.Id,
                    Position = new Vec3(site.Entrance.X + (float)Math.Cos(angle) * distance, 0f, site.Entrance.Z + (float)Math.Sin(angle) * distance),
                });
            }
            return wild;
        }

        private static int StableHash(string text)
        {
            var h = 17;
            foreach (var c in text) h = h * 31 + c;
            return h & 0x7fffffff;
        }
    }

    /// <summary>
    /// Pets (ticket 157, ADR 0033). A hunter has pets they tamed (offering a wild pet its food) or won (a gate's pet reward), and one is out at a time,
    /// except in the middle of a fight. The pet out gives its perk, grown by its level, and nips the hunter's foe for a little damage. It cannot be hurt
    /// and is never lost. It gains experience from nipping and levels up.
    /// </summary>
    public sealed partial class SimulationWorld
    {
        private IReadOnlyList<WildPet> _wildPets;

        /// <summary>The wild pets standing in the overworld.</summary>
        public IReadOnlyList<WildPet> WildPets => _wildPets ??= _config.Overworld == null ? Array.Empty<WildPet>() : WildPetPlanner.Plan(_config);

        /// <summary>How close a hunter stands to offer a wild pet its food.</summary>
        public const float TameReach = 3f;

        /// <summary>The nearest wild pet within reach, or null. Never in a gate.</summary>
        public WildPet WildPetInReach(PlayerId id)
        {
            if (!InOverworld) return null;
            var at = FindPlayer(id).Position;
            WildPet best = null;
            var bestDistance = TameReach;
            foreach (var wild in WildPets)
            {
                var d = Flat(at - wild.Position).Length;
                if (d <= bestDistance) { best = wild; bestDistance = d; }
            }
            return best;
        }

        /// <summary>A pet's definition by id, or null.</summary>
        public PetDefinition PetDefinitionOf(string petId) => _config.PetById(petId);

        /// <summary>The name of the food a wild pet takes.</summary>
        public string PetFoodName(string petId)
        {
            var food = _config.PetById(petId)?.TameIngredientId;
            if (food == null) return "food";
            foreach (var m in _config.Materials) if (m != null && m.Id == food) return m.Name;
            return food;
        }

        /// <summary>Whether the hunter has this pet already (its wild one shows greyed for them).</summary>
        public bool HasPet(PlayerId id, string petId) => FindPlayer(id).Pets.Any(p => p.Definition.Id == petId);

        /// <summary>The level a pet with <paramref name="xp"/> experience has: 1, plus one for each <see cref="SimulationConfig.PetXpPerLevel"/> times its level, up to the cap.</summary>
        public int PetLevelFor(int xp)
        {
            var level = 1;
            var need = _config.PetXpPerLevel;
            while (level < _config.PetMaxLevel && xp >= need) { xp -= need; level++; need = _config.PetXpPerLevel * level; }
            return level;
        }

        private OwnedPet GivePet(Player player, PetDefinition definition, int xp = 0)
        {
            var existing = player.Pets.Find(p => p.Definition.Id == definition.Id);
            if (existing != null) return existing;
            var owned = new OwnedPet { Definition = definition, Xp = xp, Level = PetLevelFor(xp) };
            player.Pets.Add(owned);
            return owned;
        }

        /// <summary>
        /// Gives <paramref name="id"/> the pet <paramref name="petId"/> and puts it out (tests, and tooling; hunters get theirs by taming or from a gate).
        /// Immediate. Host only. Returns false for a pet the game does not have.
        /// </summary>
        public bool GivePetAndSetOut(PlayerId id, string petId, int xp = 0)
        {
            var definition = _config.PetById(petId);
            if (definition == null) return false;
            var player = FindPlayer(id);
            GivePet(player, definition, xp);
            player.PetOutId = definition.Id;
            return true;
        }

        /// <summary>Takes <paramref name="id"/>'s pet away: they put it away (<see cref="SetPetOut"/> with null does that too). Immediate.</summary>
        public void SetPetOut(PlayerId id, string petId)
        {
            var player = FindPlayer(id);
            player.PetOutId = petId != null && player.Pets.Any(p => p.Definition.Id == petId) ? petId : null;
        }

        /// <summary>The chosen pet comes out, or none (null): not in the middle of a fight, and only one the hunter has.</summary>
        private void TrySetPetOut(Player player, string petId, int tick)
        {
            if (petId != null && !player.Pets.Any(p => p.Definition.Id == petId)) return;
            if (player.PetOutId == petId) return;
            if (player.LastFightTick != 0 && tick - player.LastFightTick < SecondsToTicks(_config.PetQuietSeconds)) return; // not mid-fight
            player.PetOutId = petId;
        }

        /// <summary>
        /// Offers the wild pet in reach its food: it takes one, and has a chance (<see cref="SimulationConfig.PetTameChancePercent"/>) of becoming the
        /// hunter's pet, once per pet. A refusal can try again. The roll is a hash of known values, so every machine agrees.
        /// </summary>
        private void TryTame(Player player, string wildId, int tick)
        {
            var wild = WildPetInReach(player.Id);
            if (wild == null || wild.Id != wildId || !player.IsAlive) return;
            var definition = _config.PetById(wild.PetId);
            if (definition == null || definition.TameIngredientId == null || player.Pets.Any(p => p.Definition.Id == definition.Id)) return;
            if (!player.Materials.TryGetValue(definition.TameIngredientId, out var have) || have <= 0) return;
            player.Materials[definition.TameIngredientId] = have - 1;
            if (player.Materials[definition.TameIngredientId] == 0) player.Materials.Remove(definition.TameIngredientId);
            var roll = Mix(Mix((uint)tick, (uint)player.Id.Value, 0x7E57u), StableId(definition.Id), (uint)have);
            if (roll % 100u >= (uint)Math.Clamp(_config.PetTameChancePercent, 0, 100)) return; // it sniffed the food and backed off
            GivePet(player, definition);
            if (player.PetOutId == null) player.PetOutId = definition.Id;
            _events.Add(new PetJoined(tick, player.Id, definition.Id));
        }

        /// <summary>The pet a gate gives for its first clear (ticket 157): each hunter who does not have it yet gets it.</summary>
        private void GrantPetReward(int tick)
        {
            var petId = _gate.Definition.RewardPetId;
            var definition = petId == null ? null : _config.PetById(petId);
            if (definition == null) return;
            foreach (var player in _players)
            {
                if (player.Away || player.Pets.Any(p => p.Definition.Id == definition.Id)) continue;
                GivePet(player, definition);
                if (player.PetOutId == null) player.PetOutId = definition.Id;
                _events.Add(new PetJoined(tick, player.Id, definition.Id));
            }
        }

        /// <summary>
        /// Each tick: a pet out nips its hunter's foe. After a fight in the last few seconds, every <see cref="SimulationConfig.PetNipIntervalSeconds"/>
        /// the nearest living enemy within reach of the hunter takes a few points of damage (more at a higher level), and the pet gains experience.
        /// Enemies ignore it. Hidden while the hunter rides.
        /// </summary>
        private void UpdatePet(Player player, int tick)
        {
            var pet = player.PetOut;
            if (pet == null || _config.PetNipDamage <= 0 || !player.IsAlive || player.Mounted || tick < player.PetNipAtTick) return; // a nip of 0 turns it off
            if (player.LastFightTick == 0 || tick - player.LastFightTick > SecondsToTicks(_config.PetQuietSeconds)) return;
            Enemy target = null;
            var best = _config.PetNipRange;
            foreach (var enemy in _enemies)
            {
                if (enemy.Health <= 0) continue;
                var d = Flat(enemy.Position - player.Position).Length;
                if (d <= best) { target = enemy; best = d; }
            }
            if (target == null) return;
            player.PetNipAtTick = tick + Math.Max(1, SecondsToTicks(_config.PetNipIntervalSeconds));
            var damage = Math.Max(1, (int)MathF.Round(_config.PetNipDamage * (1f + pet.Definition.PerkGrowthPercent / 100f * (pet.Level - 1)), MidpointRounding.AwayFromZero));
            DamageEnemy(player, target, damage, tick, null, secondary: true); // a nip never knocks back
            pet.Xp++;
            var level = PetLevelFor(pet.Xp);
            if (level != pet.Level)
            {
                pet.Level = level;
                _events.Add(new PetLeveledUp(tick, player.Id, pet.Definition.Id, level));
            }
        }

        private static uint StableId(string text)
        {
            var h = 2166136261u;
            foreach (var c in text) h = (h ^ c) * 16777619u;
            return h;
        }

        private void ValidatePets()
        {
            PetDefinition.Validate(_config.Pets);
            foreach (var gate in _config.Gates ?? Array.Empty<GateDefinition>())
                if (gate.RewardPetId != null && _config.PetById(gate.RewardPetId) == null)
                    throw new ArgumentException($"Gate '{gate.Id}' rewards pet '{gate.RewardPetId}', which is not in the game.", nameof(_config));
        }
    }
}
