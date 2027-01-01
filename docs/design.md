# Design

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
| `MQ_Mech_Diabolito` | own mech, vanilla diabolus textures at militor size | small hellsphere cannon, gestated and controlled like any mech, see Diabolito |
| `MQ_Mech_SwarmDiabolito` | `MQ_Mech_Diabolito` | same urchin behaviour, keeps its targeting beam |
| `MQ_Mech_Millipede` | own mech, vanilla centipede gunner textures at militor size | scaled-down gun, gestated and controlled like any mech, see Millipede |
| `MQ_Mech_SwarmMillipede` | `MQ_Mech_Millipede` | same urchin behaviour |
| `MQ_Mech_Scorchling` | `Mech_Militor` | plasma knife instead of the mini-shotgun, faster, small shield, gestated and controlled like any mech, see Scorchling |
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

Everything else (stats, body, tools, sounds, textures, weapon, combat power) comes from the original, including XML
patches by other mods. `ParentName` needs a `Name` attribute, which the originals don't have, so
`1.7/Patches/SwarmMilitorBase.xml`, `Mods/MoreLightMechs/Patches/SwarmBases.xml` and
`Mods/RimsenalSpacer/Patches/PsiloidBase.xml` add `MQ_<Mech>Base` and
`MQ_<Mech>KindBase`. Names must be unique across def types. The original's mod has to load first (`loadAfter`).

The queen's corpse is patched into `ResurrectUltraheavyMech`. Swarm militors can't be resurrected in the gestator, like urchins.

## Placeholder textures

- Queen: `Things/Pawn/Mechanoid/Warqueen` and `WarqueenAncient`, with our own mask (below).
- Swarm militor: the vanilla militor textures. Swarm sickle, footman and psiloid: those of their mods, referenced by path.
- To replace them: own 192x192 PNGs (`_south`, `_east`, `_north`) under an `MQ_` path, then change `texPath`/`maskPath`
  (swarm mechs inherit theirs: give them their own `<lifeStages Inherit="False">`).
- [AV] Work Queen (workshop 3344087854) ships edited copies of the vanilla art. Don't copy those files.
- The release and menu buttons need no textures: `Command_Swarm` draws three mechs from their own textures. On automatic
  both show one mech of each distance class. With a chosen mech, the release button shows it three times, the menu once.

## Diabolito

A small diabolus (user, 2026-12-31): once as a mech to gestate, once as a swarm mech of the queen. Same stats and cannon.

| | Diabolus | Diabolito | Militor |
|---|---|---|---|
| `drawSize` | 3 | 1.25 | 1.25 |
| Health scale | 4.5 | 2 | 1 |
| Armour sharp / blunt | 75% / 25% | 40% / 15% | 20% / 10% |
| Speed | 2.4 | 2.8 | 3.8 |
| Bandwidth | 5 | 2 | 1 |
| Cannon damage, radius | 800, 2.9 (fires 4.9) | 50, 1.9 (fires too) | - |
| Cannon charge time | 7.5 s | 4 s | - |

- No turret and no fire burst. The cannon can't fire closer than 5.9 cells, so melee is its weakness (head: 10 damage).
- Light mech (user, 2026-12-31): small mech gestator and small recharger, resurrected there with `ResurrectLightMech` (patched).
- Gestating: standard mechtech (one tier below the diabolus), 3 cycles, 100 steel, 75 plasteel,
  4 components, standard subcore, no mech chip.
- The queen releases one at a time (`maxCount`) for 120 steel. It is the only mech in the class `MQ_Special`.
- Raids (user, 2026-12-31): a normal raid mech, not a boss, so it has no `BossDef` and no waiting time. It is an extra option with
  weight 2 (like centurion and legionary) in the two mixed raid groups, those with the war queen or the diabolus. No option
  was replaced. Not in mech clusters. The swarm version only comes from queens.
