# Boss

- Raid points (`combatPower`): 750, war queen 600 (user, 2026-12-25; may be tuned later). Estimate: same body, but a swarm
  worth about 1.6 times the urchins. The mechanoid faction's price limit per mech means she needs raids of about 5500
  points (war queen: 4000). Above roughly 1190 she would never appear, because raids are capped at 10000 points.
- Raids: same mechanoid raid group and weight as the war queen. `BossDef` `MQ_MilitorQueen` keeps it out until year 4, or
  until one was defeated.
- Summoned war queen threat (mechband antenna): waves 3 and 6 (counted from 0) have one war queen and one swarm queen
  instead of two war queens. There is no caller of its own.
- The chip comes from `killedLeavingsPlayerHostile`, so only enemy queens drop it.
