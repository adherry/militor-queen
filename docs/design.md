# Design

Overview: read this first, then only the file for your topic.

| Topic | File |
|---|---|
| Distance classes, picking and cost of summons, mod settings, release menu, raid points of the light summons, adding a mech, known limits | `docs/design/summons.md` |
| Diabolito: stats, cannon and beam, raid points (with the reference fights) and frequency | `docs/design/diabolito.md` |
| Millipede: nanogun, gestating, raid points | `docs/design/millipede.md` |
| Scorchling: plasma knife, shield, gestating, raid points | `docs/design/scorchling.md` |
| Which of our mechs come in which vanilla raid group, with weights | `docs/design/raid-groups.md` |
| The queen in raids and as a boss: raid points, waves, chip | `docs/design/boss.md` |
| Placeholder textures, button icons, the queen's masks | `docs/design/textures.md` |

## Name

Called "Swarm Queen" / "Schwarmkönigin", packageId `adherry.SwarmQueen` (user, 2026-12-31; before: "Militor Queen",
`adherry.MilitorQueen`), because she releases more than militors. Only names that players see and the packageId changed. Def
names (`MQ_…MilitorQueen`), namespace, DLL and file names keep the old name on purpose: renaming the defs would remove
existing queens from saves.

## Requirements (user, 2026-12-24)

- A new type of war queen that produces militors instead of war urchins.
- The produced militors still behave like urchins, to avoid job issues.
- Vanilla war queen textures until the user makes their own. Own mask, so she is easy to tell from a war queen (2026-12-25).

## How it works

| Def | Based on | Difference |
|---|---|---|
| `MQ_Mech_MilitorQueen` | `Mech_Warqueen` | `CompProperties_DistanceMechCarrier` releases the summons below, 40 steel each by default instead of 25, 1200 stored instead of 600, drawn slightly bigger (3.4 instead of 3) |
| `MQ_Mech_SwarmMilitor` | `Mech_Militor` (look, sounds, speed, health, mini-shotgun) | urchin behaviour, see below |
| `MQ_Mech_SwarmSickle`, `MQ_Mech_SwarmFootman` | `Mech_Sickle`, `Mech_Footman` (More Light Mechs) | same urchin behaviour, only with that mod |
| `MQ_Mech_SwarmPsiloid` | `Mech_Psiloid` (Rimsenal Faction Pack - Spacer) | same urchin behaviour, keeps its shield, only with that mod |
| `MQ_Mech_Diabolito` | own mech, vanilla diabolus textures at militor size | small hellsphere cannon, gestated and controlled like any mech, see `docs/design/diabolito.md` |
| `MQ_Mech_SwarmDiabolito` | `MQ_Mech_Diabolito` | same urchin behaviour, keeps its targeting beam |
| `MQ_Mech_Millipede` | own mech, vanilla centipede gunner textures at militor size | scaled-down gun, gestated and controlled like any mech, see `docs/design/millipede.md` |
| `MQ_Mech_SwarmMillipede` | `MQ_Mech_Millipede` | same urchin behaviour |
| `MQ_Mech_Scorchling` | `Mech_Militor` | plasma knife instead of the mini-shotgun, faster, small shield, gestated and controlled like any mech, see `docs/design/scorchling.md` |
| `MQ_Mech_SwarmScorchling` | `MQ_Mech_Scorchling` | same urchin behaviour |
| `MQ_MilitorQueen` (recipe) | `Warqueen` | 200 steel instead of 600 and the queen comes out empty, otherwise same cost and research, large mech gestator |

Spawning the vanilla `Mech_Militor` would give mechs that need an overseer, bandwidth and recharging. What makes an urchin
an urchin is all in its def. So each swarm mech inherits from its original and takes over exactly that:

- `thinkTreeConstant` = `WarUrchinConstant`: fights, trashes and wanders by itself.
- `comps Inherit="False"`: no `CompOverseerSubject` (bandwidth, control, going feral) and no `CompMechRepairable`.
- A shield (`CompProperties_Shield`) is added back if the original has one (psiloid, scorchling), the same for the targeting beam (diabolito).
- `CompProperties_MechPowerCell`, 15000 ticks (6 hours): dies when it is empty, never recharges.
- `forceNoDeathNotification`, and not allowed in mech clusters.
- `modExtensions Inherit="False"`: other mods use them for player features, e.g. letting militors man mortars.

Everything else (stats, body, tools, sounds, textures, weapon, combat power except for the sickle) comes from the original, including XML
patches by other mods. `ParentName` needs a `Name` attribute, which the originals don't have, so
`1.7/Patches/SwarmMilitorBase.xml`, `Mods/MoreLightMechs/Patches/SwarmBases.xml` and
`Mods/RimsenalSpacer/Patches/PsiloidBase.xml` add `MQ_<Mech>Base` and
`MQ_<Mech>KindBase`. Names must be unique across def types. The original's mod has to load first (`loadAfter`).

The queen's corpse is patched into `ResurrectUltraheavyMech`. Swarm militors can't be resurrected in the gestator, like urchins.

## Decisions (user, 2026-12-24)

- 40 steel per mech by default (a summon can set its own `cost`, user, 2026-12-26), 3 per release. 1200 stored = 10 releases
  of militors or 8 of psiloids (user, 2026-12-31; before: 960).
- Gestating costs 200 steel and the queen comes out empty, so she is affordable (user, 2026-12-31; before: 960 steel, full).
  `Patch_CreateProducts` empties her when the gestator is done. Colonists then fill her up to 1200, unless the player lowers
  the target on her steel bar. Queens that aren't gestated (raids, boss waves, dev mode) start full.
- Label "swarm militor", to tell them from normal militors.
- The queen sometimes appears as a boss mech and drops a powerfocus chip.

## Open questions

- Diabolito health scale (user, 2026-12-31): revisit once it is clear in play how tanky it really is. 2 is more than any vanilla
  light (militor 1) or medium mech has: scyther 1.32, cyclops 0.9, pikeman 0.85, lancer, legionary and tesseron 0.72,
  scorcher 0.7. Even the heavy tunneler has only 1.5. Its armour (40% / 15%) is about the medium standard (40% / 20%). It needs enough to survive the 4
  seconds of charging. Applies to both versions, the swarm one inherits it.
- Balance pass (user, 2027-01-01): collect a few changes first, then do them together.
  - Cost of gestating the swarm queen: double-check it. She takes the same chip as a war queen (1 nano structuring chip), which is the
    limiting ingredient, but is worth 850 points instead of 600. Maybe add 1 or 2 signal chips, not decided.
  - Swarm psiloid: counts 45 points, measured about 77 (again 2027-01-02, with scythers, neanderthals and grenades).
  - Swarm militor: may need another look, it feels like the weakest mech she releases. The test fights agree: about 39 points,
    the lowest of all, and the fewest per steel of the light ones measured (1.0), see Raid points in `docs/design/summons.md`.
  - Steel cost of the swarm footman (40, like the militor).
  - Swarm footman: measured about 71 points, so 75 fits. Open: whether that holds against armoured targets.
