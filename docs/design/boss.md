# Boss

- Raid points (`combatPower`): 850, war queen 600. First an estimate of 750 (user, 2026-12-25), measured after the new summons
  (2027-01-01), see below. The mechanoid faction's price limit per mech means she needs raids of about 6500
  points (war queen: 4000, at 750: 5500). Above roughly 1190 she would never appear, because raids are capped at 10000 points.
- Raids: same mechanoid raid group and weight as the war queen. `BossDef` `MQ_MilitorQueen` keeps it out until year 4, or
  until one was defeated.
- Summoned war queen threat (mechband antenna): waves 3 and 6 (counted from 0) have one war queen and one swarm queen
  instead of two war queens. There is no caller of its own.
- The chip comes from `killedLeavingsPlayerHostile`, so only enemy queens drop it.

## Raid points

Measured 2027-01-01 with `docs/fights/` and Apex Mechanoids loaded, 13 to 124 fights each. Average colonists downed or killed
("marines": marine armour, charge rifles, skill 12; the others flak vest, skill 8):

| Mechs (points each) | 6 rifles | 12 rifles | 6 marines | 8 marines | 10 swords | Pair, 16 rifles | Pair, 12 marines |
|---|---|---|---|---|---|---|---|
| **Swarm queen** | 5.2 | 3.6 | 3.0 | 0.6 | 6.2 | 15.6 | 3.8 |
| War queen (600) | 1.4 | 0.0 | 0.0 | 0.0 | 0.8 | 2.2 | 0.2 |
| Apex gazer (750) | - | 2.3 | 1.5 | 1.8 | 0.5 | 4.3 | 3.5 |
| Apex terminus (700) | - | 3.6 | 3.8 | 1.8 | 7.0 | 13.7 | 6.1 |
| Apex celerus (550) | - | 5.8 | 3.3 | 3.2 | 7.4 | 9.6 | 6.0 |
| Cyclopes: count → result | 4 → 1.3, 5 → 2.9, 6 → 4.9 | 7 → 1.0, 9 → 2.3, 10 → 4.7 | 5 → 0.7, 7 → 2.9 | 5 → 0.3, 6 → 0.7, 7 → 1.1, 9 → 2.6 | 7 → 1.0, 9 → 5.5 | 13 → 3.6, 18 → 9.7, 20 → 15.6 | 14 → 3.7, 18 → 9.5 |
| Swarm queen in cyclops points | 680 | 1045 | 770 | 640 | 1010 | 1100 or more | 775 |

- On average about 860 cyclops points, the same yardstick as for our other mechs. On that scale the gazer is worth about 785, so at
  the gazer's price she would be about 850 too.
- Terminus (960) and celerus (995) are upper limits, not a sign that Apex prices them too low (user, 2027-01-01). The test colonists stand
  still, 2 cells apart. That suits the area attack of the terminus (worst with its overdrive) and the smoke bomb of the celerus, which is
  invisible inside it. Both are squishy against defenders who spread out, keep their distance or leave the smoke.
- Dominus (600) and diabolus (500) were only measured against riflemen: 2.9 and 2.4 of 6, 0.4 and 0.3 of 12.
- She swings a lot: killed early she does little, but once her swarm is out she often wins outright. Two together are much
  stronger than twice one. Focused charge rifles are her weakness.
