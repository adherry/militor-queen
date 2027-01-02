# Scorchling

A militor with a plasma knife (user, 2027-01-01), the queen's own melee mech. First idea: a small scorcher, but its flamethrower
would have had even less range than 4.9 cells, and fire is weak against enemies that hardly burn. A shrunken scorcher body with the
knife was the other candidate: it has no place to hold it.

- Inherits from the militor, so look, health (scale 1), armour (20% / 10%) and bandwidth (1) are the same. Speed 4.5 instead of 3.8,
  like scorcher and sickle. It uses the Biotech Mechanoid Retexture like the militor and needs no patch.
- Knife: cut or stab 10, always 4 burn on top, 10% chance of 2 flame damage, which is what ignites. Every 2 seconds. Burn damage with a
  small chance of fire is the user's choice (2027-01-01), the numbers are first guesses of Claude's. About 10% of measured hits on
  unarmoured colonists set them on fire (7 runs of 400 hits: 8.5% to 13%).
- It cuts first, like the vanilla plasmasword, because mechs have 200% heat armour: burns alone would do nothing to them.
- The knife texture is by mobilekeksuit, who shared it for free use in the art channel of the RimWorld Discord. Display name there:
  Imperial Warsmith. No special wishes for the credit (user, 2027-01-01), so the handle is named wherever the mod gives thanks.
- Drawn at 0.85, turned by -70 (`equippedAngleOffset`), nearly the pose of the vanilla knife, and 0.1 cells closer
  (`equippedDistanceOffset`), because the militor has no arms (user, 2027-01-01).
- Colonists can craft their own version, `MQ_MeleeWeapon_PlasmaKnifeColonist` (user, 2027-01-01), with Machining and Microelectronics.
  Claude's choices: machining table, crafting 6, 40 steel, 15 plasteel, 3 components, 20000 work, and the market value follows from
  these. It has a quality, traders buy it but never sell it. It attacks every 1.4 seconds instead of 2, because the scorchling's
  knife is weaker than a steel knife in a colonist's hand. Separate, so that the scorchling and its raid points stay the same.
- No sounds of the plasmasword: they are part of Royalty.
- Shield (user, 2027-01-01): 0.5 energy, the same as the psiloid. It stops about 15 damage from shots and refills quickly, but nothing in melee.
- Gestating (user, 2027-01-01): basic mechtech, as an alternative to the psiloid there. 1 cycle, 70 steel, 10 plasteel, 3 components, basic
  subcore. The queen pays 50 steel each, like for a psiloid.
- Raids (user, 2027-01-01): see `raid-groups.md`. Measured 2027-01-02 at 3000 points and 75 points each, year 2 / year 8: in 24% / 24%
  of raids, 9.7 / 8.7 each then (max 20), mostly from the melee and militor raids. With Apex 19% / 16%, 6.1 / 7.4 each. Not in mech clusters. The swarm version only
  comes from queens.
- Comparison picture: `docs/cover/scorchling-overview.png`, scene `Scorchling` in `docs/cover/src/`.

## Raid points

`combatPower` 75 (user, 2027-01-02; before: 85). First measured 2027-01-01 with test fights (`fights.md`), 47 fights each with rifles and 63 with swords. Average colonists downed or killed:

| Mechs (points) | Rifles behind sandbags | Rushing with longswords |
|---|---|---|
| 4 scorchlings | 0.7 | - |
| 5 scorchlings | 1.1 | 0.1 |
| 6 scorchlings | 2.1 | 0.2 |
| 8 scorchlings | 5.4 | 2.3 |
| 10 scorchlings | - | 4.7 |
| 6 psiloids | 1.3 | 0.1 |
| 8 psiloids | 5.2 | 2.5 |
| 5 cyclopes (550) | 2.8 | 0.9 |

- As strong as the 5 cyclopes: about 6.4 scorchlings with rifles (86 points each) and 6.7 with swords (82). Together about 85.
- About as strong as the psiloid, which has more armour and stuns, but only counts 45 points.
- Without the shield (first version, 70 points): 8 scorchlings downed 2.4 with rifles and 1.9 with swords.

Measured again 2027-01-02 in all four setups (`fights.md`), colonists without ideology, 47 to 65 fights each. Count → colonists downed or killed:

| Setup | Scorchling | Scyther (150) | Cyclops (110) | Points by scythers | By cyclopes |
|---|---|---|---|---|---|
| Rifles | 5 → 1.4, 6 → 1.9, 7 → 3.4, 8 → 5.4 | 3 → 2.2, 4 → 3.9 | 5 → 2.7 | 78 | 84 |
| Swords | 7 → 0.8, 8 → 2.2, 9 → 3.3 | 3 → 1.2, 4 → 3.3 | 5 → 1.2, 6 → 3.0 | 64 | 76 |
| Neanderthals | 14 → 1.6, 15 → 2.0, 16 → 2.6, 18 → 4.7 | 6 → 1.2, 7 → 3.4 | 10 → 2.7 | 65 | 68 |
| Grenades (3 of 6) | 4 → 1.2, 5 → 2.7, 6 → 3.1, 7 → 4.6 | 2 → 1.6, 3 → 4.5 | 5 → 3.3 | 68 | 90 |
| Average | | | | 69 | 80 |

- 75 is the middle of both averages, like the 80 of the swarm sickle.
