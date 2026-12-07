using System;
using System.Linq;
using HunterSystem.Simulation;
using UnityEngine;

namespace HunterSystem.Game
{
    /// <summary>
    /// Authoring asset for one wild animal of Sicily (ticket 171): where it lives, how it grazes and runs, and what a hunted one drops. The
    /// simulation only sees the plain <see cref="AnimalDefinition"/>. Adding a species is a new asset on the content's list: no code.
    /// </summary>
    [CreateAssetMenu(menuName = "Hunter System/Animal Definition", fileName = "NewAnimal")]
    public sealed class AnimalDefinitionAsset : ScriptableObject
    {
        [Serializable]
        public sealed class Drop
        {
            [Tooltip("A material (a cooking ingredient)")] public MaterialDefinitionAsset material;
            [Range(0, 100)] public int chancePercent = 100;
            [Min(0)] public int min = 1;
            [Min(0)] public int max = 1;
        }

        [SerializeField, Tooltip("Stable, unique id. Snapshots name it; never change it.")] private string id = "";
        [SerializeField] private string displayName = "";
        [SerializeField, Tooltip("The land it lives on: pasture, woods, fields, hills, coast")] private string[] habitats = new string[0];
        [SerializeField, Min(1)] private int herdMin = 2;
        [SerializeField, Min(1)] private int herdMax = 4;
        [SerializeField, Min(1)] private int maxHealth = 20;
        [SerializeField, Min(0f), Tooltip("Grazing walk, metres per second")] private float moveSpeed = 1.2f;
        [SerializeField, Min(0f), Tooltip("Its run when it flees, metres per second")] private float fleeSpeed = 6f;
        [SerializeField, Min(0f), Tooltip("A hunter this close makes it run")] private float fleeDistance = 12f;
        [SerializeField, Min(0f), Tooltip("It runs until no hunter is this close")] private float calmDistance = 22f;
        [SerializeField, Min(0)] private int xpReward = 2;
        [SerializeField, Min(0.1f)] private float height = 1f;
        [SerializeField, Tooltip("A bird: drawn in the air")] private bool flies;
        [SerializeField, Tooltip("What a hunted one leaves its hunter")] private Drop[] drops = new Drop[0];
        [SerializeField, Tooltip("Its placeholder look's colour")] private Color colour = new Color(0.6f, 0.55f, 0.5f);

        public string Id => id;
        public string DisplayName => displayName;
        public Color Colour => colour;
        public System.Collections.Generic.IReadOnlyList<string> Habitats => habitats;
        public System.Collections.Generic.IReadOnlyList<Drop> Drops => drops;

        public AnimalDefinition ToDefinition()
        {
            var animal = new AnimalDefinition
            {
                Id = id, Name = displayName, HerdMin = herdMin, HerdMax = Mathf.Max(herdMin, herdMax), MaxHealth = maxHealth, MoveSpeed = moveSpeed,
                FleeSpeed = fleeSpeed, FleeDistance = fleeDistance, CalmDistance = Mathf.Max(fleeDistance, calmDistance), XpReward = xpReward, Height = height, Flies = flies,
            };
            animal.Habitats.AddRange((habitats ?? new string[0]).Where(h => !string.IsNullOrEmpty(h)));
            foreach (var drop in drops ?? new Drop[0])
                if (drop?.material != null)
                    animal.Drops.Add(new AnimalDrop { MaterialId = drop.material.Id, ChancePercent = drop.chancePercent, Min = drop.min, Max = Mathf.Max(drop.min, drop.max) });
            return animal;
        }

        /// <summary>For editor tooling that creates animals in code.</summary>
        public void Set(string animalId, string name, string[] lives, int herdLow, int herdHigh, int health, float walk, float run, float flee, float calm,
            int xp, float tall, bool bird, Color look, Drop[] leaves)
        {
            id = animalId;
            displayName = name;
            habitats = lives;
            herdMin = herdLow;
            herdMax = herdHigh;
            maxHealth = health;
            moveSpeed = walk;
            fleeSpeed = run;
            fleeDistance = flee;
            calmDistance = calm;
            xpReward = xp;
            height = tall;
            flies = bird;
            colour = look;
            drops = leaves ?? new Drop[0];
        }
    }
}
