# Test fights

Measures how strong a mech is compared to others, to set its raid points (`combatPower`). Groups of mechs attack 6 colonists (skill 8,
flak vest, simple helmet, no ideology). Four setups, one test category each:

- `Rifles`: assault rifles behind sandbags.
- `Swords`: rushing with longswords.
- `Neanderthals`: like `Swords`, but neanderthals without armour. They beat 550 points of anything, so use about 1000 to 1100.
- `Grenades`: like `Rifles`, but half of the colonists (`--grenadiers=N`) throw frag grenades. They aim ahead of moving mechs, at
  the biggest group, never close to other colonists, and move up to mechs that stand out of range. Keep it at 3 and 3 (user,
  2027-01-02): grenadier raids always have some guns too, and no sane player uses only grenades.

Measure against a ranged and a melee mech: `Mech_Cyclops` (110 points) and `Mech_Scyther` (150).

```bash
dotnet build -c Release -v q -nologo docs/fights/Fights.Tests.csproj
~/claude/rimworld/tools/rwtest/rwtest.py adherry.SwarmQueen --devtools --where "category == Rifles" --tests ~/claude/rimworld/militor-queen/docs/fights/bin/Fights.Tests.dll --run-seconds 200 --game-arg=--fights=MQ_Mech_Millipede:5,Mech_Cyclops:5 --game-arg=--fight-seconds=50 --show FIGHTS
```

`--show FIGHTS` prints the results after the run (the `FIGHTS` lines of its `Player.log`). Compare groups worth about 550 to 600 points, and always measure known
mechs in the same run.

Before 2027-01-02 the colonists had the random ideology of the run. One that prefers darkness shifts accuracy by up to 25% with the
light: 5 cyclopes downed 0.8 colonists in the dark and 5.5 by day. Older results can be skewed by this, mostly in absolute numbers.

To try a weapon with more shots per burst, without changing the mod: `--game-arg=--burst=Gun_MiniShotgun:3` (only for mechs that use this gun, the swarm militor has its own).

For bosses, more `--game-arg`s: `--colonists=12` (up to 18), `--gear=marine` (marine armour, charge rifles or monoswords, skill 12) and
`--max-ticks=12000`, because a queen needs about 9000 ticks to release everything. Apex mechs need `--with Mortis.ApexMechanoids`.
