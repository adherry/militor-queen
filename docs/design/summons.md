# Summons by distance

User, 2026-12-25: sickle (melee) and footman (long range) from More Light Mechs (`CupofCoffee.MLM`, workshop 3853282068),
sorted into distance classes so more mechs can be added later. A class without mechs falls back to the others.

- `MilitorQueen.DistanceClassDef` (`1.7/Defs/DistanceClasses.xml`): `chanceByDistance` is a curve over the distance to the
  enemy, relative to the other classes. `chanceWithoutEnemy` counts when there is no enemy.
- A class with a `fixedShare` gets that share of all releases instead, the same at every distance and without an enemy. The
  other classes split the rest. `MQ_Special` (5%, user, 2026-12-31) is for unusual mechs, currently only the swarm diabolito.
  The buttons don't show it on automatic.
- Mod settings (user, 2026-12-31): a checkbox per mech, whether automatic may pick it. Counts for all queens, also enemy ones,
  because they are always on automatic. The menu of a player queen still offers every mech. Stored as the defNames that are
  off (`notAutomatic`), so new mechs are on and mechs of inactive mods keep their setting. The last one can't be turned off;
  if none is left because a mod is missing, all count as on. A class whose mechs are all off works like an empty one.
- The queen's comp lists `summons`, each a `pawnKind` with a `distanceClass`. A release first picks a class, then one of
  its mechs (all equally likely). All mechs of a release are the same kind: 3, or fewer with a `maxCount`.
- Fallback: only classes that have a mech take part, so the others share the chance of an empty class. Since the
  scorchling, every class has one even without other mods.
- The distance is to the closest active, visible threat, including insects that defend their hive. AI queens always use it.
- Hostile queens release as soon as their turret fires, range 44.9 (user, 2027-01-01; think tree `MQ_SwarmQueenConstant`). In
  vanilla the AI needs a target of its own first. It only looks for one every few seconds while walking or smashing a
  building, or at once when hit. The war queen keeps that behaviour.
- `cost` of a summon is optional, the default is the queen's `costPerPawn` (40). Automatic only picks mechs she has enough
  steel for, at least for one of them. With less than 3 times the cost she releases fewer, as in vanilla. The release
  button shows the range on automatic. That range, the menu and the mod settings show the number and cost of a full release, e.g.
  "3x Swarm militors (120 steel)", to compare mechs easily (user, 2027-01-02). The name is singular if only one comes.
- `Patch_CanSpawn` makes the vanilla steel check use the cost of the chosen mech, or the cheapest one on automatic.
- `Patch_TrySpawnPawns` sets the chosen kind, its cost and its `maxCount` for the length of the vanilla call, because the method isn't virtual.
  It also merges the stored steel into one stack first: refills arrive in stacks of 75, and vanilla fails when a stack runs
  out before the last mech of a release.

- Player queens have a menu next to the release button: automatic (default) or one fixed mech (user, 2026-12-25). The choice
  is saved per queen (`chosenKind`) and set for all selected queens. The menu only shows with more than one summon.

| Distance (cells) | Melee | Medium range (militor) | Long range |
|---|---|---|---|
| up to 8 | 70% | 25% | 5% |
| 16 to 26 | 15% | 70% | 15% |
| 34 and more | 5% | 25% | 70% |
| no enemy | 0% | 100% | 0% |

Melee: scorchling, and with their mods sickle and psiloid, 50 steel each (user; sickle since 2027-01-01, before: 40), all equally likely. Militor 40, footman 50 (user, 2027-01-02, before: 40). The special class takes 5%
off the top of every row.

The curves are linear in between.

## Raid points

Measured 2027-01-02 with test fights (`fights.md`; 6 colonists, no ideology), 26 to 205 fights per group size. Count → average colonists downed or killed:

| Mech | Rifles | Swords | Neanderthals | Grenades (3 rifles, 3 grenadiers) |
|---|---|---|---|---|
| Swarm militor, 3 shots | 9 → 1.1, 11 → 2.5, 13 → 4.4, 15 → 5.1 | 4 → 0.2, 5 → 0.3, 6 → 0.9, 7 → 2.6 | 6 → 0.2, 8 → 1.0, 9 → 1.8, 11 → 4.3 | 12 → 0.2, 17 → 1.1, 22 → 1.9, 28 → 3.3 |
| Militor gun, 1 shot (until 2027-01-02) | 18 → 1.5, 20 → 2.4, 22 → 3.5 | 9 → 1.2, 10 → 1.8, 11 → 2.9, 12 → 4.3 | 14 → 1.4, 15 → 2.4, 16 → 2.8, 17 → 3.5 | 25 → 0.1, 32 → 0.7, 40 → 1.5, 48 → 2.8 |
| Swarm footman | 8 → 1.1, 9 → 1.7, 11 → 3.9 (limit 20000 ticks) | 5 → 0.3, 6 → 2.0, 7 → 3.3 | 9 → 0.6, 10 → 1.8, 11 → 3.1, 12 → 4.0 | 7 → 1.4, 9 → 2.3, 11 → 3.2, 13 → 4.7 |
| Swarm psiloid | 6 → 1.8, 7 → 3.1, 8 → 5.2 | 7 → 0.8, 8 → 2.1, 9 → 3.6, 10 → 5.5 | 13 → 1.1, 14 → 2.0, 15 → 2.1, 16 → 4.1 | 3 → 0.9, 4 → 1.6, 5 → 3.2, 7 → 5.4 |
| Swarm sickle | 5 → 0.7, 6 → 2.0, 7 → 3.8 | 7 → 1.4, 8 → 3.2, 9 → 4.9 | 12 → 1.7, 13 → 2.9, 14 → 4.2 | 4 → 1.4, 5 → 2.6, 6 → 3.3 |
| Scyther (150) | 3 → 2.1, 4 → 4.5 | 3 → 1.2, 4 → 3.2 | 6 → 1.4, 7 → 3.5 | 2 → 1.5, 3 → 4.5 |
| Cyclops (110) | 5 → 2.8, 6 → 5.2 | 5 → 1.2, 6 → 3.2 | 9 → 1.5, 10 → 2.6 | 4 → 2.2, 5 → 3.3 |

