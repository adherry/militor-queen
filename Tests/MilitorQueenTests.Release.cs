using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using DevTools.Testing;
using HarmonyLib;
using RimWorld;
using UnityEngine;
using Verse;
using Verse.AI;
using Verse.AI.Group;

namespace MilitorQueen.Tests
{
    public partial class MilitorQueenTests
    {
        [Test]
        [TestCategory("Release")]
        public void QueenReleasesArmedMilitorsForSteel()
        {
            OnlyMilitors();
            List<Pawn> released = Release(OpenCell(), out CompMechCarrier carrier);
            Expect.AreEqual(3, released.Count, "militors per release");
            Expect.AreEqual(1200 - 3 * 30, carrier.IngredientCount, "steel left");
            foreach (Pawn pawn in released)
            {
                Expect.ReferencesAreEqual(Militor, pawn.kindDef, "released kind");
                Expect.ReferencesAreEqual(Faction.OfPlayer, pawn.Faction, "faction of the queen");
                Expect.IsTrue(pawn.equipment.Primary?.def.weaponTags.Contains("MechanoidGunShortRange") == true, "has a militor gun");
            }
        }

        [Test]
        [TestCategory("Release")]
        public void RefilledQueenReleasesUntilHerSteelIsUsedUp()
        {
            OnlyMilitors();
            Pawn queen = Spawn(Queen, Faction.OfPlayer, OpenCell());
            var carrier = queen.GetComp<CompMechCarrier>();
            ThingOwner storage = carrier.GetDirectlyHeldThings();
            storage.ClearAndDestroyContents();
            // Colonists bring steel in normal stacks, unlike the single big one she starts with.
            int steel = 12 * ThingDefOf.Steel.stackLimit;
            while (carrier.IngredientCount < steel)
            {
                Thing stack = ThingMaker.MakeThing(ThingDefOf.Steel);
                stack.stackCount = ThingDefOf.Steel.stackLimit;
                Expect.IsTrue(storage.TryAdd(stack), "steel is stored");
            }
            Expect.AreEqual(12, storage.Count, "stacks before the first release");

            int perRelease = Carrier.CostOf(Militor) * Carrier.maxPawnsToSpawn;
            while (steel >= perRelease)
            {
                HashSet<Pawn> before = Map.mapPawns.AllPawnsSpawned.ToHashSet();
                AccessTools.Field(typeof(CompMechCarrier), "cooldownTicksRemaining").SetValue(carrier, 0);
                carrier.TrySpawnPawns();
                List<Pawn> released = Map.mapPawns.AllPawnsSpawned.Where(p => !before.Contains(p)).ToList();
                pawns.AddRange(released);
                steel -= perRelease;
                Expect.AreEqual(3, released.Count, "mechs per release");
                Expect.AreEqual(steel, carrier.IngredientCount, "steel left");
                Expect.AreEqual(Carrier.cooldownTicks, (int)AccessTools.Field(typeof(CompMechCarrier), "cooldownTicksRemaining").GetValue(carrier), "cooldown");
            }
        }

        // The war queen is the control: both must behave the same in a raid.
        [TestCase("Mech_Warqueen")]
        [TestCase("MQ_Mech_MilitorQueen")]
        [TestCategory("Release")]
        public IEnumerator RaidingQueenReleasesItsMechs(string queenKind)
        {
            List<PawnKindDef> released = Carrier.summons.Select(s => s.pawnKind).ToList();
            if (queenKind == "Mech_Warqueen")
            {
                released = new List<PawnKindDef> { PawnKindDef.Named("Mech_WarUrchin") };
            }
            IntVec3 cell = OpenCell();
            Pawn queen = Spawn(PawnKindDef.Named(queenKind), Faction.OfMechanoids, cell);
            Spawn(PawnKindDefOf.Colonist, Faction.OfPlayer, cell + new IntVec3(6, 0, 0));
            LordMaker.MakeNewLord(Faction.OfMechanoids, new LordJob_AssaultColony(Faction.OfMechanoids), Map, new[] { queen });
            yield return new WaitUntilTimeout(() => Map.mapPawns.AllPawnsSpawned.Any(p => released.Contains(p.kindDef)), 1200);
            pawns.AddRange(Map.mapPawns.AllPawnsSpawned.Where(p => released.Contains(p.kindDef)));
        }

