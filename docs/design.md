# Design

## Requirements (user, 2026-12-24)

- A new type of war queen that produces militors instead of war urchins.
- The produced militors still behave like urchins, to avoid job issues.
- Vanilla war queen textures until the user makes their own.

## How it works

| Def | Based on | Difference |
|---|---|---|
| `MQ_Mech_MilitorQueen` | `Mech_Warqueen` | `CompProperties_MechCarrier` spawns `MQ_Mech_SwarmMilitor`, 50 steel each instead of 25 |
| `MQ_Mech_SwarmMilitor` | `Mech_Militor` (look, sounds, speed, health, mini-shotgun) | urchin behaviour, see below |
| `MQ_MilitorQueen` (recipe) | `Warqueen` | same cost and research, large mech gestator |

Spawning the vanilla `Mech_Militor` would give mechs that need an overseer, bandwidth and recharging. What makes an urchin
an urchin is all in its def, so the swarm militor takes over exactly that:

- `thinkTreeConstant` = `WarUrchinConstant`: fights, trashes and wanders by itself.
- `comps Inherit="False"`: no `CompOverseerSubject` (bandwidth, control, going feral) and no `CompMechRepairable`.
- `CompProperties_MechPowerCell`, 15000 ticks (6 hours): dies when it is empty, never recharges.
- `forceNoDeathNotification`, and not allowed in mech clusters.

The queen's corpse is patched into `ResurrectUltraheavyMech`. Swarm militors can't be resurrected in the gestator, like urchins.

## Placeholder textures

- Queen: `Things/Pawn/Mechanoid/Warqueen` and `WarqueenAncient`, mask `AllegianceOverlays/MechWarqueen`.
- Swarm militor: the vanilla militor textures.
- To replace them: own 192x192 PNGs (`_south`, `_east`, `_north`) under an `MQ_` path, then change `texPath`/`maskPath`.
- [AV] Work Queen (workshop 3344087854) ships edited copies of the vanilla art. Don't copy those files.
- The release button always shows vanilla's urchin icon: `CompMechCarrier` hardcodes `UI/Gizmos/ReleaseWarUrchins`.

## Decisions (user, 2026-12-24)

- 50 steel per militor (600 stored = 12 militors), 3 per release.
- Label "swarm militor", to tell them from normal militors.
- The queen sometimes appears as a boss mech and drops a powerfocus chip.

## Boss

- Raids: same mechanoid raid group and weight as the war queen. `BossDef` `MQ_MilitorQueen` keeps it out until year 4, or
  until one was defeated.
- Summoned war queen threat (mechband antenna): waves 3 and 6 (counted from 0) have one war queen and one militor queen
  instead of two war queens. There is no caller of its own.
- The chip comes from `killedLeavingsPlayerHostile`, so only enemy queens drop it.

## Planned: three summon types

Not implemented. Idea (user, 2026-12-24): the queen can release a melee mech, a militor or a long-range mech, and an AI
queen prefers the type that fits the distance to the enemy: melee when close, militors in between, long range when far.

Findings (1.7 code):

- Needs a C# assembly and Harmony, so the mod is no longer XML only. `CompMechCarrier` has a single `spawnPawnKind`, and
  the AI only uses the first carrier comp it finds.
- `JobGiver_AIReleaseMechs` only runs while the queen has an `enemyTarget`, so the distance is known at release.

Proposed approach:

- Subclass of `CompMechCarrier` with a list of summons in XML: pawn kind, cost, count, preferred range. Vanilla's AI finds
  subclasses, so the think tree stays unchanged.
- Harmony prefix on `TrySpawnPawns` (not virtual) picks the type. Each queen needs her own copy of the comp properties,
  because the def's are shared between all queens.
- Weighted random by distance to the closest threat, not hard cutoffs. Starting values:

| Distance (cells) | Melee | Militor | Long range |
|---|---|---|---|
| under 12 | 70% | 25% | 5% |
| 12 to 30 | 15% | 70% | 15% |
| over 30 | 5% | 25% | 70% |

Risks:

- Raid queens usually acquire targets up to 65 cells away and release at once, so the first waves would be mostly long
  range. 600 steel is only 4 waves of 3 x 50: keep a steel reserve for melee, or change cooldown or costs.
- Long-range mechs with urchin behaviour may not keep their distance; test it.

Tests: AI queen with an enemy in each range band; own selection survives saving and loading.

## Open questions

- `About/Preview.png` is missing (needed for the workshop).
- Summon types: which mechs are the melee and long-range ones based on?
- Summon types: do player queens choose manually (selector next to the release button, saved) or automatically like the AI?
