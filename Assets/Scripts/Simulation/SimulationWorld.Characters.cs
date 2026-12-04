using System;
using System.Linq;

namespace HunterSystem.Simulation
{
    /// <summary>Characters entering and leaving a world: what a player keeps between sessions (ticket 15).</summary>
    public sealed partial class SimulationWorld
    {
        /// <summary>The player's character as it stands now, to save or to carry into another session.</summary>
        public CharacterRecord CaptureCharacter(PlayerId id)
        {
            if (!_playersById.TryGetValue(id, out var player)) throw new ArgumentException($"{id} is not in the simulation.", nameof(id));
            var record = new CharacterRecord
            {
                Name = player.Name,
                Look = player.Look,
                ClassId = player.Class?.Id,
                Level = player.Level,
                Xp = player.Xp,
                UnspentStatPoints = player.UnspentStatPoints,
                Stats = (int[])player.Stats.Clone(),
                HasMount = player.HasMount,
                HorseCoat = player.HorseCoat,
                PetOutId = player.PetOutId,
            };
            record.Specialties.AddRange(player.Specialties.Select(s => s.Id));
            record.PassedTrials.AddRange(player.PassedTrials);
            record.KnownSkills.AddRange(player.KnownSkills.Select(s => s.Id));
            for (var i = 0; i < SkillSlotCount; i++) record.SkillBar[i] = player.SkillSlots[i]?.Id;
            record.Modifiers.AddRange(player.Modifiers);
            record.Gold = player.Gold;
            record.Scrolls.AddRange(player.Scrolls.Select(s => s.Id));
            record.QuestRewards.AddRange(player.QuestRewards);
            foreach (var pet in player.Pets) { record.PetIds.Add(pet.Definition.Id); record.PetXp.Add(pet.Xp); }
            record.FoundFusions.AddRange(player.FoundFusions);
            record.KnownRecipes.AddRange(player.KnownRecipes);
            record.KnownGearRecipes.AddRange(player.KnownGearRecipes);
            record.CraftCount = player.CraftCount;
            record.MealsCooked = player.MealsCooked;
            record.Duplicates.AddRange(player.Duplicates.Select(d => d.Id));
            foreach (var pair in player.Materials) record.Materials[pair.Key] = pair.Value;
            foreach (var pair in player.GatheredAt) record.GatheredAt[pair.Key] = pair.Value;
            foreach (var pair in player.PotionStacks) record.Potions[pair.Key] = pair.Value;
            foreach (var pair in player.FoodStacks) record.Food[pair.Key] = pair.Value;
            foreach (var kit in player.CampKits) { record.CampKitIds.Add(kit.Id); record.CampKitConditions.Add(kit.Condition); }
            record.StoredGear.AddRange(player.StoredGear.Select(g => g.Id));
            foreach (var pair in player.StoredMaterials) record.StoredMaterials[pair.Key] = pair.Value;
            record.Gear.AddRange(player.Bag.Select(g => g.Id));
            for (var slot = 0; slot < GearDefinition.SlotCount; slot++) record.Worn[slot] = player.Worn[slot]?.Id;
            return record;
        }

        /// <summary>
        /// Adds a player who brings <paramref name="character"/> with them (their own save, or a
        /// guest joining a host). The character arrives at full health with nothing on cooldown.
        /// <para>
        /// A record comes from the player's own machine, so nothing in it is trusted to be
        /// well-formed: values outside the rules are brought inside them (level to the cap, XP
        /// into its level, stats no lower than the start), skills the game no longer has are
        /// dropped, and skills its level should have (added to the game since) are learned.
        /// It is not checked for honesty; sessions are host-run among friends (spec, out of scope).
        /// </para>
        /// </summary>
        public void AddPlayer(PlayerId id, Vec3 spawnPosition, CharacterRecord character)
        {
            if (character == null) throw new ArgumentNullException(nameof(character));
            AddPlayer(id, spawnPosition, ClassOf(character));
            var player = _playersById[id];
            player.Name = HunterNames.Clean(character.Name);
            player.Look = new CharacterLook(character.Look.Colour, character.Look.Build);
            if (!character.IsNew) Apply(player, character);
            player.MaxHealth = ComputeMaxHealth(player);
            player.Health = player.MaxHealth;
        }