- Raid points (`combatPower`): 180, just below a lancer (190). See Raid points below.
- The shot is a `Projectile_Explosive`, because `Projectile_HellsphereCannon` always explodes with a radius of 4.9. The damage
  type `MQ_SmallVaporize` works like the vanilla `Vaporize`, whose worker always plays the effects of the big blast: it ignores heat armour up to 100% (`armorPenetrationBase` on the
  shot, because `damageAmountBase` switches off the value of the damage type) and does 4 times the damage to walls (200).
- 50 damage (user, 2026-12-31; first 60). Measured with 200 adults each on the test difficulty, direct hit: 50 kills 14% of
  player colonists and downs 74%, 60 kills 31% and downs 60%. Of non-player humans 50 kills 64%, 60 kills 72%: they have no
  protection against instant kills.
- Looks scaled down like the mech (user, 2026-12-31): weapon 0.42 cells, charging glow 0.5, target marker 4. The blast effects
  are at 60%, so the ring of sparks has a radius of about 2.5 cells instead of 4.2 (measured in a render).
- The beam animation has 10 frames and must narrow to a line when the cannon fires. If `warmupTime` changes, change
  `_FramesPerSec` of `MQ_Mote_DiabolitoCannon_Aim` too (a test checks it).
- The beam starts at the small cannon (user, 2026-12-31). Its texture is empty at the start, so the vanilla beam only shows
  1.5 to 1.8 cells from the mech. `Mote_DiabolitoAim` begins it 1.3 cells further back; the far end doesn't move.
- The body is the vanilla `Mech_Diabolus`, so its health tab can still list a bulb turret. It has no effect.

### Raid points

Measured 2026-12-31, 10 fights each, against 6 colonists (skill 8, flak vest, simple helmet). Average colonists downed or killed:

| Mechs (points) | Rifles behind sandbags (two runs) | Rifles, sidestepping the cannon | Rushing with longswords |
|---|---|---|---|
| 3 diabolitos | 4.6 / 3.0 | 2.4 | 2.3 |
| 4 diabolitos | 5.4 / 5.6 | 3.2 | 5.0 |
| 5 diabolitos | 5.7 / 6.0 | 3.4 | 5.8 |
| 5 cyclopes (550) | 4.2 / 3.5 | - | 3.1 |
| 8 scorchers (600) | 6.0 / 6.0 | - | 4.2 |
| 4 scythers (600) | 2.7 / 5.4 | - | - |
| 4 tesserons (600) | 1.1 / 0.7 | - | 0 |
| 3 lancers (570) | 1.7 / 1.0 (stopped after 6000 ticks) | - | 0.2 |

- 3 diabolitos are worth about 5 cyclopes, so 550 / 3 = about 180 points each.
- The game also counts the value of the player's own mechs when it sizes raids, so gestated and swarm diabolitos raise raid
  points more than before (100).

How often they come, measured with 300 real raids per size (vanilla mechs and this mod, year 8):

| Raid points | Raids with a diabolito | Average number in those | Raids with a boss mech | The same without diabolitos |
|---|---|---|---|---|
| 300 | 5% | 1 | 0% | 0% |
| 1500 | 18% | 1.3 | 0% | 0% |
| 3000 | 22% | 1.6 | 3% | 5% |
| 6000 | 23% | 2.3 | 32% | 32% |
| 10000 | 25% | 3.6 | 39% | 37% |

- With Apex Mechanoids (`Mortis.ApexMechanoids`) the weight is 10 (user, 2026-12-31): it adds about 18 mechs to the same groups, so
  weight 2 gave only 7 to 8% of raids with 3000 points. With 10 it is 23 to 31%, 1.6 to 1.8 each. The patch is in `Boss.xml`,
  because patches in `Mods/` run before it.
- `RaidSpawnTests` spawns raids with 3000 points and logs which mechs come. Test after changes to the weight or points.

## Millipede

