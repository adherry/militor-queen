# Swarm Queen

Ever thought you want more War out of your Queen? Don't fret, here comes the Modular Queen of light Mechs.*

Bigger, more trunk space and with her own arsenal of destruction. The Hive sends the Swarm Queen when the War Queens hit their limits.

Needs Biotech and Harmony. English and German.

## Features

- Automatic rangefinder for optimal enemy removal.
  - 4 mech classes: melee, medium range, long range and special.
  - Automatic mode picks by the distance to the closest enemy: the closer it is, the more melee mechs she releases, the further away, the more long-range ones.
  - Your own queens can also release the mech you pick. Enemy queens are always on automatic.
  - The mod settings control which mechs automatic may use. That counts for enemy queens too.
- Her mechs work like war urchins: no bandwidth, no recharging, and they die when their power cell runs out or the queen dies.
- Stores 1200 steel, so she can gestate for a bit. You build her in the large mech gestator and she comes out empty, so have some steel ready.
- Custom mask, so you can tell her apart from her little sisters.
- Shows up in raids and replaces the second war queen in waves 4 and 7 of the war queen summon.
- Comes with three new mechs: the scorchling (melee), the millipede (long range) and the diabolito (special). All of them can also spawn in normal raids.

## The Diabolito

The little brother of the diabolus, but do not think it's harmless. The Hive may not have managed to fit the full hellsphere cannon into this tiny frame, but it is still a siegebreaker. Unfortunately (or fortunately, depending on your perspective), the flamethrower and turret had to be cut due to space constraints. The damage is also drastically lower than the "real thing". Still, don't bunch up.

- 5% of the swarm queen's automatic releases are a diabolito.
- You can gestate your own with standard mechtech (may change, I'm not 100% sure about the balance yet).

## The Millipede

The shrunken cousin of the centipede gunner, and the long-range mech of the swarm queen. Its minigun was shrunk into a nanogun. It won't win any accuracy contests, especially not at range, but it fires a lot of very small bullets to make up for it. One or two are harmless, a whole group is not. If you manage to get close, they are in trouble.

- The further away the enemy, the more millipedes the queen releases.
- You can gestate your own with standard mechtech.

## The Scorchling

A militor that traded its shotgun for a plasma knife, and the melee mech of the swarm queen. It is faster than a militor and wants to get close, so it also got a mini-shield that stops the first bullets. Every hit cuts and burns, and now and then one sets the target on fire.

- The closer the enemy, the more scorchlings the queen releases.
- You can gestate your own with basic mechtech.
- Your colonists can craft a faster version of the plasma knife, with machining and microelectronics.

## Supported mods

- [More Light Mechs](https://steamcommunity.com/sharedfiles/filedetails/?id=3853282068): sickles (melee) and footmen (long range).
- [Rimsenal Faction Pack - Spacer](https://steamcommunity.com/sharedfiles/filedetails/?id=3086137468): psiloids (melee).
- [Biotech Mechanoid Retexture](https://steamcommunity.com/sharedfiles/filedetails/?id=3164022710): the swarm queen has her own color mask for it, so you can still tell her from a war queen. The diabolito is a shrunk diabolus and uses the retexture too.

## Add your own mechs

Missing a mech? Adding one takes only 3 XML files. AddingMechs.md in the mod folder shows how, with templates to copy. You choose its class, its steel cost (a militor costs 30, a scorchling 50, a millipede 60, a psiloid 50 for the shield, a diabolito 120) and how many come at once.

If you make a mistake, the invalid mech is skipped and logged instead of bricking the queen. There is no safeguard against adding full-sized diaboli, apocritons or even war queens as swarmers, but be aware: what you give her, she can use against you.

## Thanks

To the More Light Mechs author for giving me the idea, to mobilekeksuit for the plasma knife texture, and to SmashPhil for DevTools, which probably saved me weeks of my life by automating repetitive gestation tests away.

AI was used so that someone actually writes tests for features.

*Conditions apply, there is no actual limiter installed. User is responsible for ensuring safe operations of their Swarm Queen.
