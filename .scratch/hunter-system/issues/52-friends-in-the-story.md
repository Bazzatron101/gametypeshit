# 52: The player's friends as story characters

**What to build:** The bot teammates (ticket 33) become the player's friends in the story: named characters who set out with the player at the start (ticket 20's arrival scene), take part in the story, and talk with the player. Over the story, their conversations reveal the main character's past and what they are looking for while adventuring: the missing older sibling (ticket 16).

**Blocked by:** 33: Bot teammates (done), 20: Mission board and text scenes

**Status:** ready-for-human (write the words: the five friends' scenes and their run lines are all "write me" markers; see ContentValidationTest.ListTheWritingStillToDo)

- [x] Each friend has a name and a personality the writing can lean on
- [x] Friends can speak in text scenes (as a speaker, like the guild NPC)
- [x] Conversations between the player and their friends reveal the main character's past and the search for the sibling, spread across the story rather than told all at once
- [x] The friends show their names in the world (ticket 33 notes that the world view shows no names)
- [x] Works in co-op: the story still makes sense when real friends play alongside, or instead of, the bots

## Notes

From the developer (2026-11-16, ticket 20): "you start your adventure with your friends(bots) who will play part in the story ... some dialog between you and your friends will show the past of the main character and what they are looking for whilst adventuring".

**To settle in triage:**
- **How many friends are story characters?** Ticket 33 has five bots (one per class plus one extra). Are all five named characters, or only some?
- **When bots are turned off or replaced by real players** (the co-op toggle, or guests joining a full session), do the friends still appear in scenes? The spec wants a fixed cast that "works for any number of players" (story 61). One option: the friends always speak in scenes even when they are not fighting with you.
- **Whose past?** In co-op every player has their own character, but the story is the host's world (ADR 0009). Is the main character the host's character, or is the past shared by everyone?
- **Where the dialog happens:** only in text scenes in the hub, or also short lines during runs (for example on entering or clearing a gate)?
- **Do friends' class and role stay tied to their bot**, so a friend who is the tank in the story is also the tank in fights?
- **Words:** written by the developer; blank "write me" markers until then (ADR 0009).

## Comments

**2026-11-17 (developer, recorded by agent):** Decided in triage:
- **All five bot friends are named story characters,** each with a personality.
- **The past is the host's character's.** The story follows the host's character and their missing older sibling; guests come along (ADR 0009).
- **Friends talk in the hub, during runs and during story events:** text scenes in the hub, short lines in runs (for example on entering or clearing a gate), and lines in story events.
- **Each friend's role is fixed to their bot's class:** the friend who is the tank in the story is the tank in fights.
- **A friend appears in scenes only when their bot is in the party.** With bots turned off, or replaced by real players, that friend is not in the scene, so every scene must still read well with any of them missing.
- **Words:** blank "write me" markers for the developer (ADR 0009).

**2026-12-04 (developer, recorded by agent):** Ready for an agent: every question under Notes was settled on 2026-11-17. With hunters human again (ticket 155), the friends are human too.

**2026-12-04 (agent):** Built.

- `FriendCast` (`Netcode/Companions/`): every teammate name belongs to one class and has a personality note (16 of them, for whoever writes). A scene line names a friend by seat, `{friend:warrior}`, not by person, so it reads the same whichever of the class's two names the teammate has. The role stays tied to the class, as decided.
- `TextScenePlayer` fills each seat with the friend of that class who is in the party (read from the player names in the world, so guests see the same cast as the host) and leaves the line out when there is none. A scene made of friends' talk with none of them present does not play at all.
- Five scenes, all blank markers: `friends-set-out` (first hub arrival) and `friends-d`, `-c`, `-b`, `-a` (on each promotion), so the past and the search for the sibling come out a little at a time. Each has a line per class seat and a `[Hunter]` reply.
- `FriendLinesAsset` and `FriendBarks`: a friend of the party says a short line across the top of the screen for 5 seconds on entering a gate's first room and on clearing the gate, one per class and moment, blank markers. They take turns.
- Names in the world already came from ticket 28 (`Nameplates`); that box needed nothing new.
- Tests: `FriendCastTest`, a content check on seats and run lines, and a PlayMode test that all five friends speak in `friends-set-out` with the bots on.

Decided without asking: the two-names-per-class pool both count as that class's friend; a scene's seats are all eight classes (at most five speak); a scene skipped for having no friends present still counts as played.
Not checked: how the top-of-screen line looks in a real run (try entering a gate with the bots on). The wording of every scene.
- Both suites pass (EditMode 1333 passed, PlayMode 59 passed, 1 ignored each, as before).