        // Busy with a job, so the AI itself doesn't look for a target. The war queen shows that vanilla waits.
        [TestCase("MQ_Mech_MilitorQueen", true, true)]
        [TestCase("MQ_Mech_MilitorQueen", false, false)]
        [TestCase("Mech_Warqueen", true, false)]
        [TestCategory("Release")]
        public IEnumerator BusyQueenReleasesWhenHerTurretFires(string queenKind, bool hostile, bool expected)
        {
            IntVec3 cell = OpenCell();
            Pawn queen = Spawn(PawnKindDef.Named(queenKind), hostile ? Faction.OfMechanoids : Faction.OfPlayer, cell);
            Pawn enemy = Spawn(hostile ? PawnKindDefOf.Colonist : PawnKindDef.Named("Mech_CentipedeBurner"), hostile ? Faction.OfPlayer : Faction.OfMechanoids, cell + new IntVec3(7, 0, 0));
            enemy.stances.stunner.StunFor(2000, null);
            queen.jobs.StartJob(JobMaker.MakeJob(JobDefOf.Wait, 2000), JobCondition.InterruptForced);
            var carrier = queen.GetComp<CompMechCarrier>();
            var turret = queen.GetComp<CompTurretGun>();
            List<PawnKindDef> kinds = Carrier.summons.Select(s => s.pawnKind).Append(PawnKindDef.Named("Mech_WarUrchin")).ToList();
            bool Released() => Map.mapPawns.AllPawnsSpawned.Any(p => kinds.Contains(p.kindDef) && p.Faction == queen.Faction);

            if (!hostile)
            {
                SpawnMechanitor(cell).relations.AddDirectRelation(PawnRelationDefOf.Overseer, queen);
            }
            Expect.IsTrue(carrier.CanSpawn, "can release");
            yield return new WaitUntilTimeout(() => turret.LastAttackedTarget.IsValid, 300);
            int fired = Find.TickManager.TicksGame;
            yield return new WaitUntil(() => Released() || Find.TickManager.TicksGame > fired + 200);
            pawns.AddRange(Map.mapPawns.AllPawnsSpawned.Where(p => kinds.Contains(p.kindDef)));
            Expect.IsTrue(!hostile || queen.mindState.enemyTarget == null, "a hostile AI has no target of its own yet");
            Expect.AreEqual(expected, Released(), "released");
        }

        [TestCase("Mech_WarUrchin", 960, 3, 510)]
        [TestCase("Mech_WarUrchin", 320, 2, 20)]
        [TestCase("Mech_WarUrchin", 149, 0, 149)]
        [TestCase("Mech_Lifter", 30, 1, 10)]
        [TestCase("MQ_Mech_SwarmMilitor", 960, 3, 840)]
        [TestCategory("Release")]
        public void EachMechHasItsOwnCost(string kind, int steel, int count, int left)
        {
            UseDifferentCosts();
            IntVec3 cell = OpenCell();
            Pawn queen = Spawn(Queen, Faction.OfPlayer, cell);
            SpawnMechanitor(cell).relations.AddDirectRelation(PawnRelationDefOf.Overseer, queen);
            var carrier = queen.GetComp<CompDistanceMechCarrier>();
            carrier.chosenKind = PawnKindDef.Named(kind);
            SetSteel(carrier, steel);
            AcceptanceReport canSpawn = carrier.CanSpawn;
            Expect.AreEqual(count > 0, canSpawn.Accepted, "can release");
            if (count == 0)
            {
                Expect.AreEqual("MechCarrierNotEnoughResources".Translate().ToString(), canSpawn.Reason, "reason");
            }
            HashSet<Pawn> before = Map.mapPawns.AllPawnsSpawned.ToHashSet();
            carrier.TrySpawnPawns();
            List<Pawn> released = Map.mapPawns.AllPawnsSpawned.Where(p => !before.Contains(p)).ToList();
            pawns.AddRange(released);
            Expect.AreEqual(count, released.Count, "released mechs");
            Expect.IsTrue(released.All(p => p.kindDef.defName == kind), "released kind");
            Expect.AreEqual(left, carrier.IngredientCount, "steel left");
            Expect.AreEqual(40, Carrier.costPerPawn, "shared default cost is restored");
        }

        [TestCase("<li><cost>150</cost></li>", 150)]
        [TestCase("<li></li>", 40)]
        [TestCategory("Release")]
        public void CostIsReadFromXml(string xml, int expected)
        {
            var document = new System.Xml.XmlDocument();
            document.LoadXml(xml);
            Expect.AreEqual(expected, Carrier.CostOf(DirectXmlToObject.ObjectFromXml<Summon>(document.DocumentElement, false)), "cost");
        }

        [Test]
        [ErrorsAllowed("Skipped 2 summon")]
        [TestCategory("Release")]
        public void SummonsWithMissingDefsAreSkipped()
        {
            Summon militor = Carrier.summons.First(s => s.pawnKind == Militor);
            // What a misspelled name in an add-on leaves behind.
            Carrier.summons = new List<Summon> { new Summon { distanceClass = militor.distanceClass }, militor, new Summon { pawnKind = Militor } };
            Carrier.ResolveReferences(Queen.race);
            Expect.AreEqual(1, Carrier.summons.Count, "summons left");
            Expect.ReferencesAreEqual(militor, Carrier.summons[0], "the valid summon stays");
            var enemy = Spawn(Queen, Faction.OfMechanoids, OpenCell()).GetComp<CompDistanceMechCarrier>();
            Expect.IsTrue(enemy.CanSpawn.Accepted, "an enemy queen can still release");
            Expect.ReferencesAreEqual(Militor, enemy.NextSummon(), "next mech");
        }

