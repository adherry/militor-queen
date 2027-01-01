using System.Collections;
using System.Collections.Generic;
using System.Linq;
using DevTools.Testing;
using RimWorld;
using Verse;

namespace MilitorQueen.Tests
{
    /// <summary>Setup and helpers that several categories use. The tests are in one file per category, MilitorQueenTests.*.cs.</summary>
    [TestFixture(TestType.Playing)]
    public partial class MilitorQueenTests
    {
        private const string MoreLightMechs = "CupofCoffee.MLM";
        private const string RimsenalSpacer = "Rimsenal.Spacer";
        private const string ApexMechanoids = "Mortis.ApexMechanoids";

        private readonly List<Pawn> pawns = new List<Pawn>();
        private List<Summon> originalSummons;
        private HashSet<string> originalNotAutomatic;

        private static Map Map => Find.CurrentMap;
        private static PawnKindDef Queen => PawnKindDef.Named("MQ_Mech_MilitorQueen");
        private static PawnKindDef Militor => PawnKindDef.Named("MQ_Mech_SwarmMilitor");

        private static CompProperties_DistanceMechCarrier Carrier => Queen.race.GetCompProperties<CompProperties_DistanceMechCarrier>();

        [SetUp]
        public void SetUp()
        {
            Find.TickManager.CurTimeSpeed = TimeSpeed.Ultrafast;
            originalSummons = Carrier.summons;
            // Never saved, so the settings file stays as it is.
            originalNotAutomatic = MilitorQueenMod.Settings.notAutomatic;
            MilitorQueenMod.Settings.notAutomatic = new HashSet<string>();
        }

        [TearDown]
        public void TearDown()
        {
            Carrier.summons = originalSummons;
            MilitorQueenMod.Settings.notAutomatic = originalNotAutomatic;
            foreach (Pawn pawn in pawns)
            {
                pawn.Corpse?.Destroy();
                if (!pawn.Destroyed)
                {
                    pawn.Destroy();
                }
            }
            pawns.Clear();
        }

        /// <summary>Leaves out the special mechs, so the result of a release isn't random.</summary>
        private static void OnlyMilitors() => Carrier.summons = Carrier.summons.Where(s => s.pawnKind == Militor).ToList();

        private static IntVec3 OpenCell()
        {
            return Map.AllCells.First(cell => CellRect.CenteredOn(cell, 8).InBoundsLocal(Map)
                && CellRect.CenteredOn(cell, 8).Cells.All(c => c.Standable(Map) && !c.Fogged(Map)));
        }

        private Pawn Spawn(PawnKindDef kind, Faction faction, IntVec3 cell)
        {
            var pawn = (Pawn)GenSpawn.Spawn(PawnGenerator.GeneratePawn(kind, faction), cell, Map);
            pawns.Add(pawn);
            return pawn;
        }

        private Pawn SpawnMechanitor(IntVec3 cell)
        {
            Pawn mechanitor = Spawn(PawnKindDefOf.Colonist, Faction.OfPlayer, cell);
            mechanitor.health.AddHediff(HediffDefOf.MechlinkImplant, mechanitor.health.hediffSet.GetBrain());
            return mechanitor;
        }

        /// <summary>Lets a player queen release its militors.</summary>
        private List<Pawn> Release(IntVec3 cell, out CompMechCarrier carrier, Pawn overseer = null)
        {
            HashSet<Pawn> before = Map.mapPawns.AllPawnsSpawned.ToHashSet();
            Pawn queen = Spawn(Queen, Faction.OfPlayer, cell);
            overseer?.relations.AddDirectRelation(PawnRelationDefOf.Overseer, queen);
            carrier = queen.GetComp<CompMechCarrier>();
            carrier.TrySpawnPawns();
            List<Pawn> released = Map.mapPawns.AllPawnsSpawned.Where(p => p.kindDef != Queen && !before.Contains(p)).ToList();
            pawns.AddRange(released);
            return released;
        }

        private static void SetSteel(CompMechCarrier carrier, int count)
        {
            carrier.GetDirectlyHeldThings().ClearAndDestroyContents();
            Thing steel = ThingMaker.MakeThing(ThingDefOf.Steel);
            steel.stackCount = count;
            carrier.GetDirectlyHeldThings().TryAdd(steel, count);
        }

