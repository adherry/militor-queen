# Swarm Queen

RimWorld 1.7 mod (Biotech and Harmony required): an ultra-heavy mechanoid like the war queen that releases militors and
other small mechs instead of war urchins, depending on the distance to the enemy. The released mechs behave like war urchins.
With More Light Mechs (workshop 3853282068) she also releases sickles and footmen, and with Rimsenal Faction Pack - Spacer
(workshop 3086137468) psiloids. It also adds the diabolito, a small diabolus that can be gestated and is sometimes released
by the queen. The millipede, a small centipede gunner with a "nanogun", is her long-range mech and can be gestated too. So can
the scorchling, a shielded militor with a plasma knife and her melee mech. All three also appear in mechanoid raids. The mod
settings control which mechs automatic may pick. Design notes: `docs/design.md`.

Build: `dotnet build -c Release Source/MilitorQueen.csproj` (writes `1.7/Assemblies/MilitorQueen.dll`, which is committed).

The raid points of the mechs are measured in test fights with [Fight Club](https://github.com/adherry/devtools-fight-club), see
`docs/design/fights.md`.

Plasma knife texture by mobilekeksuit, shared for free use on the RimWorld Discord.

Stats and textures of the sickle and footman: More Light Mechs by CupofCoffee, CC BY 4.0.
