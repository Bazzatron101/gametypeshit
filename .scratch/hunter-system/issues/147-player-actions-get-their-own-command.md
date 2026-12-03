# 147: Player actions get their own command, not a line of text in `SellItemId`

**What to build:** Replace the text channel that carries most town and camp actions with a proper typed action on `PlayerCommand`. Nothing a player sees changes. Found in a code review on 2026-11-26.

Today `PlayerCommand.SellItemId` (a string) carries about 18 different actions. `SimulationWorld.Step` (`SimulationWorld.cs:352`) tries them one after another until one accepts the text:

`TryCampVote` (`camp:`), `TryDrink`, `TryBuy` (`buy:`), `TryRepair` (`repair:`), `TryMine`, `TryGather`, `TryStorageCommand` (`store:`, `take:`, `store-all:`, `take-all:`), `TryScrollCommand` (`learn:`), `TryFuseCommand` (`fuse:`), `TryCookCommand` (`cook:`), `TryMealVote` (`meal:`), `TryCraftCommand` (`craft:`, `smith:`), `TryReadPage` (`readpage:`), `TryOpenChest` (`open:`), then `TrySell` with whatever is left.

Why it needs reworking:
- **The order decides the meaning.** Drink, mine, gather and sell take a bare id with no prefix, so an id that two of them accept goes to whichever comes first in that line. A new content id can quietly change what a button does.
- **It hides the rule in `working-a-ticket.md`** ("a field on `PlayerCommand`, its bits in `Wire.cs`"): each feature since ticket 119 added a prefix instead, so the command's shape no longer says what a player can do, and the host's input check (ADR 0004, "untrusted input") cannot check it.
- **Only one action fits in a tick**, and the text goes over the wire as a string every time.
- `PlayerCommand`'s constructor takes 22 positional arguments, repeated in each `With...` method (`PlayerCommand.cs:17-29`), so every new field touches all of them.

**Read first:** ADR 0004 (commands, untrusted input). `docs/agents/working-a-ticket.md`.

**Blocked by:** none

**Status:** done (play-test moved to ticket 169)

- [x] `PlayerCommand` carries one typed action (a kind plus its arguments, for example kind `Craft` with recipe id and forge score) in place of `SellItemId`; selling is one kind among the others
- [x] `Step` sends each kind straight to its handler: no chain of tries, no prefix parsing in the simulation
- [x] `Wire.cs` writes the kind as a byte and its arguments as fields; the host refuses an unknown kind and counts it as an unreadable message, as today
- [x] Every screen and bot that sends one of these actions (`ShopPanel`, `StoragePanel`, `CraftingPanel`, `CookingPanel`, `ScribePanel`, `CampPanel`, the potion key, mining and gathering, chests, recipe pages, companions) uses the new action
- [ ] `PlayerCommand` is built without the 22-argument constructor (for example a builder or `with` on a record struct), so adding a field touches one place
- [x] A test shows an id that is both a drinkable and a sellable item is no longer ambiguous
- [x] The existing tests for each action pass unchanged in what they assert (only how they build the command changes); `NetSessionTest` covers the new wire format
- [x] `working-a-ticket.md`'s "Let a player do something" row says how to add a new action kind

## Where to work

- `Assets/Scripts/Simulation/PlayerCommand.cs`, `SimulationWorld.cs` (`Step`), the `Try...Command` handlers in `Camping.cs`, `Crafting.cs`, `Cooking.cs`, `SimulationWorld.Camp.cs`, `SimulationWorld.Meals.cs` and their neighbours
- `Assets/Scripts/Netcode/Wire.cs`
- Senders: `grep -rn "SellItemId" Assets/Scripts`

## Notes

- Old saves are not affected: commands are never saved.
- Hosts and guests must run the same build already, so the wire change needs no version handshake beyond what exists.
- Worth doing before more town actions are added (forge, recipes, hub storage all landed this way in the last week).

## Comments

**2026-11-26** (Claude)

*Built.* `PlayerCommand.Action` (a `PlayerAction`: `Kind` plus `Id`, `Id2`, `Id3`, `Number`, `Number2`) replaces `SellItemId`. The kinds are in `Simulation/PlayerAction.cs` with a maker each (`PlayerAction.Craft(recipe, score)`, `PlayerAction.GiveScroll(to, scroll)`...), numbered for the wire. `SimulationWorld.Actions.cs` sends each kind to its rule; the rules (`TryBuy`, `TryCraftCommand`...) keep their names but take typed arguments, and no rule reads text any more. `Wire.cs` writes the kind as a byte, then which names follow, the names and both numbers; a kind past `PlayerAction.LastKind` is a `FormatException`, which the host already counts in `MalformedMessages` and drops. Every screen sends through `SimulationRunner.RequestAction` (`RequestSale`, `RequestReadScroll` and `RequestGiveScroll` are gone, and so are `SmithCommand`, `FuseCommand`, `OpenChestCommand`, `ReadScrollCommand`, `GiveScrollCommand`). No bot or companion sent any of these, so none changed.

*Decided.*
- **A kind the ticket did not list:** `SellAll`. The shop's "Sell all" button sent `all:wood` through the same channel.
- **Meal votes:** a null meal id means "skip" (it was the text `meal:skip`).
- **Repairs:** -1 means every kit (it was `repair:all`). Any other negative number now repairs nothing.
- **Ambiguity:** the drink, mine and gather actions took a bare word, so a sale of an item called `drink` went to the potion rule first. `PlayerActionTest.SellingAnItemCalledDrinkSellsItAndDrinkingDrinks` shows that is gone. (The ticket said "an id that is both a drinkable and a sellable item"; drinking takes no id, so the test uses an item named like the action.)
- **The `With...` methods** now copy the command and change one property (`PlayerCommand` is a struct with private setters instead of a readonly struct with readonly fields), so they no longer repeat every argument. I added `WithAction`.

*Not done, and why.*
- **Box 5 stays open:** I kept the constructor. All its arguments are named and optional, and every caller (hundreds, across the game and the tests) names what it sets, so it is not the positional list the ticket describes; the `With...` methods were. Adding a field now means the property, one constructor parameter and one line in it. If you want a builder anyway, say so.

*Tests.* New: `PlayerActionTest` (the drink ambiguity, every kind round-trips through `Wire`, an unknown kind throws, the `With...` methods keep everything else), `NetSessionTest.ACommandWithAnActionTheHostDoesNotKnowIsDroppedAndCounted`. Changed only in how they build the command: the tests for camping, camp supplies, cooking, crafting, fatigue, fusion, gate floors, gathering, ingredients, loot, materials, meal buffs, mining, potions, recipe pages, room features, scrolls and storage. One assertion changed form: `LootTest.ASaleCommandIsTheSameAfterTheWire` compares `Action` where it compared `SellItemId`. EditMode: 1308 of 1316 pass, 1 skipped. Six fail, none in this ticket's code: the five continent road and trade tests that the uncommitted Sicily road work changes (see ticket 148's comment), and `GuildTownTest.TheBakedGuildTownIsWalled...` timing out at 3 minutes while it read the baked map (it passed at ticket 148 and steps no commands). Rerun alone, `GuildTownTest` passes (6 of 6). PlayMode: 55 of 56 pass; the one failure is `ContinentSceneTest.TheRoadReachesTaorminaOnTheEastCoast`, new in the uncommitted road work.

**2026-12-04 (developer, recorded by agent):** Closed: the code is built and tested; the play-test moved to ticket 169. Box 5 is dropped: the constructor's arguments are all named and optional, and the `With...` methods no longer repeat them (see the comment above).
