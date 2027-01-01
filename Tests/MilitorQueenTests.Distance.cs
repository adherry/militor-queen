using System.Collections;
using System.Collections.Generic;
using System.Linq;
using DevTools.Testing;
using RimWorld;
using UnityEngine;
using Verse;
using Verse.AI;
using Verse.AI.Group;

namespace MilitorQueen.Tests
{
    public partial class MilitorQueenTests
    {
        [TestCase(5, "Mech_WarUrchin")]
        [TestCase(20, "MQ_Mech_SwarmMilitor")]
        [TestCategory("Distance")]
        public IEnumerator RaidingQueenReleasesTheMechForTheDistance(int distance, string expected)
        {
            UseSeparateRanges();
            // A free line between queen and colonist, so she sees them at once.
            IntVec3 cell = Map.AllCells.First(c => CellRect.CenteredOn(c, 4).InBoundsLocal(Map) && (c + new IntVec3(distance, 0, 0)).InBounds(Map)
                && Enumerable.Range(0, distance + 1).All(x => (c + new IntVec3(x, 0, 0)).Standable(Map) && !(c + new IntVec3(x, 0, 0)).Fogged(Map)));
            Pawn queen = Spawn(Queen, Faction.OfMechanoids, cell);
            Pawn colonist = Spawn(PawnKindDefOf.Colonist, Faction.OfPlayer, cell + new IntVec3(distance, 0, 0));
            colonist.stances.stunner.StunFor(10000, null, false, false);
            HashSet<Pawn> before = Map.mapPawns.AllPawnsSpawned.ToHashSet();
            List<Pawn> Released() => Map.mapPawns.AllPawnsSpawned.Where(p => !before.Contains(p) && p.Faction == Faction.OfMechanoids).ToList();
            LordMaker.MakeNewLord(Faction.OfMechanoids, new LordJob_AssaultColony(Faction.OfMechanoids), Map, new[] { queen });
            yield return new WaitUntilTimeout(() => Released().Any(), 1200);
            List<Pawn> released = Released();
            pawns.AddRange(released);
            Expect.IsTrue(released.All(p => p.kindDef.defName == expected), "released " + released[0].kindDef);
        }

        [TestCase(5, "Mech_WarUrchin")]
        [TestCase(15, "MQ_Mech_SwarmMilitor")]
        [TestCategory("Distance")]
        public IEnumerator QueenReleasesTheMechForTheDistance(int distance, string expected)
        {
            UseSeparateRanges();
            IntVec3 cell = OpenCell();
            IntVec3 enemyCell = GenRadial.RadialCellsAround(cell, distance + 0.9f, true)
                .First(c => c.InBounds(Map) && c.Standable(Map) && !c.Fogged(Map) && c.DistanceTo(cell) >= distance);
            Pawn enemy = Spawn(PawnKindDef.Named("Mech_Militor"), Faction.OfMechanoids, enemyCell);
            enemy.stances.stunner.StunFor(10000, null, false, false);
            yield return new WaitUntilTimeout(() => GenHostility.IsActiveThreatTo(enemy, Faction.OfPlayer), 250);
            // Without an overseer a player mech is hostile to nobody.
            List<Pawn> released = Release(cell, out CompMechCarrier carrier, SpawnMechanitor(cell));
            Expect.AreEqual(enemy.Position.DistanceTo(cell), ((CompDistanceMechCarrier)carrier).EnemyDistance() ?? -1f, "distance to the enemy");
            Expect.AreEqual(3, released.Count, "mechs per release");
            Expect.IsTrue(released.All(p => p.kindDef.defName == expected), "released " + released[0].kindDef);
            Expect.ReferencesAreEqual(Militor, Carrier.spawnPawnKind, "shared properties are restored");
        }