Converted to points each, by scythers / by cyclopes. The middle is between the averages of both:

| Mech | Steel | `combatPower` | Rifles | Swords | Neanderthals | Grenades | Middle | Per steel |
|---|---|---|---|---|---|---|---|---|
| Swarm militor, 3 shots | 40 | 65 (militor 45) | 44 / 46 | 77 / 89 | 104 / 112 | 15 / 19 | 63 | 1.6 |
| Militor gun, 1 shot | 40 | 45 | 23 / 26 | 52 / 60 | 63 / 70 | 8 / 10 | 39 | 1.0 |
| Swarm footman | 50 (before: 40) | 75 | 50 / 54 | 84 / 98 | 92 / 102 | 38 / 49 | 71 | 1.4 |
| Swarm psiloid | 50 | 75 (original 45) | 75 / 82 | 65 / 75 | 67 / 73 | 76 / 104 | 77 | 1.5 |
| Swarm sickle | 50 | 80 (original 45) | 78 / 85 | 70 / 81 | 77 / 85 | 74 / 93 | 80 | 1.6 |
| Scorchling (`scorchling.md`) | 50 | 75 | 77 / 83 | 65 / 75 | 64 / 70 | 68 / 90 | 74 | 1.5 |
| Millipede (`millipede.md`) | 60 | 100 | 107 / 116 | 76 / 88 | 83 / 89 | 83 / 113 | 94 | 1.6 |
| Diabolito (`diabolito.md`) | 120 | 180 | 206 / 212 | 168 / 194 | 126 / 137 | 147 / 200 | 174 | 1.5 |

- For its points the scyther is stronger than the cyclops in all four setups. The cyclops alone as reference rated melee mechs a bit high.
- Ranged light mechs are strong against melee rushes and weak against rifles, and grenades wipe out massed militors. Without the grenades the militor would be worth about 79.
- Grenades don't help against melee mechs.

### Decisions

- Every summon gives 1.4 to 1.6 measured points per steel (user, 2027-01-02).
- The swarm militor's gun fires 3 shots like the chain shotgun, everything else is the mini-shotgun's (user, 2027-01-02). Making it
  cheaper instead (30 steel) would have come too close to the urchin (25), which mainly distracts. The normal militor keeps its gun.
- The swarm psiloid counts 75 (user, 2027-01-02). The original psiloid keeps its author's value.
- The swarm sickle was raised (user, 2027-01-01: 85; 80 since 2027-01-02, the middle of the scyther and cyclops averages). The original sickle keeps its author's value.
- All melee mechs cost 50 steel, so they give about the same measured points per steel (user, 2027-01-01): scorchling 1.5, sickle 1.6 (both measured again 2027-01-02),
  psiloid 1.5.
- The footman is probably weaker in play than measured here (user, 2027-01-01): like the pikeman it is derived from, it has a very long
  range but low damage apart from lucky shots, mainly against unarmoured targets. Those should be rare when a swarm queen comes
  in a war queen wave or is built by a player. The test colonists only wear a flak vest and a simple helmet.

## Adding a mech

For players: `AddingMechs.md` in the mod root, uploaded with the mod. Keep its table and example in sync. In this repo:

1. Name the original by patch (like `Mods/MoreLightMechs/Patches/SwarmBases.xml`) and inherit the swarm version from it
   (copy `Mods/MoreLightMechs/Defs/SwarmSickle.xml`), plus German texts. Its mod goes into `loadAfter`.
2. Add it to the `summons` with a class (`Mods/MoreLightMechs/Patches/MoreLightMechs.xml` shows how). If it should cost
   more or less than 40 steel, add e.g. `<cost>150</cost>`. `<maxCount>` limits how many come at once.
3. For a mech from another mod, put both into `Mods/<Mod>/` with an `IfModActive` line in `LoadFolders.xml`. File names must
   differ from those in other load folders: the game skips files with the same relative path. Same for language files.

Summons with a missing `pawnKind` or `distanceClass` are dropped at load with an error, so a typo in an add-on doesn't break
the queen.

A new class only needs a `DistanceClassDef` and a mech that uses it.

## Known limits

- Raid queens can acquire targets up to 65 cells away and release at once, so their first waves are mostly long range.
  If too few melee mechs show up, keep a steel reserve or change the cooldown.
- The tooltip of the steel bar still names only militors (vanilla uses `spawnPawnKind`).
