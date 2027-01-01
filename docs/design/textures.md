# Textures

## Placeholder textures

- Queen: `Things/Pawn/Mechanoid/Warqueen` and `WarqueenAncient`, with our own mask (below).
- Swarm militor: the vanilla militor textures. Swarm sickle, footman and psiloid: those of their mods, referenced by path.
- To replace them: own 192x192 PNGs (`_south`, `_east`, `_north`) under an `MQ_` path, then change `texPath`/`maskPath`
  (swarm mechs inherit theirs: give them their own `<lifeStages Inherit="False">`).
- [AV] Work Queen (workshop 3344087854) ships edited copies of the vanilla art. Don't copy those files.
- The release and menu buttons need no textures: `Command_Swarm` draws three mechs from their own textures. On automatic
  both show one mech of each distance class. With a chosen mech, the release button shows it three times, the menu once.

## Queen mask

The mask is where the faction or mechanitor colour goes. As with the vanilla centipedes, only its position tells the two
queens apart. The masks are drawn by us: sources in `docs/masks/`, `scripts/render-masks.sh` writes the PNGs.

| Texture | War queen | Swarm queen | PNGs |
|---|---|---|---|
| Vanilla, Vanilla Textures Expanded (same outline) | cheeks, outer rib edges | forehead chevrons, horns, rib tips | `Textures/` |
| Biotech Mechanoid Retexture (`EL.BiotechMechRT`) | forehead emblem, ribs | cheek stripes, leg guards, tail plate | `Mods/BiotechMechRetexture/` |

- Both sets have the same path. The later folder in `LoadFolders.xml` wins, so the retexture's mask replaces the normal one.
- If both texture mods are active, this assumes the retexture loads last (it asks for that itself).
- Known limit: on hostile queens the pattern is barely visible, because the mechanoid faction's colour is close to that of
  the ancient armour. The same goes for all vanilla mechs. Only an own `WarqueenAncient` texture or colour would change that.
- For another reskin: new folder in `docs/masks/`, a line in the script, `Mods/<Mod>/` and an `IfModActive` line.
