using System.Collections.Generic;
using System.Linq;

namespace HunterSystem.Netcode
{
    /// <summary>
    /// The player's friends (ticket 52): the five bot teammates as named story characters. Each teammate's name
    /// (see <see cref="CompanionParty"/>) belongs to one class and has a personality the writing leans on, and a
    /// friend's role is fixed by that class. A story line names a seat by class ("{friend:warrior}"), not a person,
    /// so it reads the same whichever name the class's teammate has; the seat is filled only by a friend who is in the
    /// party right now, and a line for an empty seat is left out (the 2026-11-17 decision). Everything here is read
    /// from the names the world already carries, so a guest sees the same cast as the host.
    /// </summary>
    public static class FriendCast
    {
        private const string SeatPrefix = "{friend:";

        /// <summary>What each friend is like, in a line: notes for whoever writes the scenes, not text the game shows.</summary>
        public static readonly IReadOnlyDictionary<string, string> Personalities = new Dictionary<string, string>
        {
            { "Garrick", "Steady and loyal; the one who stands in front and never complains. Jokes dryly, worries quietly." },
            { "Brannoc", "Loud, warm, always hungry; hides how much he needs the group to stay together." },
            { "Vex", "Sharp-tongued and quick; trusts nobody at first, and notices everything." },
            { "Shade", "Quiet and watchful; speaks rarely and means it." },
            { "Wren", "Cheerful and curious; asks the questions the others are too proud to ask." },
            { "Kestrel", "Calm and exact; keeps count of everything, including old debts." },
            { "Orin", "Bookish and excitable; explains too much, and is usually right." },
            { "Ilsa", "Proud and impatient; hates being wrong, and hates being protected more." },
            { "Tamsin", "Gentle, disciplined, and sure of her own mind; the first to forgive." },
            { "Joss", "Restless and funny; fights as he talks, all at once." },
            { "Maren", "Kind but unsentimental; patches everyone up and tells them what they did wrong." },
            { "Aldous", "Older, patient, a little tired; has seen a gate go badly before." },
            { "Morrow", "Dry and unsettling; makes dark jokes to keep the dark away." },
            { "Sable", "Guarded and sarcastic; cares more than they let on." },
            { "Lio", "Young, eager and soft-hearted; talks to the creatures they call." },
            { "Fenna", "Practical and stubborn; looks after her companions like livestock, fondly." },
        };

        /// <summary>The class a friend's name belongs to, or null when the name is nobody's (a player's own hunter, say).</summary>
        public static string ClassOf(string friendName)
        {
            if (string.IsNullOrEmpty(friendName)) return null;
            foreach (var classId in AllClassIds)
                if (CompanionParty.NamesFor(classId).Contains(friendName)) return classId;
            return null;
        }

        /// <summary>The friend's personality notes, or null.</summary>
        public static string PersonalityOf(string friendName) => friendName != null && Personalities.TryGetValue(friendName, out var p) ? p : null;

        /// <summary>The seat a scene line names for <paramref name="classId"/>: "{friend:warrior}".</summary>
        public static string Seat(string classId) => SeatPrefix + classId + "}";

        /// <summary>True when <paramref name="speaker"/> names a friend's seat, and which class's.</summary>
        public static bool IsSeat(string speaker, out string classId)
        {
            classId = null;
            if (speaker == null || !speaker.StartsWith(SeatPrefix) || !speaker.EndsWith("}")) return false;
            classId = speaker.Substring(SeatPrefix.Length, speaker.Length - SeatPrefix.Length - 1);
            return true;
        }

        /// <summary>
        /// Who speaks a line: an ordinary speaker (a name, "System", or none for narration) stays as it is. A friend's seat
        /// becomes the name of the friend of that class who is in the party (<paramref name="namesInParty"/>), or null
        /// when none is, and the line is then left out.
        /// </summary>
        public static string Resolve(string speaker, IEnumerable<string> namesInParty, out bool leaveOut)
        {
            leaveOut = false;
            if (!IsSeat(speaker, out var classId)) return speaker;
            var pool = CompanionParty.NamesFor(classId);
            var present = namesInParty?.FirstOrDefault(n => pool.Contains(n));
            leaveOut = present == null;
            return present;
        }

        private static readonly string[] AllClassIds = { "warrior", "rogue", "archer", "wizard", "monk", "cleric", "warlock", "summoner" };

        /// <summary>The classes a friend can be, in the order the cast is listed.</summary>
        public static IReadOnlyList<string> ClassIds => AllClassIds;
    }
}
