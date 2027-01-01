# Cover pictures

The pictures are posed in the game and rendered by a DevTools test project, then finished with `ffmpeg`.

| File | What it does |
|---|---|
| `Scenes.cs` | The scenes, one test each. Change positions, mechs and moments here |
| `Lineup.cs` | The scenes `Lineup` and `Scorchling`, which compare the new mechs with others |
| `Cave.cs` | The scene `Cave` |
| `Studio.cs` | Helpers: clearing the map, posing pawns, fire, rendering a picture (`Shot`) |
| `Options.cs` | The command line options `--cover-out` (required) and `--cover-seed` |
| `finish.sh` | Scales a raw picture and writes the title on it |

| Category | Scene | Raw pictures |
|---|---|---|
| `Attack` | Diabolus and diabolitos attack a settlement | `attack10`, `12`, `14`, `16` (moments around the shot) |
| `Forest` | Swarm queen against impids | `forest0` to `2` |
| `Title` | Queen and swarm in front of a burning settlement | `title1`, `5` to `9` (different settlements) |
| `Cave` | Scorchlings and scorchers hold a cave exit against insects, millipedes and centipede gunners fire from the field (no CupofCoffee or Rimsenal `--with` needed) | `cave00` to `10` (every 2 ticks) |
| `Lineup` | Millipede next to militor, lancer and centipede gunner (no `--with` needed) | `lineup` |
| `Scorchling` | Scorchling and swarm scorchling between militor and scorcher (no `--with` needed) | `scorchling` |
| `Queens` | War queen and swarm queen side by side, to compare the masks | `queens` |

## 1. Render

RimWorld closed, Steam running, this clone linked into the Mods folder, `1.7/Assemblies/MilitorQueen.dll` built.

```bash
cd ~/claude/rimworld/militor-queen
dotnet build -c Release -v q -nologo docs/cover/src/Cover.Tests.csproj

~/claude/rimworld/tools/rwtest/rwtest.py adherry.SwarmQueen --devtools --render --with CupofCoffee.MLM --with Rimsenal.Spacer --where "category == Attack || category == Forest" --tests ~/claude/rimworld/militor-queen/docs/cover/src/bin/Cover.Tests.dll --game-arg=--cover-out=$HOME/claude/rimworld/militor-queen/docs/cover/raw --game-arg=--cover-seed=334787032
```

- Both `--with` mods are needed: the scenes use the swarm sickle, footman and psiloid.
- For the Biotech Mechanoid Retexture add `--with EL.BiotechMechRT`.
- For the titles use `--where "category == Title"` and the seed `3844196898`.
- The seed repeats the world, the map and the poses, but **not** everything: people, settlements, fires and the moment of the
  explosions still change from run to run. So render, look at all raw pictures and pick the best, or run it again.
- Keep finished pictures you like, they can't be rendered again exactly. The seed of a run is at the top of its `Test.log`.
- A new run overwrites the pictures in `docs/cover/raw` (ignored by git).

## 2. Finish

`docs/cover/src/finish.sh [--title] SHOT NAME` writes `docs/cover/NAME.png` and `NAME-1280x720.png`. These made the
current pictures (another run may have a better shot):

| Seed | Shot | Name | With the retexture |
|---|---|---|---|
| 334787032 | `attack14` | `1-diabolus-attack` | `attack14` |
| 334787032 | `forest1` | `2-queen-vs-impids` | `forest1` |
| 3844196898 | `--title title1` | `4-title-text-a` | `--title title9` |
| 3844196898 | `--title title5` | `4-title-text-b` | `--title title6` |
| 3844196898 | `--title title1` | `4-title-text-c` | `--title title8` |
| 334787032 | `cave04` | `5-cave-exit` | `cave04` |

The retexture versions have `-retexture` at the end of the name. `About/Preview.png` is `4-title-text-c-1280x720.png`.
`4-title-text-a` and `b` are from before the millipede and the scorchling: the scene `Title` now shows each swarm mech once.

The title font is RimWordFont4, which is not in this repo. `FONT=/path/to/font.ttf` uses another one.