        /// <summary>
        /// Gives a player the name and look chosen in the character creator (ticket 28), at once. Made
        /// at the menu or offline, before play, like the class; in play, looks change by a command in the hub.
        /// </summary>
        public void SetNameAndLook(PlayerId id, string name, CharacterLook look)
        {
            var player = FindPlayer(id);
            player.Name = HunterNames.Clean(name);
            player.Look = look;
        }

        /// <summary>In the hub: change how the player looks (ticket 28). Elsewhere it does nothing.</summary>
        private void TryChangeLook(Player player, CharacterLook look, int tick)
        {
            if (!InHub || player.Look == look) return;
            player.Look = look;
            _events.Add(new LookChanged(tick, player.Id, look));
        }

        /// <summary>The record's class in this game, or null (none chosen, or one the game does not have).</summary>
        private ClassDefinition ClassOf(CharacterRecord character) => _config.ClassById(character.ClassId);

        /// <summary>
        /// Swaps a player's character for <paramref name="character"/> where they stand (a returning
        /// guest whose own save is further along than the one the session kept). Immediate; the
        /// same rules as bringing a character in. A standing player is at full health afterwards;
        /// a defeated one stays defeated.
        /// </summary>
        public void ReplaceCharacter(PlayerId id, CharacterRecord character)
        {
            if (character == null) throw new ArgumentNullException(nameof(character));
            if (!_playersById.TryGetValue(id, out var player)) throw new ArgumentException($"{id} is not in the simulation.", nameof(id));
            player.Name = HunterNames.Clean(character.Name);
            player.Look = new CharacterLook(character.Look.Colour, character.Look.Build);
            if (character.IsNew)
            {
                player.MaxHealth = ComputeMaxHealth(player);
                player.Health = player.MaxHealth;
                return;
            }
            player.ClearCharge();
            player.SkillReadyAtTick.Clear();
            player.SkillCooldownTicks.Clear();
            var defeated = !player.IsAlive;
            player.Class = ClassOf(character);
            player.JumpHeightPercent = player.Class?.JumpHeightPercent ?? 100;
            Apply(player, character);
            if (defeated) player.Health = 0; // swapping characters is not a revive
        }

        /// <summary>
        /// For testing only (the test arena): makes the player a <paramref name="classId"/> where
        /// they stand, though a class is otherwise permanent. The old class's stats for past levels
        /// are swapped for the new class's (placed points stay), its skills for the new class's up
        /// to the player's level, and the new class's weapon is given and worn. Bag, gold and
        /// modifiers stay. Nothing here saves; the arena does not autosave.
        /// </summary>
        public void ChangeClassForTesting(PlayerId id, string classId)
        {
            var player = FindPlayer(id);
            var chosen = _config.ClassById(classId) ?? throw new ArgumentException($"There is no class '{classId}'.", nameof(classId));
            var record = CaptureCharacter(id);
            var pastLevels = Math.Max(0, player.Level - 1);
            for (var i = 0; i < record.Stats.Length; i++)
                record.Stats[i] += (chosen.StatPerLevel(i) - (player.Class?.StatPerLevel(i) ?? 0)) * pastLevels;
            if (record.ClassId != chosen.Id)
            {
                record.Specialties.Clear(); // specialties and trials belong to their class
                record.PassedTrials.Clear();
            }
            // The arena's class swap leaves behind the skills of the class it came from (a scroll teaches the new class's).
            record.KnownSkills.RemoveAll(s => _config.Skills.FirstOrDefault(k => k.Id == s) is { ClassId: { } skillClass } && skillClass != chosen.Id);
            for (var i = 0; i < record.SkillBar.Length; i++)
                if (record.SkillBar[i] != null && !record.KnownSkills.Contains(record.SkillBar[i])) record.SkillBar[i] = null;
            record.ClassId = chosen.Id;
            if (GearById(chosen.StartingWeaponId) is { } weapon)
            {
                if (!record.Gear.Contains(weapon.Id)) record.Gear.Add(weapon.Id);
                record.Worn[(int)GearSlot.Weapon] = weapon.Id;
            }
            ReplaceCharacter(id, record);
        }

