using System.Collections.Generic;

namespace HunterSystem.Simulation
{
    /// <summary>
    /// An elite (ticket 68): a tougher, named version of an ordinary enemy, such as "Grimfang, Pack Leader" for a dire
    /// wolf. It fights exactly as the enemy it is based on, with more health, harder hits and a bigger body, and is
    /// worth more XP and drops loot. Gates say how likely an elite is and how many can appear
    /// (<see cref="GateDefinition.EliteChancePercent"/>, <see cref="GateDefinition.MaxElites"/>).
    /// </summary>
    public sealed class EliteDefinition
    {
        /// <summary>Stable, unique id: snapshots name an elite by it, so host and clients must hold the same list.</summary>
        public string Id { get; set; } = "";

        /// <summary>The name its nameplate shows, such as "Grimfang, Pack Leader".</summary>
        public string Name { get; set; } = "";

        /// <summary>The ordinary enemy it is an elite of. A room's spawn of this enemy may turn out to be the elite.</summary>
        public EnemyDefinition BasedOn { get; set; }

        /// <summary>Its health as a percentage of the base enemy's (party scaling then applies on top, as for any enemy).</summary>
        public int HealthPercent { get; set; } = 300;

        /// <summary>Its hits' damage as a percentage of the base enemy's.</summary>
        public int DamagePercent { get; set; } = 150;

        /// <summary>Its size as a percentage of the base enemy's: drawn this much bigger, and this much taller to jump over.</summary>
        public int SizePercent { get; set; } = 140;

        /// <summary>XP every player gains on top of the base enemy's when it is defeated.</summary>
        public int BonusXp { get; set; } = 50;

        /// <summary>On defeat, every player present draws one of these, as from a gate's clear pool. Empty for none.</summary>
        public List<LootDefinition> Loot { get; } = new List<LootDefinition>();

        /// <summary>Its aura's colour (placeholder look).</summary>
        public float AuraR { get; set; } = 1f;
        public float AuraG { get; set; } = 0.78f;
        public float AuraB { get; set; } = 0.2f;

        private EnemyDefinition _enemy;

        /// <summary>
        /// The enemy it fights as: the base enemy's behaviour and race with this elite's name, health, damage, size and
        /// XP. Made once, so every spawn of this elite shares one definition (snapshots write it once).
        /// </summary>
        public EnemyDefinition Enemy => _enemy ??= Build();

        private EnemyDefinition Build()
        {
            var b = BasedOn ?? throw new System.InvalidOperationException($"Elite '{Id}' is based on no enemy.");
            return new EnemyDefinition
            {
                Name = Name,
                MaxHealth = System.Math.Max(1, PartyScalingDefinition.Scale(b.MaxHealth, HealthPercent)),
                MoveSpeed = b.MoveSpeed,
                StopDistance = b.StopDistance,
                AttackDamage = PartyScalingDefinition.Scale(b.AttackDamage, DamagePercent),
                AttackRange = b.AttackRange,
                AttackWindupSeconds = b.AttackWindupSeconds,
                AttackCooldownSeconds = b.AttackCooldownSeconds,
                XpReward = b.XpReward + BonusXp,
                Height = b.Height * SizePercent / 100f,
                Race = b.Race,
                Ranged = b.Ranged,
                Skirmisher = b.Skirmisher,
                Guard = b.Guard,
                Support = b.Support,
                Elite = this,
            };
        }
    }
}
