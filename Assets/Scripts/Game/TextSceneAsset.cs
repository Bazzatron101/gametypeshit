using System;
using System.Collections.Generic;
using HunterSystem.Simulation;
using UnityEngine;

namespace HunterSystem.Game
{
    /// <summary>
    /// A text-only story scene (ticket 20): who speaks and what they say, line by line, and what
    /// makes it play. It is played in-engine as text, with no cutscene or animation (spec: "Story
    /// is told through text-only in-engine scenes"). The words are the developer's to write.
    /// </summary>
    [CreateAssetMenu(menuName = "Hunter System/Text Scene", fileName = "NewScene")]
    public sealed class TextSceneAsset : ScriptableObject
    {
        /// <summary>Text that still holds this marker has not been written yet.</summary>
        public const string Unwritten = "write me";

        [Serializable]
        public struct Line
        {
            [Tooltip("Who speaks: an NPC's name, \"System\", or empty for narration")] public string speaker;
            [TextArea(2, 6)] public string text;
            [Tooltip("A side quest's id: the line is heard only once this world has done it (ticket 162)")] public string ifQuestDone;
            [Tooltip("A side quest's id: the line is heard only while this world has not done it (ticket 162)")] public string ifQuestNotDone;
        }

        [SerializeField, Tooltip("Stable id: the host's world remembers by it that the scene has played. Never change it once players have it.")] private string id = "new-scene";
        [SerializeField] private StoryTrigger trigger = StoryTrigger.FirstHubArrival;
        [SerializeField, Tooltip("For a gate-clear trigger: which gate")] private GateDefinitionAsset gate;
        [SerializeField, Tooltip("For a rank-promotion trigger: which rank (\"D\", \"C\", ...), as in the progression's ranks")] private string rank = "";
        [SerializeField] private Line[] lines = new Line[0];

        public string Id => id;
        public StoryTrigger Trigger => trigger;
        public GateDefinitionAsset Gate => gate;
        public string Rank => rank;
        public IReadOnlyList<Line> Lines => lines;

        public StorySceneDefinition ToDefinition() => new StorySceneDefinition
        {
            Id = id, Trigger = trigger, GateId = gate != null ? gate.Id : null, RankId = string.IsNullOrEmpty(rank) ? null : rank,
        };

        /// <summary>For editor tooling: adds a line at the end if the scene has no line like it (same quest conditions and speaker).</summary>
        public bool AddLineIfMissing(Line line)
        {
            foreach (var existing in lines) if (existing.ifQuestDone == line.ifQuestDone && existing.ifQuestNotDone == line.ifQuestNotDone && existing.speaker == line.speaker) return false;
            var list = new System.Collections.Generic.List<Line>(lines) { line };
            lines = list.ToArray();
            return true;
        }

        /// <summary>For editor tooling that creates scenes in code.</summary>
        public void Set(string sceneId, StoryTrigger sceneTrigger, Line[] sceneLines, GateDefinitionAsset forGate = null, string forRank = null)
        {
            rank = forRank ?? "";
            id = sceneId;
            trigger = sceneTrigger;
            lines = sceneLines ?? new Line[0];
            gate = forGate;
        }
    }
}