        private void Apply(Player player, CharacterRecord character)
        {
            var progression = _config.Progression;

            // A save from before a lower level cap (ticket 112): the character loads at the cap with every spent point refunded,
            // so the player has the cap's whole total of free points to spend again. Stats go back to the base values plus the
            // class's bonus for the levels up to the cap. At or under the cap nothing changes.
            if (character.Level > progression.LevelCap)
            {
                var levelsGained = Math.Max(0, progression.LevelCap - 1);
                player.Level = progression.LevelCap;
                player.Xp = 0;
                player.UnspentStatPoints = progression.FreePointsPerLevel * levelsGained;
                for (var i = 0; i < player.Stats.Length; i++)
                    player.Stats[i] = progression.StartingStatValue + (player.Class?.StatPerLevel(i) ?? 0) * levelsGained;
            }
            else
            {
                player.Level = Math.Max(character.Level, 1);
                player.Xp = Math.Min(Math.Max(character.Xp, 0), Math.Max(0, XpToNextLevel(player) - 1));
                player.UnspentStatPoints = Math.Max(character.UnspentStatPoints, 0);
                for (var i = 0; i < player.Stats.Length; i++)
                {
                    var saved = character.Stats != null && i < character.Stats.Length ? character.Stats[i] : progression.StartingStatValue;
                    player.Stats[i] = Math.Max(saved, progression.StartingStatValue);
                }
            }

            // Specialties (ticket 26), before skills: they decide which specialty skills the character keeps.
            // One the game no longer has, from another class, or whose parent was dropped, is dropped; passed trials stay passed.
            RestoreSpecialties(player, character);

            // Skills: what it knew and the game still has, in the order it learned them...
            player.KnownSkills.Clear();
            Array.Clear(player.SkillSlots, 0, SkillSlotCount);
            foreach (var skillId in character.KnownSkills ?? Enumerable.Empty<string>())
            {
                var skill = _config.Skills.FirstOrDefault(s => s.Id == skillId);
                if (skill != null && !player.KnownSkills.Contains(skill)) player.KnownSkills.Add(skill);
            }
            // ...on the bar where it kept them (a skill in one slot only)...
            for (var slot = 0; slot < SkillSlotCount && character.SkillBar != null && slot < character.SkillBar.Length; slot++)
            {
                var skill = player.KnownSkills.FirstOrDefault(s => s.Id == character.SkillBar[slot]);
                if (skill != null && Array.IndexOf(player.SkillSlots, skill) < 0) player.SkillSlots[slot] = skill;
            }
            // A character keeps every skill it knows (ticket 113); new skills now come only from scrolls.
            player.KnownGearRecipes.Clear();
            foreach (var recipeId in character.KnownGearRecipes ?? Enumerable.Empty<string>())
                if (GearRecipeById(recipeId) != null && !player.KnownGearRecipes.Contains(recipeId)) player.KnownGearRecipes.Add(recipeId);
            player.CraftCount = Math.Max(0, character.CraftCount);
            player.KnownRecipes.Clear();
            foreach (var recipeId in character.KnownRecipes ?? Enumerable.Empty<string>())
                if (RecipeById(recipeId) != null && !player.KnownRecipes.Contains(recipeId)) player.KnownRecipes.Add(recipeId);
            player.MealsCooked = Math.Max(0, character.MealsCooked);
            player.FoundFusions.Clear();
            foreach (var fusionId in character.FoundFusions ?? Enumerable.Empty<string>())
                if (FusionById(fusionId) != null && !player.FoundFusions.Contains(fusionId)) player.FoundFusions.Add(fusionId);
            player.Pets.Clear(); // a pet the game no longer has is dropped (ticket 157)
            for (var i = 0; i < (character.PetIds?.Count ?? 0); i++)
                if (_config.PetById(character.PetIds[i]) is { } owned) GivePet(player, owned, i < character.PetXp.Count ? Math.Max(0, character.PetXp[i]) : 0);
            player.PetOutId = player.Pets.Any(p => p.Definition.Id == character.PetOutId) ? character.PetOutId : null;
            player.QuestRewards.Clear();
            foreach (var gateId in character.QuestRewards ?? Enumerable.Empty<string>())
                if (!player.QuestRewards.Contains(gateId)) player.QuestRewards.Add(gateId);
            player.Scrolls.Clear();
            foreach (var scrollId in character.Scrolls ?? Enumerable.Empty<string>())
                if (ScrollById(scrollId) is { } held) player.Scrolls.Add(held);

            player.Modifiers.Clear();
            foreach (var modifier in character.Modifiers ?? Enumerable.Empty<ModifierDefinition>())
                if (modifier != null && !player.Modifiers.Any(m => m.Id == modifier.Id)) player.Modifiers.Add(modifier);

            // Gold, and duplicates the game still drops (one it no longer has cannot be priced, so it is dropped).
            player.HasMount = character.HasMount;
            player.Mounted = false; // a character arrives on foot
            player.HorseCoat = character.HorseCoat;
            player.Gold = Math.Max(0, character.Gold);
            player.Materials.Clear();
            foreach (var pair in character.Materials ?? new System.Collections.Generic.Dictionary<string, int>())
                if (pair.Value > 0 && MaterialById(pair.Key) != null) player.Materials[pair.Key] = pair.Value; // one the game no longer has is dropped
            player.FoodStacks.Clear();
            foreach (var pair in character.Food ?? new System.Collections.Generic.Dictionary<string, int>())
                if (pair.Value > 0 && FoodById(pair.Key) != null) player.FoodStacks[pair.Key] = pair.Value;
            player.CampKits.Clear();
            for (var i = 0; character.CampKitIds != null && i < character.CampKitIds.Count; i++)
                if (CampingGearById(character.CampKitIds[i]) != null)
                    player.CampKits.Add(new CampKit { Id = character.CampKitIds[i], Condition = Math.Clamp(i < character.CampKitConditions.Count ? character.CampKitConditions[i] : NewKitCondition, 0, NewKitCondition) });
            player.PotionStacks.Clear();
            player.PotionReadyAtTick = 0;
            foreach (var pair in character.Potions ?? new System.Collections.Generic.Dictionary<string, int>())
                if (pair.Value > 0 && PotionById(pair.Key) != null) player.PotionStacks[pair.Key] = pair.Value;
            player.GatheredAt.Clear();
            foreach (var pair in character.GatheredAt ?? new System.Collections.Generic.Dictionary<string, int>()) player.GatheredAt[pair.Key] = pair.Value;
            player.StoredMaterials.Clear();
            foreach (var pair in character.StoredMaterials ?? new System.Collections.Generic.Dictionary<string, int>())
                if (pair.Value > 0 && MaterialById(pair.Key) != null) player.StoredMaterials[pair.Key] = pair.Value;
            player.StoredGear.Clear();
            foreach (var id in character.StoredGear ?? new System.Collections.Generic.List<string>())
                if (GearById(id) is { } stored && !player.StoredGear.Contains(stored)) player.StoredGear.Add(stored);
            player.Duplicates.Clear();
            foreach (var id in character.Duplicates ?? Enumerable.Empty<string>())
                if (LootById(id) is { } item) player.Duplicates.Add(item);

            // Gear the game still has (a piece removed from the game is dropped), worn only in its own slot.
            player.Bag.Clear();
            Array.Clear(player.Worn, 0, player.Worn.Length);
            foreach (var id in character.Gear ?? Enumerable.Empty<string>())
                if (GearById(id) is { } gear && !player.Bag.Contains(gear)) player.Bag.Add(gear);
            for (var slot = 0; slot < GearDefinition.SlotCount && character.Worn != null && slot < character.Worn.Length; slot++)
                if (player.Bag.FirstOrDefault(g => g.Id == character.Worn[slot]) is { } worn && (int)worn.Slot == slot) player.Worn[slot] = worn;
            IssueStartingWeapon(player);

            player.MaxHealth = ComputeMaxHealth(player);
            player.Health = player.MaxHealth;
        }
    }
}
