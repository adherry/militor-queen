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
  button shows the range on automatic, the menu the cost of each mech.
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

Melee: scorchling, and with their mods sickle and psiloid, 50 steel each (user; sickle since 2027-01-01, before: 40), all equally likely. The special class takes 5%
off the top of every row.

The curves are linear in between.

## Raid points

Measured 2027-01-01 with `docs/fights/` against the same 6 colonists as for the diabolito, 48 to 98 fights each. Average colonists
downed or killed:

| Mech | Rifles behind sandbags: count → result | Rushing with longswords: count → result |
|---|---|---|
| Swarm militor | 15 → 1.0, 20 → 2.6, 22 → 3.6 | 8 → 0.6, 9 → 0.9, 10 → 2.2, 14 → 5.7 |
| Swarm footman | 9 → 1.9, 11 → 3.0, 12 → 3.2 (most stopped after 6000 ticks) | 5 → 0.5, 6 → 1.9, 8 → 5.7 |
| Swarm sickle | 5 → 1.1, 6 → 2.0, 8 → 5.3, 12 → 6.0 | 6 → 0.4, 8 → 3.5, 12 → 5.9 |
| Swarm psiloid | 7 → 3.0 | 7 → 0.8, 8 → 2.0 |
| Cyclops (110) | 5 → 2.9 | 5 → 1.2 |

Converted to points each, as strong as the 5 cyclopes (550). The psiloid's rifle value also uses the 6 psiloids in `scorchling.md`:

| Mech | Steel | `combatPower` | Rifles | Swords | Average |
|---|---|---|---|---|---|
| Swarm militor | 40 | 45 | 27 | 60 | 43 |
| Swarm footman | 40 | 75 | 51 | 100 | 75 |
| Swarm sickle | 50 (before: 40) | 80 (original 45) | 84 | 85 | 84 |
| Swarm psiloid | 50 | 45 | 79 | 75 | 77 |

### Sickle against the scyther, neanderthals and grenades

Measured 2027-01-02, 42 to 49 fights each, colonists without ideology (the older results above had a random one, see `docs/fights/README.md`).
Grenades: 3 riflemen and 3 grenadiers. Count → colonists downed or killed:

| Setup | Swarm sickle | Scyther (150) | Cyclops (110) | Scorchling |
|---|---|---|---|---|
| Rifles | 5 → 0.7, 6 → 2.0, 7 → 4.0 | 3 → 1.9, 4 → 4.5 | 5 → 2.9, 6 → 5.2 | 6 → 2.0 |
| Swords | 7 → 1.4, 8 → 3.2, 9 → 4.9 | 3 → 1.3, 4 → 2.8 | 5 → 1.3, 6 → 3.4 | 8 → 2.4 |
| Neanderthals | 12 → 1.7, 13 → 2.9, 14 → 4.2 | 6 → 1.7, 7 → 3.5 | 9 → 1.5, 10 → 2.7 | 13 → 0.7 |
| Grenades | 4 → 1.4, 5 → 2.6, 6 → 3.3 | 2 → 1.4, 3 → 4.7 | 4 → 2.2, 5 → 3.3 | 5 → 2.1 |

Points per sickle, as strong as the same points of scythers or cyclopes:

| Setup | By scythers | By cyclopes |
|---|---|---|
| Rifles | 79 | 86 |
| Swords | 71 | 80 |
| Neanderthals | 76 | 85 |
| Grenades | about 70 | 93 |
| Average | 74 | 86 |

- For its points the scyther is stronger than the cyclops in all four setups. The cyclops alone as reference rated melee mechs a bit high.
- The scorchling is slightly weaker than the sickle, most clearly against neanderthals. Measured again in `scorchling.md`.
- Grenades wipe out massed militors: 20 downed 0.1 colonists (2.6 with rifles only). They don't help against melee mechs: 5 sickles downed 2.6 instead of 0.7.

### Decisions

- Only the swarm sickle was raised (user, 2027-01-01: 85; 80 since 2027-01-02, the middle of the scyther and cyclops averages). The original sickle keeps its author's value. The psiloid's points
  and the footman's steel cost wait for the balance pass, see Open questions in `docs/design.md`.
- All melee mechs cost 50 steel, so they give about the same measured points per steel (user, 2027-01-01): scorchling 1.5, sickle 1.6 (both measured again 2027-01-02),
  psiloid 1.5. The militor gives 1.1, the footman 1.9.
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
- The swarm footman costs the default 40 steel, although it has more combat power (75) than a militor (45).
- The tooltip of the steel bar still names only militors (vanilla uses `spawnPawnKind`).