A small centipede gunner (user, 2027-01-01), the queen's own long-range mech. Weapon: the nanogun, a shrunk minigun (user,
2027-01-01; a small needle launcher was the other candidate). Gestated with standard mechtech (user, 2027-01-01).

| | Nanogun | Minigun |
|---|---|---|
| Shots x damage | 20 x 6 | 25 x 10 |
| Warmup / cooldown | 2 s / 1.5 s | 2.5 s / 1.5 s |
| Range | 26.9 | 30.9 |
| Accuracy | same | 20% / 25% / 25% / 18% |

- Range compared: militor 12.9, diabolito 18.9, cyclops 21.9, footman, legionary and tesseron 24.9, **millipede 26.9**, lancer 32.9,
  pikeman 44.9.
- The gun is drawn at 0.58 (user, 2027-01-01: a bit bigger than the first 0.5). True to scale would be 0.42.
- First guesses of Claude's: health scale 1.3, armour 40% / 15%, speed 2.6, bandwidth 2. The queen pays 60 steel each.
- Gestating: 2 cycles, 100 steel, 40 plasteel, 3 components, standard subcore. Confirmed by the user as a start (2027-01-01). Between scorcher (80 / 32 / 3) and
  pikeman (100 / 40 / 4), which have the same research and about the same raid points.
- Raids (user, 2027-01-01): in the militor raids (see Raid groups below) and in the same two mixed groups as the diabolito, with weight 5 like scorcher and cyclops, 25 with Apex
  Mechanoids (same factor as for the diabolito). Not in mech clusters. The swarm version only comes from queens. Measured at 3000
  points, year 2 / year 8: in 35% / 25% of raids, 3.3 each then. With Apex 22% / 19%, 3.5 / 3.9 each. Before it was added to the militor raids: 21% / 17%, 2.3 / 2.1 each.
- Biotech Mechanoid Retexture has no centipede or minigun, so the millipede looks the same with it and needs no patch (user, 2027-01-01).
- Comparison picture: `docs/cover/millipede-overview.png`, rendered by the scene `Lineup` in `docs/cover/src/`.

### Raid points

`combatPower` 100. Measured 2027-01-01 with `docs/fights/` against the same 6 colonists as for the diabolito, 20 fights each with
rifles and 27 with swords. Average colonists downed or killed:

| Mechs (points) | Rifles behind sandbags | Rushing with longswords |
|---|---|---|
| 3 millipedes | 0.2 | - |
| 4 millipedes | 1.1 | 0 |
| 5 millipedes | 3.0 | - |
| 6 millipedes | 5.7 | 0.4 |
| 8 millipedes | - | 4.8 |
| 5 cyclopes (550) | 2.6 | 1.0 |
| 3 diabolitos (540) | 4.8 | 1.9 |
| 8 scorchers (600) | 6.0 | 5.1 |
| 12 militors (540) | 0.2 | 1.6 |
| 7 footmen (525) | 0.6 | 2.6 |
| 5 pikemen (550) | 0.8 (stopped after 6000 ticks) | 2.0 |
| 4 legionaries (600) | 0.1 | 0.1 |
| 4 tesserons (600) | 0.6 | 0 |
| 3 lancers (570) | 1.1 (stopped after 6000 ticks) | 0.4 |

- Against the cyclops, the yardstick for the diabolito too: as strong as 4.8 millipedes with rifles (115 points each) and 6.3 with
  swords (88). Together about 100.
- Against the diabolito it would be 95 and 80, against most other mechs more, because those are weak for their points here.
- They get much stronger in numbers: 4 barely hurt the riflemen, 6 wipe them out. Weakness: anyone who reaches them.

## Scorchling

A militor with a plasma knife (user, 2027-01-01), the queen's own melee mech. First idea: a small scorcher, but its flamethrower
would have had even less range than 4.9 cells, and fire is weak against enemies that hardly burn. A shrunken scorcher body with the
knife was the other candidate: it has no place to hold it.

