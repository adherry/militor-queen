# Test fights

Raid points (`combatPower`) are measured with [Fight Club](https://github.com/adherry/devtools-fight-club) (our clone:
`~/claude/rimworld/devtools-fight-club/`). Its README explains setups, group sizes and results, its `docs/command-line.md` all options.

Measurements up to 2027-01-02 were made with its predecessor, which was in this repo as `docs/fights/` (last in commit 67ea6c4). Fight
Club gives the same results for scythers and cyclopes, so the old tables can still be compared.

Run it with the mod linked into the Mods folder, one setup at a time (`Rifles`, `Swords`, `Neanderthals`, `Grenades`):

```bash
~/claude/rimworld/tools/rwtest/rwtest.py adherry.SwarmQueen --devtools --where "category == Rifles" --tests ~/claude/rimworld/devtools-fight-club/1.7/Assemblies/FightClub.dll --tests ~/claude/rimworld/devtools-fight-club/1.7/Fights/FightClub.Fights.dll --run-seconds 200 --game-arg=--TestFightClub --game-arg=--fights=MQ_Mech_Millipede:4,MQ_Mech_Millipede:5 --game-arg=--fight-seconds=50 --game-arg=--max-ticks=12000 --show FIGHTS
```

Scythers and cyclopes are added for comparison by themselves. For our mechs:

- Keep `--max-ticks=12000`. With the default of 6000, 27 of 38 fights of 5 millipedes in `Rifles` timed out (2027-01-02), and such a group
  doesn't count towards the points.
- Neanderthals beat 550 points of anything, so use groups worth about 1000 to 1100 there, and about 550 to 600 elsewhere.
- Keep `Grenades` at 3 rifles and 3 grenadiers (user, 2027-01-02): grenadier raids always have some guns too, and no sane player uses only
  grenades.
- The queen needs about 9000 ticks to release everything. Measure her with more colonists (`--game-arg=--colonists=12`) or
  `--game-arg=--gear=marine`. Bigger groups of colonists need bigger reference groups too (`--game-arg=--references=`).
- Apex mechs need `--with Mortis.ApexMechanoids`.
