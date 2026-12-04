using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace HunterSystem.Game
{
    /// <summary>When a friend speaks up during a run (ticket 52).</summary>
    public enum FriendMoment : byte
    {
        EnteringGate,
        ClearingGate,
    }

    /// <summary>
    /// The short lines a friend says during a run (ticket 52): on entering a gate and on clearing it. Each is said by
    /// the friend of that class when they are in the party, as a line across the top of the screen, never a full scene.
    /// The words are the developer's: every slot starts as a "write me" marker (ADR 0009).
    /// </summary>
    [CreateAssetMenu(menuName = "Hunter System/Friend Lines", fileName = "FriendLines")]
    public sealed class FriendLinesAsset : ScriptableObject
    {
        [Serializable]
        public struct Entry
        {
            [Tooltip("The class whose friend says it, such as \"warrior\"")] public string classId;
            public FriendMoment moment;
            [TextArea(1, 3)] public string text;
        }

        [SerializeField] private Entry[] entries = new Entry[0];

        public IReadOnlyList<Entry> Entries => entries;

        /// <summary>What the friend of <paramref name="classId"/> says at <paramref name="moment"/>; several entries take turns by <paramref name="turn"/>. Null when there is none.</summary>
        public string LineFor(string classId, FriendMoment moment, int turn)
        {
            var own = entries.Where(e => e.classId == classId && e.moment == moment && !string.IsNullOrEmpty(e.text)).ToList();
            return own.Count == 0 ? null : own[Math.Abs(turn) % own.Count].text;
        }

        /// <summary>For editor tooling.</summary>
        public void Set(Entry[] newEntries) => entries = newEntries ?? new Entry[0];
    }
}
