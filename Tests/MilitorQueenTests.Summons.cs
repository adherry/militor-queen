using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using DevTools.Testing;
using HarmonyLib;
using RimWorld;
using Verse;

namespace MilitorQueen.Tests
{
    public partial class MilitorQueenTests
    {
        /// <summary>The mech a summon was made from.</summary>
        private static string OriginalName(PawnKindDef kind) =>
            kind == SwarmDiabolito || kind == SwarmMillipede || kind == SwarmScorchling ? kind.defName.Replace("Swarm", "") : kind.defName.Replace("MQ_Mech_Swarm", "Mech_");

        [Test]
        [TestCategory("Summons")]
        public void SummonsHaveTheBehaviourOfAnUrchin()
        {
            ThingDef urchin = ThingDef.Named("Mech_WarUrchin");
            IntVec3 cell = OpenCell();
            Pawn vanilla = Spawn(PawnKindDef.Named("Mech_WarUrchin"), Faction.OfPlayer, cell);
            foreach (PawnKindDef kind in Carrier.summons.Select(s => s.pawnKind))
            {
                Expect.ReferencesAreEqual(urchin.race.thinkTreeMain, kind.race.race.thinkTreeMain, kind + " main think tree");
                Expect.ReferencesAreEqual(urchin.race.thinkTreeConstant, kind.race.race.thinkTreeConstant, kind + " constant think tree");
                Expect.AreEqual(Comps(urchin), Comps(kind.race, exceptOwn: true), kind + " comps");
                ThingDef original = ThingDef.Named(OriginalName(kind));
                foreach (Type comp in KeptComps)
                {
                    Expect.AreEqual(original.HasComp(comp), kind.race.HasComp(comp), $"{kind} has a {comp.Name} like {original}");
                }
                Pawn summoned = Spawn(kind, Faction.OfPlayer, cell);
                Expect.IsNull(summoned.OverseerSubject, kind + " needs no overseer");
                Expect.AreEqual(Needs(vanilla), Needs(summoned), kind + " needs");
            }
        }

        [Test]
        [TestCategory("Summons")]
        public void SummonsTakeEverythingElseFromTheOriginal()
        {
            foreach (PawnKindDef kind in Carrier.summons.Select(s => s.pawnKind))
            {
                PawnKindDef original = PawnKindDef.Named(OriginalName(kind));
                Expect.AreEqual(Inherited(original), Inherited(kind), kind + " like " + original);
                float points = kind.defName switch // own, measured values
                {
                    "MQ_Mech_SwarmSickle" => 80,
                    "MQ_Mech_SwarmPsiloid" => 75,
                    "MQ_Mech_SwarmMilitor" => 65,
                    _ => original.combatPower
                };
                Expect.AreEqual(points, kind.combatPower, kind + " raid points");
                Expect.IsTrue(kind.race.modExtensions.NullOrEmpty(), kind + " has no mod extensions");
            }
        }

        private static string Inherited(PawnKindDef kind)
        {
            ThingDef race = kind.race;
            return string.Join("\n", new[]
            {
                string.Join(",", race.statBases.Select(s => s.stat.defName + "=" + s.value).OrderBy(s => s)),
                string.Join(",", race.tools.Select(t => t.label + "=" + t.power + "/" + t.cooldownTime)),
                race.race.body.defName + " " + race.race.baseHealthScale + " " + race.race.baseBodySize,
                string.Join(",", race.race.lifeStageAges.Select(a => a.minAge + a.soundCall.defName + a.soundWounded.defName + a.soundDeath.defName)),
                string.Join(",", kind.lifeStages.Select(s => s.bodyGraphicData.texPath + s.bodyGraphicData.maskPath + s.bodyGraphicData.drawSize)),
                kind == Militor || kind.race.defName == "Mech_Militor" ? "" : string.Join(",", kind.weaponTags ?? new List<string>()) // the militor has its own gun
            });
        }

        [Test]
        [TestCategory("Summons")]
        public void SwarmMilitorGunIsAMiniShotgunWithThreeShots()
        {
            string Stats(ThingDef gun)
            {
                VerbProperties verb = gun.Verbs.Single();
                return string.Join(" ", gun.statBases.Select(s => s.stat.defName + "=" + s.value).OrderBy(s => s))
                    + $" {verb.defaultProjectile} {verb.range} {verb.warmupTime} {verb.ticksBetweenBurstShots} {verb.soundCast}";
            }
            ThingDef own = ThingDef.Named("MQ_Gun_MiniChainShotgun"), original = ThingDef.Named("Gun_MiniShotgun");
            Expect.AreEqual(Stats(original), Stats(own), "everything except the burst");
            Expect.AreEqual(1, original.Verbs[0].burstShotCount, "shots of the normal militor");
            Expect.AreEqual(3, own.Verbs[0].burstShotCount, "shots of the swarm militor");
        }

