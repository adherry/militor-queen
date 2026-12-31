# Swarm Queen (RimWorld mod)

Own mod of the user. packageId `adherry.SwarmQueen`, def prefix `MQ_`, RimWorld **1.7 only**, needs Biotech and Harmony.
Repo: `origin` = GitHub `adherry/militor-queen` (private), `gitea` = LAN mirror `sven/militor-queen` (push every branch
to both). Workspace rules: `~/claude/rimworld/CLAUDE.md`.

- Formerly "Militor Queen": def names, namespace, DLL and repo keep that name on purpose (see `docs/design.md`).
- Read `docs/design.md` first and keep it in sync with the defs. Its open questions are the user's to decide.
- Textures are placeholders: vanilla ones referenced by path, except the queen's own masks (edit `docs/masks/*.svg`, then
  run `scripts/render-masks.sh`). Never ship copied or edited vanilla textures.
- Every new text needs its German version in `Languages/German (Deutsch)/` (a test checks it).

## Test

RimWorld closed, Steam running, this clone linked into `~/Nextcloud/RimworldMods/militor-queen`. One after the other:

- `dotnet build -c Release Source/MilitorQueen.csproj` (commit the DLL)
- `dotnet build -c Release Tests/MilitorQueen.Tests.csproj`
- `~/claude/rimworld/tools/rwtest/rwtest.py adherry.SwarmQueen` (smoke test), then the same with `--devtools`.
- Both again with `--with CupofCoffee.MLM` (swarm sickle and footman), `--with Rimsenal.Spacer` (swarm psiloid) and `--with EL.BiotechMechRT` (queen mask).