- Inherits from the militor, so look, health (scale 1), armour (20% / 10%) and bandwidth (1) are the same. Speed 4.5 instead of 3.8,
  like scorcher and sickle. It uses the Biotech Mechanoid Retexture like the militor and needs no patch.
- Knife: cut or stab 10, always 4 burn on top, 10% chance of 2 flame damage, which is what ignites. Every 2 seconds. Burn damage with a
  small chance of fire is the user's choice (2027-01-01), the numbers are first guesses of Claude's. About 10% of measured hits on
  unarmoured colonists set them on fire (7 runs of 400 hits: 8.5% to 13%).
- It cuts first, like the vanilla plasmasword, because mechs have 200% heat armour: burns alone would do nothing to them.
- The knife texture is by mobilekeksuit, who shared it for free use in the art channel of the RimWorld Discord. Display name there:
  Imperial Warsmith. No special wishes for the credit (user, 2027-01-01), so the handle is named wherever the mod gives thanks.
- Drawn at 0.85, turned by -70 (`equippedAngleOffset`), nearly the pose of the vanilla knife, and 0.1 cells closer
  (`equippedDistanceOffset`), because the militor has no arms (user, 2027-01-01).
- No sounds of the plasmasword: they are part of Royalty.
- Shield (user, 2027-01-01): 0.5 energy, the same as the psiloid. It stops about 15 damage from shots and refills quickly, but nothing in melee.
- Gestating (user, 2027-01-01): basic mechtech, as an alternative to the psiloid there. 1 cycle, 70 steel, 10 plasteel, 3 components, basic
  subcore. The queen pays 50 steel each, like for a psiloid.
- Raids (user, 2027-01-01): see Raid groups below. Measured at 3000 points, year 2 / year 8: in 21% / 22% of raids, 8.6 / 8.3 each then
  (max 19), mostly from the melee and militor raids. With Apex (measured before the shield, at 70 points) 16% / 16%, about 6 each. Not in mech clusters. The swarm version only
  comes from queens.
- Comparison picture: `docs/cover/scorchling-overview.png`, scene `Scorchling` in `docs/cover/src/`.

### Raid points

`combatPower` 85. Measured 2027-01-01 with `docs/fights/`, 47 fights each with rifles and 63 with swords. Average colonists downed or killed:

| Mechs (points) | Rifles behind sandbags | Rushing with longswords |
|---|---|---|
| 4 scorchlings | 0.7 | - |
| 5 scorchlings | 1.1 | 0.1 |
| 6 scorchlings | 2.1 | 0.2 |
| 8 scorchlings | 5.4 | 2.3 |
| 10 scorchlings | - | 4.7 |
| 6 psiloids | 1.3 | 0.1 |
| 8 psiloids | 5.2 | 2.5 |
| 5 cyclopes (550) | 2.8 | 0.9 |

- As strong as the 5 cyclopes: about 6.4 scorchlings with rifles (86 points each) and 6.7 with swords (82). Together about 85.
- About as strong as the psiloid, which has more armour and stuns, but only counts 45 points.
- Without the shield (first version, 70 points): 8 scorchlings downed 2.4 with rifles and 1.9 with swords.

## Raid groups

Which of our mechs come in which vanilla raid group, with their weights (with Apex Mechanoids). User, 2027-01-01.

| Vanilla group | Share | Diabolito | Millipede | Scorchling |
|---|---|---|---|---|
| All types | 32% | 2 (10) | 5 (25) | 5 (25) |
| Ranged only | 26% | 2 (10) | 5 (25) | - |
| Melee only (scyther 10) | 23% | - | - | 5 (25) |
| Centipede only | 10% | - | - | - |
| Militor only (militor 10) | 10% | - | 3 (3) | 5 (5) |
| Breach | 0.3% | - | - | - |

- The groups have no names, so the patches in `Boss.xml` find them by their mechs. A test checks that each is found exactly once.
- Apex Mechanoids doesn't touch the militor raids, so the weights there stay the same. More Light Mechs adds sickle and footman to all groups.

