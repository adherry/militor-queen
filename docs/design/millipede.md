# Millipede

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
- Raids (user, 2027-01-01): in the militor raids (see `raid-groups.md`) and in the same two mixed groups as the diabolito, with weight 5 like scorcher and cyclops, 25 with Apex
  Mechanoids (same factor as for the diabolito). Not in mech clusters. The swarm version only comes from queens. Measured at 3000
  points, year 2 / year 8: in 35% / 25% of raids, 3.3 each then. With Apex 22% / 19%, 3.5 / 3.9 each. Before it was added to the militor raids: 21% / 17%, 2.3 / 2.1 each.
- Biotech Mechanoid Retexture has no centipede or minigun, so the millipede looks the same with it and needs no patch (user, 2027-01-01).
- Comparison picture: `docs/cover/millipede-overview.png`, rendered by the scene `Lineup` in `docs/cover/src/`.

## Raid points

`combatPower` 100. Measured 2027-01-01 with test fights (`fights.md`) against the same 6 colonists as for the diabolito, 20 fights each with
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

Measured again 2027-01-02 in all four setups (`fights.md`), colonists without ideology, 33 to 51 fights per group size. Count → colonists
downed or killed, and points each by scythers / by cyclopes (their results: `summons.md`):

| Setup | Result | Points |
|---|---|---|
| Rifles | 4 → 1.4, 5 → 3.5, 6 → 5.6 | 107 / 116 |
| Swords | 6 → 0.1, 7 → 2.5, 8 → 4.9 | 76 / 88 |
| Neanderthals | 10 → 0.6, 12 → 2.2, 13 → 4.4, 14 → 5.7 | 83 / 89 |
| Grenades | 4 → 2.2, 6 → 5.0, 8 → 5.9 | 83 / 113 |

The middle of both averages is 94, so 100 still fits.