        [Test]
        [TestCategory("Release")]
        public void AutomaticOnlyPicksMechsItCanPayFor()
        {
            UseDifferentCosts();
            string Kinds(int steel) => string.Join(",", Enumerable.Range(0, 300)
                .Select(_ => Carrier.RandomSummon(5f, steel).defName).Distinct().OrderBy(n => n));
            Expect.AreEqual("Mech_Lifter,Mech_WarUrchin,MQ_Mech_SwarmMilitor", Kinds(150), "enough for all");
            Expect.AreEqual("Mech_Lifter,MQ_Mech_SwarmMilitor", Kinds(149), "too little for the urchin");
            Expect.AreEqual("Mech_Lifter", Kinds(39), "enough for the lifter only");
            Carrier.summons.RemoveAll(s => s.pawnKind == Militor);
            Expect.IsFalse(Kinds(10).Contains("Militor"), "never a mech outside her list");

            var enemy = Spawn(Queen, Faction.OfMechanoids, OpenCell()).GetComp<CompDistanceMechCarrier>();
            SetSteel(enemy, 20);
            Expect.IsTrue(enemy.CanSpawn.Accepted, "the cheapest mech is enough to release");
            SetSteel(enemy, 19);
            Expect.IsFalse(enemy.CanSpawn.Accepted, "too little for any mech");
        }

        [Test]
        [TestCategory("Release")]
        public void PlayerCanChooseWhatIsReleased()
        {
            UseSeparateRanges();
            PawnKindDef urchin = PawnKindDef.Named("Mech_WarUrchin");
            Pawn overseer = SpawnMechanitor(OpenCell());
            Pawn queen = Spawn(Queen, Faction.OfPlayer, overseer.Position);
            overseer.relations.AddDirectRelation(PawnRelationDefOf.Overseer, queen);
            var carrier = queen.GetComp<CompDistanceMechCarrier>();
            Expect.IsTrue(carrier.CompGetGizmosExtra().OfType<Command_Action>()
                .Any(c => c.defaultLabel == "MQ_Automatic".Translate()), "menu button, automatic by default");

            // Options: automatic, urchin, militor.
            List<FloatMenuOption> options = carrier.ChooseOptions().ToList();
            Expect.AreEqual(3, options.Count, "menu options");
            foreach ((int option, PawnKindDef kind) in new[] { (1, urchin), (2, Militor) })
            {
                options[option].action();
                HashSet<Pawn> before = Map.mapPawns.AllPawnsSpawned.ToHashSet();
                carrier.TrySpawnPawns();
                List<Pawn> released = Map.mapPawns.AllPawnsSpawned.Where(p => !before.Contains(p)).ToList();
                pawns.AddRange(released);
                Expect.AreEqual(3, released.Count, "mechs per release");
                Expect.IsTrue(released.All(p => p.kindDef == kind), "chose " + kind + ", released " + released[0].kindDef);
            }
            options[0].action();
            Expect.IsNull(carrier.FixedKind, "automatic again");
        }

        [Test]
        [TestCategory("Release")]
        public void ChoiceIsIgnoredForEnemiesAndMissingMechs()
        {
            IntVec3 cell = OpenCell();
            var enemy = Spawn(Queen, Faction.OfMechanoids, cell).GetComp<CompDistanceMechCarrier>();
            enemy.chosenKind = Militor;
            Expect.IsNull(enemy.FixedKind, "enemy queen stays automatic");
            var own = Spawn(Queen, Faction.OfPlayer, cell).GetComp<CompDistanceMechCarrier>();
            own.chosenKind = PawnKindDef.Named("Mech_Lifter");
            Expect.IsNull(own.FixedKind, "not one of her summons");
            // Random, so only ask once.
            PawnKindDef next = own.NextSummon();
            Expect.IsTrue(Carrier.summons.Any(s => s.pawnKind == next), "falls back to her summons");
        }

        public class SavedComp : IExposable
        {
            private readonly ThingComp comp;

            public SavedComp(ThingComp comp) => this.comp = comp;

            public void ExposeData() => comp.PostExposeData();
        }

        [Test]
        [TestCategory("Release")]
        public void ChoiceSurvivesSavingAndLoading()
        {
            IntVec3 cell = OpenCell();
            var source = Spawn(Queen, Faction.OfPlayer, cell).GetComp<CompDistanceMechCarrier>();
            var target = Spawn(Queen, Faction.OfPlayer, cell).GetComp<CompDistanceMechCarrier>();
            source.chosenKind = Militor;
            string path = Path.GetTempFileName();
            try
            {
                var saved = new SavedComp(source);
                Scribe.saver.InitSaving(path, "test");
                Scribe_Deep.Look(ref saved, "comp");
                Scribe.saver.FinalizeSaving();
                Scribe.loader.InitLoading(path);
                Scribe_Deep.Look(ref saved, "comp", target);
                Scribe.loader.FinalizeLoading();
            }
            finally
            {
                File.Delete(path);
            }
            Expect.ReferencesAreEqual(Militor, target.chosenKind, "loaded choice");
            Expect.AreEqual(1200, target.IngredientCount, "loaded steel");
        }
    }
}