## Queen mask

The mask is where the faction or mechanitor colour goes. As with the vanilla centipedes, only its position tells the two
queens apart. The masks are drawn by us: sources in `docs/masks/`, `scripts/render-masks.sh` writes the PNGs.

| Texture | War queen | Swarm queen | PNGs |
|---|---|---|---|
| Vanilla, Vanilla Textures Expanded (same outline) | cheeks, outer rib edges | forehead chevrons, horns, rib tips | `Textures/` |
| Biotech Mechanoid Retexture (`EL.BiotechMechRT`) | forehead emblem, ribs | cheek stripes, leg guards, tail plate | `Mods/BiotechMechRetexture/` |

- Both sets have the same path. The later folder in `LoadFolders.xml` wins, so the retexture's mask replaces the normal one.
- If both texture mods are active, this assumes the retexture loads last (it asks for that itself).
- Known limit: on hostile queens the pattern is barely visible, because the mechanoid faction's colour is close to that of
  the ancient armour. The same goes for all vanilla mechs. Only an own `WarqueenAncient` texture or colour would change that.
- For another reskin: new folder in `docs/masks/`, a line in the script, `Mods/<Mod>/` and an `IfModActive` line.

## Decisions (user, 2026-12-24)

- 40 steel per mech by default (a summon can set its own `cost`, user, 2026-12-26), 3 per release. 1200 stored = 10 releases
  of militors or 8 of psiloids (user, 2026-12-31; before: 960).
- Gestating costs 200 steel and the queen comes out empty, so she is affordable (user, 2026-12-31; before: 960 steel, full).
  `Patch_CreateProducts` empties her when the gestator is done. Colonists then fill her up to 1200, unless the player lowers
  the target on her steel bar. Queens that aren't gestated (raids, boss waves, dev mode) start full.
- Label "swarm militor", to tell them from normal militors.
- The queen sometimes appears as a boss mech and drops a powerfocus chip.

## Boss

- Raid points (`combatPower`): 750, war queen 600 (user, 2026-12-25; may be tuned later). Estimate: same body, but a swarm
  worth about 1.6 times the urchins. The mechanoid faction's price limit per mech means she needs raids of about 5500
  points (war queen: 4000). Above roughly 1190 she would never appear, because raids are capped at 10000 points.
- Raids: same mechanoid raid group and weight as the war queen. `BossDef` `MQ_MilitorQueen` keeps it out until year 4, or
  until one was defeated.
- Summoned war queen threat (mechband antenna): waves 3 and 6 (counted from 0) have one war queen and one swarm queen
  instead of two war queens. There is no caller of its own.
- The chip comes from `killedLeavingsPlayerHostile`, so only enemy queens drop it.

## Summons by distance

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

Melee: scorchling (50 steel), and with their mods sickle (40 steel) and psiloid (50 steel, user, 2026-12-31), all equally likely. The special class takes 5%
off the top of every row.

The curves are linear in between.

### Adding a mech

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

### Known limits

- Raid queens can acquire targets up to 65 cells away and release at once, so their first waves are mostly long range.
  If too few melee mechs show up, keep a steel reserve or change the cooldown.
- Swarm sickle and footman cost the default 40 steel, although a footman has more combat power (75) than a militor (45).
- The tooltip of the steel bar still names only militors (vanilla uses `spawnPawnKind`).

## Open questions

- Diabolito health scale (user, 2026-12-31): revisit once it is clear in play how tanky it really is. 2 is more than any vanilla
  light (militor 1) or medium mech has: scyther 1.32, cyclops 0.9, pikeman 0.85, lancer, legionary and tesseron 0.72,
  scorcher 0.7. Even the heavy tunneler has only 1.5. Its armour (40% / 15%) is about the medium standard (40% / 20%). It needs enough to survive the 4
  seconds of charging. Applies to both versions, the swarm one inherits it.
