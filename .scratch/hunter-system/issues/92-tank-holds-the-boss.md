# 92: The tank holds the boss whatever the party's level

**What to build:** Make the companion tank (Warrior) hold the Goblin Warlord reliably. Ticket 64 found that one more 35-XP enemy in the Goblin Warren's Great Hall dropped `CompanionTest.TeammatesPlayTheirRoles` (the tank must be the teammate nearest the boss for over half the boss fight). Over seeds 0 to 7 the tank held the boss in only 1 of 8 runs, against 5 of 8 without the extra enemy. So the Goblin Archer was left out of the Warren until this was fixed.

**Blocked by:** none

**Status:** done (play-test moved to ticket 164)

- [x] Find why a little extra XP before the boss changes who holds it
- [x] Fix the companion's behaviour so the tank holds the boss for over half the fight on most seeds, with or without the extra XP
- [x] `CompanionTest` and the full EditMode suite pass

## Comments

**2026-11-17 (agent):** Found and fixed.

**Finding.** The extra XP was not really the cause. The tank only held the boss about half the time to begin with, so small changes tipped the test either way.
- The extra enemy takes the whole party from level 4 to level 5 before the boss. That shifts the fight a little, and the result moves with it.
- Giving 35 XP at the start of the gate, with no extra enemy, did not reproduce the drop: 4/8 without it, 5/8 with it. The level-5 step only mattered because the tank was so close to the line.
- In both cases the tank averaged more than 4 m from the boss, though it aims to stand 0.8 m away.

Breaking down every boss-fight tick (an Elite party led by an archer, seeds 0 to 7) showed where the tank lost the boss:
1. **The opening charge.** This cost about 80 of roughly 430 ticks in every run. The Warlord wakes about 19 m away and charges whoever is nearest. The tank trailed its formation spot (2.5 m in front of the leader), because it only sprinted when 6 m or more out of place. So the leader was nearest and took the 1-second windup and the charge.
2. **Getting back after a dodge.** This cost 25 to 50 ticks. The tank dodged slams and sweeps *away* from the boss (3 m), then walked back, because it only sprinted from 6 m out.
3. **Being out-closed.** In the worst seeds this cost up to 80 ticks. The tank stopped at 0.8 m. The Rogue and Monk flank 1.2 m behind the boss (within 0.4 m), and the leader bot swings from 1.5 m. So someone else was often as close as the tank, or closer.

**Fix** (`CompanionBrain`; all of it is for a seasoned tank, proficiency 0.5 or more, except the flank distance):
- Out of a fight it **sprints to its place in front** whenever it is more than 2 m from it, so it is the first one a waking boss sees.
- Against a boss it **stands 0.4 m away** (`TankBossReach`), and **sprints back** whenever it is more than a step out of reach.
- It **dodges a slam or a sweep through the boss** (`Through`), not away from it, so it comes out beside the boss. It still dodges sideways out of a charge's lane.
- A seasoned Skirmisher **flanks from 1.8 m behind** (`FlankDistance`, was 1.2 m). That is still inside its swing, and outside the tank's spot.
  - Ticket 66's guarded-enemy flank uses the same spot.

**Result.** These are the share of the boss fight with the tank nearest the boss, over seeds 0 to 7 of `PlayFirstGate("archer", Elites)`, using a temporary probe test (not kept):

| Party arrives with | Before | After |
|---|---|---|
| no extra XP (level 4) | 4/8 seeds over half, ~47% on average | 8/8, 70–91%, ~80% |
| +35 XP granted at the start | 5/8, ~55% | 8/8, 70–83% |
| a Goblin Archer added to the Great Hall (level 5) | 1/8, ~40% (ticket 64's numbers) | 8/8, 62–78% |
| Goblin Archer in the Great Hall, plus 35 XP | – | 8/8, 54–79% |

The Goblin Archer can now go back into the Goblin Warren as far as the tank is concerned.

**2026-12-04 (developer, recorded by agent):** Closed: the code is built and tested; the play-test moved to ticket 164.
