# Diabolito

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

## Raid points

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

Measured again 2027-01-02 in all four setups of `docs/fights/`, colonists without ideology, 33 to 51 fights per group size. Count → colonists
downed or killed, and points each by scythers / by cyclopes (their results: `summons.md`):

| Setup | Result | Points |
|---|---|---|
| Rifles | 2 → 1.5, 3 → 4.7, 4 → 5.9 | 206 / 212 |
| Swords | 2 → 0.6, 3 → 1.5, 4 → 4.5 | 168 / 194 |
| Neanderthals | 6 → 0.1, 7 → 0.6, 8 → 3.2, 9 → 5.4 | 126 / 137 |
| Grenades | 1 → 0.3, 2 → 1.5, 3 → 4.2 | 147 / 200 |

The middle of both averages is 174, so 180 still fits. Weakest against neanderthals.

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
