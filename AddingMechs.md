# Adding mechs to the Swarm Queen

You can add any mech to the swarm queen with a small mod of your own. It needs three text files and no code. Don't edit
the files of Swarm Queen itself, Steam overwrites them with every update.

The example adds the pikeman. To add another mech, replace `Pikeman` everywhere and pick the range class that fits.

## Range classes

Before each release, the queen checks how far away the closest enemy is. Then she picks a range class with these chances,
and a random mech from it:

| Closest enemy (cells) | `MQ_Melee` | `MQ_MediumRange` | `MQ_LongRange` |
|---|---|---|---|
| up to 8 | 70% | 25% | 5% |
| 16 to 26 | 15% | 70% | 15% |
| 34 or more | 5% | 25% | 70% |
| no enemy | 0% | 100% | 0% |

In between, the chances change gradually. Classes without a mech are skipped.

Which one to use:

- `MQ_Melee`: blades, or weapons with a range below about 10 (scorchling, sickle, scorcher).
- `MQ_MediumRange`: a range of about 10 to 20 (militor).
- `MQ_LongRange`: a range above about 20 (millipede, footman, pikeman).
- `MQ_Special`: rare mechs. This class gets 5% of all releases at any distance, and the others share the rest.

## 1. The folder

Create this in your `RimWorld/Mods` folder:

```
SwarmPikeman/
  About/About.xml
  Defs/SwarmPikeman.xml
  Patches/SwarmPikeman.xml
```

If you add more mechs, give each one its own file names.

## 2. About/About.xml

```xml
<?xml version="1.0" encoding="utf-8"?>
<ModMetaData>
  <name>Swarm Pikeman</name>
  <author>You</author>
  <packageId>YourName.SwarmPikeman</packageId>
  <supportedVersions>
    <li>1.7</li>
  </supportedVersions>
  <description>The swarm queen can also release pikemen.</description>
  <modDependencies>
    <li>
      <packageId>adherry.SwarmQueen</packageId>
      <displayName>Swarm Queen</displayName>
    </li>
  </modDependencies>
  <loadAfter>
    <li>adherry.SwarmQueen</li>
  </loadAfter>
</ModMetaData>
```

If the mech comes from another mod, add that mod to `modDependencies` and `loadAfter` too.

## 3. Defs/SwarmPikeman.xml

This is the swarm version of the mech. Like an urchin, it fights on its own, needs no bandwidth and dies when its power
cell is empty. Everything else comes from the original.

```xml
<?xml version="1.0" encoding="utf-8"?>
<Defs>

  <ThingDef ParentName="My_PikemanBase">
    <defName>My_Mech_SwarmPikeman</defName>
    <label>swarm pikeman</label>
    <description>A pikeman made by a swarm queen. It has a non-rechargeable power source.</description>
    <race>
      <thinkTreeConstant>WarUrchinConstant</thinkTreeConstant>
    </race>
    <modExtensions Inherit="False" />
    <comps Inherit="False">
      <li Class="CompProperties_CanBeDormant" />
      <li Class="CompProperties_WakeUpDormant">
        <wakeUpOnDamage>true</wakeUpOnDamage>
        <wakeUpCheckRadius>30</wakeUpCheckRadius>
        <wakeUpSound>MechanoidsWakeUp</wakeUpSound>
      </li>
      <!-- Lifetime: 2500 ticks are one hour. -->
      <li Class="CompProperties_MechPowerCell">
        <totalPowerTicks>15000</totalPowerTicks>
      </li>
    </comps>
  </ThingDef>

  <PawnKindDef ParentName="My_PikemanKindBase">
    <defName>My_Mech_SwarmPikeman</defName>
    <label>swarm pikeman</label>
    <labelPlural>swarm pikemen</labelPlural>
    <race>My_Mech_SwarmPikeman</race>
    <allowInMechClusters>false</allowInMechClusters>
    <forceNoDeathNotification>true</forceNoDeathNotification>
  </PawnKindDef>

</Defs>
```

`<comps Inherit="False">` also removes special parts of the original. If it has a shield, for example, add
`<li Class="CompProperties_Shield" />` to the list.

## 4. Patches/SwarmPikeman.xml

The first two parts give the original a name, so the swarm version can copy it. The third part adds it to the queen. This
is where you set the range class.

```xml
<?xml version="1.0" encoding="utf-8"?>
<Patch>

  <Operation Class="PatchOperationAttributeAdd">
    <xpath>Defs/ThingDef[defName="Mech_Pikeman"]</xpath>
    <attribute>Name</attribute>
    <value>My_PikemanBase</value>
  </Operation>

  <Operation Class="PatchOperationAttributeAdd">
    <xpath>Defs/PawnKindDef[defName="Mech_Pikeman"]</xpath>
    <attribute>Name</attribute>
    <value>My_PikemanKindBase</value>
  </Operation>

  <Operation Class="PatchOperationAdd">
    <xpath>Defs/ThingDef[defName="MQ_Mech_MilitorQueen"]/comps/li[@Class="MilitorQueen.CompProperties_DistanceMechCarrier"]/summons</xpath>
    <value>
      <li>
        <pawnKind>My_Mech_SwarmPikeman</pawnKind>
        <distanceClass>MQ_LongRange</distanceClass>
        <cost>80</cost>
        <maxCount>2</maxCount>
      </li>
    </value>
  </Operation>

</Patch>
```

- `cost`: steel per mech. Without this line it is 40.
- `maxCount`: how many come at once. Without this line it is 3.

The swarm version has the combat power (raid points) of the original. If you change its weapon or stats, you can measure a
fitting value with [Fight Club](https://github.com/adherry/devtools-fight-club) and set it as `<combatPower>` in the PawnKindDef.

## 5. Check it

Turn on your mod below Swarm Queen. The mech is now in the queen's menu next to the release button, and in the mod
settings under its range class. Enemy queens use it too, unless you turn it off there.

If it doesn't show up, look for red errors in the log. Usual causes:

- A name is spelled differently in two places.
- The original already has a `Name`. Then leave out that part of the patch and use the existing name as `ParentName`.
