using System.Linq;
using HunterSystem.Netcode;
using NUnit.Framework;

namespace HunterSystem.Tests
{
    /// <summary>Ticket 52: the bot teammates as the player's friends: names, personalities, and the seats story lines name.</summary>
    public class FriendCastTest
    {
        [Test]
        public void EveryTeammateNameBelongsToOneClassAndHasAPersonality()
        {
            foreach (var classId in FriendCast.ClassIds)
            {
                Assert.That(CompanionParty.NamesFor(classId), Is.Not.Empty, classId);
                foreach (var name in CompanionParty.NamesFor(classId))
                {
                    Assert.That(FriendCast.ClassOf(name), Is.EqualTo(classId), name);
                    Assert.That(FriendCast.PersonalityOf(name), Is.Not.Null.And.Not.Empty, $"{name} has a personality");
                }
            }
            var every = FriendCast.ClassIds.SelectMany(CompanionParty.NamesFor).ToList();
            Assert.That(every, Is.Unique, "no two friends share a name");
            Assert.That(FriendCast.Personalities.Keys, Is.EquivalentTo(every), "no personality for someone who is not a friend");
        }

        [Test]
        public void ThePlayersOwnHunterIsNobodysFriend()
        {
            Assert.That(FriendCast.ClassOf("Hunter"), Is.Null);
            Assert.That(FriendCast.ClassOf(null), Is.Null);
        }

        [Test]
        public void ASeatIsFilledByTheFriendOfThatClassWhoIsInTheParty()
        {
            var party = new[] { "Hunter", "Vex", "Orin" };
            Assert.That(FriendCast.Resolve(FriendCast.Seat("rogue"), party, out var out1), Is.EqualTo("Vex"));
            Assert.That(out1, Is.False);
            Assert.That(FriendCast.Resolve(FriendCast.Seat("wizard"), party, out _), Is.EqualTo("Orin"));
            // the class's other name fills the seat too (a second rogue-class teammate)
            Assert.That(FriendCast.Resolve(FriendCast.Seat("rogue"), new[] { "Shade" }, out _), Is.EqualTo("Shade"));
        }

        [Test]
        public void ALineForAFriendWhoIsNotInThePartyIsLeftOut()
        {
            Assert.That(FriendCast.Resolve(FriendCast.Seat("cleric"), new[] { "Hunter", "Vex" }, out var leaveOut), Is.Null);
            Assert.That(leaveOut, Is.True);
            Assert.That(FriendCast.Resolve(FriendCast.Seat("cleric"), new string[0], out leaveOut), Is.Null);
            Assert.That(leaveOut, Is.True);
        }

        [Test]
        public void OrdinarySpeakersAreNeverLeftOut()
        {
            foreach (var speaker in new[] { "", null, "System", "[Guild NPC]", "Garrick" })
            {
                Assert.That(FriendCast.Resolve(speaker, new string[0], out var leaveOut), Is.EqualTo(speaker));
                Assert.That(leaveOut, Is.False, speaker);
            }
            Assert.That(FriendCast.IsSeat("{friend:warrior}", out var classId), Is.True);
            Assert.That(classId, Is.EqualTo("warrior"));
            Assert.That(FriendCast.IsSeat("friend", out _), Is.False);
        }
    }
}
