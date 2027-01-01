# Test fights

Measures how strong a mech is compared to others, to set its raid points (`combatPower`). Groups of mechs attack 6 colonists (skill 8,
flak vest, simple helmet), either with assault rifles behind sandbags (`Rifles`) or rushing with longswords (`Swords`).

```bash
dotnet build -c Release -v q -nologo docs/fights/Fights.Tests.csproj
~/claude/rimworld/tools/rwtest/rwtest.py adherry.SwarmQueen --devtools --where "category == Rifles" --tests ~/claude/rimworld/militor-queen/docs/fights/bin/Fights.Tests.dll --run-seconds 200 --game-arg=--fights=MQ_Mech_Millipede:5,Mech_Cyclops:5 --game-arg=--fight-seconds=50 --show FIGHTS
```

`--show FIGHTS` prints the results after the run (the `FIGHTS` lines of its `Player.log`). Compare groups worth about 550 to 600 points, and always measure known
mechs in the same run.

For bosses, more `--game-arg`s: `--colonists=12` (up to 18), `--gear=marine` (marine armour, charge rifles or monoswords, skill 12) and
`--max-ticks=12000`, because a queen needs about 9000 ticks to release everything. Apex mechs need `--with Mortis.ApexMechanoids`.
