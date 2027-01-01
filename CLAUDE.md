# Swarm Queen (RimWorld mod)

Own mod of the user. packageId `adherry.SwarmQueen`, def prefix `MQ_`, RimWorld **1.7 only**, needs Biotech and Harmony.
Repo: `origin` = GitHub `adherry/militor-queen` (private), `gitea` = LAN mirror `sven/militor-queen` (push every branch
to both). Workspace rules: `~/claude/rimworld/CLAUDE.md`.

- Formerly "Militor Queen": def names, namespace, DLL and repo keep that name on purpose (see `docs/design.md`).
- Read `docs/design.md` first and keep it in sync with the defs. Its open questions are the user's to decide.
- Textures are placeholders: vanilla ones referenced by path, except the plasma knife (by mobilekeksuit, credit them) and the queen's own masks (edit `docs/masks/*.svg`, then
  run `scripts/render-masks.sh`). Never ship copied or edited vanilla textures.
- Every new text needs its German version in `Languages/German (Deutsch)/` (a test checks it).

## Test

Rules: memory `devtools-test-policy`, "Which tests to run when". RimWorld closed, Steam running, this clone linked into
`~/Nextcloud/RimworldMods/militor-queen`. Build first, then one run after the other (`rwtest.py` =
`~/claude/rimworld/tools/rwtest/rwtest.py`, called by its full path):

- `dotnet build -c Release -v q -nologo Source/MilitorQueen.csproj` (only after changes in `Source/`; commit the DLL)
- `dotnet build -c Release -v q -nologo Tests/MilitorQueen.Tests.csproj`

**While working**, only what the change touches, no smoke test:

- `rwtest.py adherry.SwarmQueen --devtools --where "category == Diabolito"`. Categories: `Queen`, `Release`, `Distance`,
  `Summons`, `Diabolito`, `Millipede`, `Scorchling`, `RaidSpawns`, `Settings`, `Texts`, `Defs`, `MoreLightMechs`, `RimsenalSpacer`. Combine them with `||`.
- Raid options or points of one of our mechs: its category and `RaidSpawns`, e.g. `category == Scorchling || category == RaidSpawns`, once plain and once `--with
  Mortis.ApexMechanoids`. The raid statistics are the `RAIDS` lines in the run's `Player.log`.
- Changed defs: add `|| category == Defs`. New or changed texts: add `|| category == Texts`.
- Shared code (`Source/`, the queen's defs, `SwarmMilitorBase.xml`): the whole plain suite, without `--where`.
- Files in `Mods/<X>/`: add only that mod, `--with CupofCoffee.MLM` (swarm sickle and footman), `--with Rimsenal.Spacer`
  (swarm psiloid) or `--with EL.BiotechMechRT` (queen mask, category `Queen`).

**Once before the PR**, again only if something changes afterwards:

- `rwtest.py adherry.SwarmQueen --devtools`
- `rwtest.py adherry.SwarmQueen --devtools --with CupofCoffee.MLM --with Rimsenal.Spacer --with EL.BiotechMechRT --with Mortis.ApexMechanoids`
- `rwtest.py adherry.SwarmQueen --run-seconds 10` (smoke test: the mod without DevTools loaded)
- If the combined run fails, or the change affects how summons or distance classes are picked: also `--devtools` with each
  optional mod alone.

Every new test gets a `[TestCategory]`.