        /// <summary>What summons keep from the original although urchins don't have it.</summary>
        private static readonly Type[] KeptComps = { typeof(CompShield), typeof(CompTargetingBeam) };

        private static string Comps(ThingDef def, bool exceptOwn = false) => string.Join(",", def.comps
            .Where(c => !exceptOwn || !KeptComps.Contains(c.compClass)).Select(c => c.compClass.Name).OrderBy(n => n));

        private static string Needs(Pawn pawn) => string.Join(",", pawn.needs.AllNeeds.Select(n => n.def.defName).OrderBy(n => n));

        [Test]
        [TestCategory("Summons")]
        public IEnumerator MilitorsAttackAnEnemyByThemselves()
        {
            OnlyMilitors();
            IntVec3 cell = OpenCell();
            List<Pawn> released = Release(cell, out _);
            Pawn enemy = Spawn(PawnKindDef.Named("Mech_Lifter"), Faction.OfMechanoids, cell + new IntVec3(6, 0, 0));
            // Any error a job logs on the way fails the test.
            yield return new WaitUntilTimeout(() => enemy.Dead || enemy.health.hediffSet.hediffs.Any(h => h is Hediff_Injury), 2500);
            Expect.IsTrue(released.Any(p => p.mindState.enemyTarget == enemy) || enemy.Dead, "a militor targeted the enemy");
        }

        [Test]
        [TestCategory("Summons")]
        public IEnumerator MilitorDiesWithItsPowerCell()
        {
            OnlyMilitors();
            Pawn militor = Release(OpenCell(), out _).First();
            AccessTools.Field(typeof(CompMechPowerCell), "powerTicksLeft").SetValue(militor.GetComp<CompMechPowerCell>(), 5);
            yield return new WaitUntilTimeout(() => militor.Dead, 250);
        }

        [Test]
        [LoadIfModsActive(RimsenalSpacer)]
        [TestCategory("Summons", "RimsenalSpacer")]
        public void PsiloidIsAMeleeSummonFor50Steel()
        {
            Summon psiloid = Carrier.summons.Single(s => s.pawnKind.defName == "MQ_Mech_SwarmPsiloid");
            Expect.AreEqual("MQ_Melee", psiloid.distanceClass.defName, "class");
            Expect.AreEqual(50, Carrier.CostOf(psiloid), "cost");
        }

        [Test]
        [LoadIfModsActive(MoreLightMechs)]
        [TestCategory("Summons", "MoreLightMechs")]
        public void SickleIsAMeleeSummonFor50Steel()
        {
            Summon sickle = Carrier.summons.Single(s => s.pawnKind.defName == "MQ_Mech_SwarmSickle");
            Expect.AreEqual("MQ_Melee", sickle.distanceClass.defName, "class");
            Expect.AreEqual(50, Carrier.CostOf(sickle), "cost");
        }

        [Test]
        [LoadIfModsActive(MoreLightMechs)]
        [TestCategory("Summons", "MoreLightMechs")]
        public void FootmanIsALongRangeSummonFor50Steel()
        {
            Summon footman = Carrier.summons.Single(s => s.pawnKind.defName == "MQ_Mech_SwarmFootman");
            Expect.AreEqual("MQ_LongRange", footman.distanceClass.defName, "class");
            Expect.AreEqual(50, Carrier.CostOf(footman), "cost");
        }

        [TestCase("MQ_Mech_SwarmSickle", false)]
        [TestCase("MQ_Mech_SwarmFootman", true)]
        [LoadIfModsActive(MoreLightMechs)]
        [TestCategory("Summons", "MoreLightMechs")]
        public IEnumerator SummonFightsAtItsRange(string kind, bool ranged) => FightsAtItsRange(kind, ranged, ranged ? "Gun_NeedleLauncher" : null);

        [Test]
        [LoadIfModsActive(RimsenalSpacer)]
        [TestCategory("Summons", "RimsenalSpacer")]
        public IEnumerator PsiloidFightsInMelee() => FightsAtItsRange("MQ_Mech_SwarmPsiloid", false, "MeleeWeapon_StunProd");
    }
}