        [Test]
        [TestCategory("Distance")]
        public void InsectsDefendingTheirHiveCountAsEnemies()
        {
            IntVec3 cell = OpenCell();
            Pawn overseer = SpawnMechanitor(cell);
            Pawn queen = Spawn(Queen, Faction.OfPlayer, cell);
            overseer.relations.AddDirectRelation(PawnRelationDefOf.Overseer, queen);
            Pawn insect = Spawn(PawnKindDefOf.Megascarab, Faction.OfInsects, cell + new IntVec3(5, 0, 0));
            LordMaker.MakeNewLord(Faction.OfInsects, new LordJob_DefendAndExpandHive(new SpawnedPawnParams()), Map, new[] { insect });
            // Without a real hive the lord orders an attack.
            insect.mindState.duty = new PawnDuty(DutyDefOf.DefendAndExpandHive, insect.Position, 10f);
            Expect.IsFalse(GenHostility.IsActiveThreatTo(insect, Faction.OfPlayer), "vanilla ignores insects at their hive by default");
            Expect.AreEqual(5f, queen.GetComp<CompDistanceMechCarrier>().EnemyDistance() ?? -1f, "distance to the insect");
        }

        private static DistanceClassDef Special => DefDatabase<DistanceClassDef>.GetNamed("MQ_Special");

        [Test]
        [TestCategory("Distance")]
        public void SpecialMechsHaveTheSameShareAtEveryDistance()
        {
            Expect.AreEqual("MQ_Mech_SwarmDiabolito", string.Join(",", originalSummons.Where(s => s.distanceClass == Special).Select(s => s.pawnKind.defName)), "special mechs");
            Carrier.summons = originalSummons.ToList();
            foreach (float? distance in new float?[] { null, 1f, 12f, 20f, 30f, 60f })
            {
                float share = Shares(distance).TryGetValue("MQ_Mech_SwarmDiabolito", 0f);
                Expect.IsTrue(Mathf.Abs(share - 0.05f) < 0.02f, $"share at {distance}: {share}");
            }
            Carrier.summons.RemoveAll(s => s.distanceClass != Special);
            Expect.AreEqual("MQ_Mech_SwarmDiabolito", string.Join(",", Shares(20f).Keys), "the only class gets everything");
        }

        [Test]
        [TestCategory("Distance")]
        public void OtherClassesShareTheChanceOfAMissingOne()
        {
            Carrier.summons = Carrier.summons.Where(s => s.pawnKind == Militor || s.pawnKind == SwarmMillipede).ToList();
            Expect.AreEqual("MQ_Mech_SwarmMilitor", string.Join(",", Shares(null).Keys), "released without an enemy");
            // Without a melee mech the other two share its chance.
            foreach (var (distance, expected) in new[] { (5f, 5f / 30f), (20f, 15f / 85f), (60f, 70f / 95f) })
            {
                float share = Shares(distance).TryGetValue("MQ_Mech_SwarmMillipede", 0f);
                Expect.IsTrue(Mathf.Abs(share - expected) < 0.04f, $"millipedes at {distance}: expected {expected}, got {share}");
            }
        }

        [Test]
        [TestCategory("Distance")]
        public void ClassWithoutAChanceIsUsedWhenThereIsNoOther()
        {
            Carrier.summons = new List<Summon> { new Summon { pawnKind = Militor, distanceClass = ClassOnlyAt(1f, 5f) } };
            Expect.ReferencesAreEqual(Militor, Carrier.RandomSummon(50f), "too far for the only class");
            Expect.ReferencesAreEqual(Militor, Carrier.RandomSummon(null), "no enemy");
        }

        [TestCase(5, 0.70f, 0.25f, 0.05f)]
        [TestCase(20, 0.15f, 0.70f, 0.15f)]
        [TestCase(60, 0.05f, 0.25f, 0.70f)]
        [TestCase(-1, 0f, 1f, 0f)]
        [TestCategory("Distance", "MoreLightMechs", "RimsenalSpacer")]
        public void SharesFollowTheDistance(int distance, float melee, float medium, float far)
        {
            Dictionary<string, float> shares = Shares(distance < 0 ? (float?)null : distance);
            void Check(string distanceClass, float expected)
            {
                // The special class takes its share first.
                expected *= 1f - Special.fixedShare;
                List<Summon> mechs = Carrier.summons.Where(s => s.distanceClass.defName == distanceClass).ToList();
                foreach (Summon mech in mechs)
                {
                    float share = shares.TryGetValue(mech.pawnKind.defName, 0f);
                    Expect.IsTrue(Mathf.Abs(share - expected / mechs.Count) < 0.04f, $"{mech.pawnKind}: expected {expected / mechs.Count}, got {share}");
                }
            }
            Check("MQ_Melee", melee);
            Check("MQ_MediumRange", medium);
            Check("MQ_LongRange", far);
        }
    }
}
