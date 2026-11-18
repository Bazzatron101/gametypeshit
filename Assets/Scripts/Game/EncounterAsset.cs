using System;
using System.Collections.Generic;
using HunterSystem.Simulation;
using UnityEngine;

namespace HunterSystem.Game
{
    /// <summary>
    /// Who waits in a room and where (ticket 72): a list of enemy spawns and, optionally, a boss. A gate pairs each
    /// room piece with an encounter, so the same room can hold different fights and one fight can go in different
    /// rooms. Places are from the room's centre, so an encounter fits any room big enough to hold them.
    /// </summary>
    [CreateAssetMenu(menuName = "Hunter System/Encounter", fileName = "NewEncounter")]
    public sealed class EncounterAsset : ScriptableObject
    {
        [Serializable]
        public struct Spawn
        {
            public EnemyDefinitionAsset enemy;
            [Tooltip("From the room's centre, in metres. +Z is further into the gate.")] public Vector3 offset;
        }

        [SerializeField, Tooltip("Enemies that appear when the party reaches the room")] private Spawn[] spawns = new Spawn[0];
        [SerializeField, Tooltip("A boss waiting in the room (a gate with a boss is cleared by defeating it)")] private BossDefinitionAsset boss;
        [SerializeField, Tooltip("Where the boss waits, from the room's centre")] private Vector3 bossOffset;

        public IReadOnlyList<Spawn> Spawns => spawns ?? new Spawn[0];
        public BossDefinitionAsset Boss => boss;
        public Vector3 BossOffset => bossOffset;

        /// <summary>Puts this encounter's enemies in <paramref name="room"/>, after any it has already.</summary>
        /// <param name="enemies">
        /// One simulation definition per enemy asset, shared by every room that uses it: snapshots write each distinct
        /// definition once, so sharing keeps them small.
        /// </param>
        public void AddTo(RoomDefinition room, Dictionary<ScriptableObject, EnemyDefinition> enemies)
        {
            foreach (var spawn in Spawns)
            {
                if (spawn.enemy == null) { Debug.LogWarning($"{name}: a spawn with no enemy was skipped.", this); continue; }
                room.Spawns.Add(new RoomSpawn(Shared(enemies, spawn.enemy), new Vec3(spawn.offset.x, 0f, spawn.offset.z)));
            }
            if (boss != null)
            {
                if (!enemies.TryGetValue(boss, out var bossDefinition)) enemies[boss] = bossDefinition = boss.ToDefinition(enemies);
                room.Spawns.Add(new RoomSpawn(bossDefinition, new Vec3(bossOffset.x, 0f, bossOffset.z)));
            }
        }

        /// <summary>
        /// Each spawn (and the boss) that would stand outside a room of this size, described for a warning. Empty when
        /// the encounter fits.
        /// </summary>
        public IEnumerable<string> PlacesOutside(float width, float length)
        {
            bool Outside(Vector3 at) => Mathf.Abs(at.x) > width / 2f || Mathf.Abs(at.z) > length / 2f;
            for (var i = 0; i < Spawns.Count; i++)
                if (Outside(Spawns[i].offset))
                    yield return $"spawn {i + 1} ({(Spawns[i].enemy != null ? Spawns[i].enemy.name : "no enemy")}) at ({Spawns[i].offset.x:0.#}, {Spawns[i].offset.z:0.#})";
            if (boss != null && Outside(bossOffset)) yield return $"the boss ({boss.name}) at ({bossOffset.x:0.#}, {bossOffset.z:0.#})";
        }

        /// <summary>The one simulation definition for an enemy asset, made on first use.</summary>
        internal static EnemyDefinition Shared(Dictionary<ScriptableObject, EnemyDefinition> enemies, EnemyDefinitionAsset asset)
        {
            if (!enemies.TryGetValue(asset, out var definition)) enemies[asset] = definition = asset.ToDefinition();
            return definition;
        }

        /// <summary>For editor tooling that creates encounters in code.</summary>
        public void Set(Spawn[] encounterSpawns, BossDefinitionAsset encounterBoss = null, Vector3 bossAt = default)
        {
            spawns = encounterSpawns ?? new Spawn[0];
            boss = encounterBoss;
            bossOffset = bossAt;
        }
    }
}