        /// <summary>An urchin for 150 steel, a lifter for 20 and a militor for the default.</summary>
        private static void UseDifferentCosts()
        {
            DistanceClassDef always = ClassOnlyAt(0f, 100f);
            always.chanceWithoutEnemy = 1f;
            Carrier.summons = new List<Summon>
            {
                new Summon { pawnKind = PawnKindDef.Named("Mech_WarUrchin"), distanceClass = always, cost = 150 },
                new Summon { pawnKind = PawnKindDef.Named("Mech_Lifter"), distanceClass = always, cost = 20 },
                new Summon { pawnKind = Militor, distanceClass = always }
            };
        }

        private static PawnKindDef Diabolito => PawnKindDef.Named("MQ_Mech_Diabolito");
        private static PawnKindDef SwarmDiabolito => PawnKindDef.Named("MQ_Mech_SwarmDiabolito");

        private static DistanceClassDef ClassOnlyAt(float from, float to)
        {
            return new DistanceClassDef
            {
                defName = "Test" + from,
                chanceByDistance = new SimpleCurve
                {
                    new CurvePoint(from - 0.01f, 0f), new CurvePoint(from, 1f), new CurvePoint(to, 1f), new CurvePoint(to + 0.01f, 0f)
                }
            };
        }

        /// <summary>Urchins up to 10 cells, militors from 11: without overlap, so the result isn't random.</summary>
        private static void UseSeparateRanges()
        {
            Carrier.summons = new List<Summon>
            {
                new Summon { pawnKind = PawnKindDef.Named("Mech_WarUrchin"), distanceClass = ClassOnlyAt(0f, 10f) },
                new Summon { pawnKind = Militor, distanceClass = ClassOnlyAt(11f, 100f) }
            };
        }

        private static Dictionary<string, float> Shares(float? distance)
        {
            const int Rolls = 4000;
            return Enumerable.Range(0, Rolls).Select(_ => Carrier.RandomSummon(distance).defName)
                .GroupBy(name => name).ToDictionary(g => g.Key, g => g.Count() / (float)Rolls);
        }

        private enum RaidGroup { Other, AllTypes, Ranged, Melee, Militors }

        private static float Weight(PawnGroupMaker group, string kind) => group.options.Where(o => o.kind.defName == kind).Sum(o => o.selectionWeight);

        /// <summary>The vanilla raid groups have no names, so tell them by their mechs.</summary>
        private static RaidGroup TypeOf(PawnGroupMaker group)
        {
            bool Has(string kind) => Weight(group, kind) > 0f;
            if (Has("Mech_Warqueen")) return RaidGroup.AllTypes;
            if (Has("Mech_Diabolus")) return RaidGroup.Ranged;
            if (Has("Mech_Pikeman")) return RaidGroup.Other;
            return Has("Mech_Scyther") ? RaidGroup.Melee : Has("Mech_Militor") ? RaidGroup.Militors : RaidGroup.Other;
        }

        private static PawnKindDef Millipede => PawnKindDef.Named("MQ_Mech_Millipede");
        private static PawnKindDef SwarmMillipede => PawnKindDef.Named("MQ_Mech_SwarmMillipede");

        private static PawnKindDef Scorchling => PawnKindDef.Named("MQ_Mech_Scorchling");
        private static PawnKindDef SwarmScorchling => PawnKindDef.Named("MQ_Mech_SwarmScorchling");

        private IEnumerator FightsAtItsRange(string kind, bool ranged, string weapon)
        {
            IntVec3 cell = OpenCell();
            Pawn summoned = Spawn(PawnKindDef.Named(kind), Faction.OfPlayer, cell - new IntVec3(7, 0, 0));
            Expect.AreEqual(weapon, summoned.equipment.Primary?.def.defName, "weapon");
            // Unarmed and slow to approach, so the distance is up to the summoned mech.
            Pawn enemy = Spawn(PawnKindDef.Named("Mech_Lifter"), Faction.OfMechanoids, cell + new IntVec3(7, 0, 0));
            enemy.stances.stunner.StunFor(20000, null, false, false);
            // A footman can miss 20 slow single shots in a row.
            yield return new WaitUntilTimeout(() => enemy.Dead || enemy.health.hediffSet.hediffs.Any(h => h is Hediff_Injury), 15000);
            float distance = summoned.Position.DistanceTo(enemy.Position);
            Expect.IsTrue(ranged ? distance > 5f : distance < 2f, "distance at the first hit: " + distance);
        }
    }

    internal static class CellRectExtensions
    {
        public static bool InBoundsLocal(this CellRect rect, Map map) => rect.Cells.All(c => c.InBounds(map));
    }
}
