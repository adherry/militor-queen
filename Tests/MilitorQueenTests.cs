using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Xml.Linq;
using DevTools.Testing;
using HarmonyLib;
using RimWorld;
using UnityEngine;
using Verse;
using Verse.AI;
using Verse.AI.Group;

namespace MilitorQueen.Tests
{
    [TestFixture(TestType.Playing)]
    public class MilitorQueenTests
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

        /// <summary>The mech a summon was made from.</summary>
        private static string OriginalName(PawnKindDef kind) =>
            kind == SwarmDiabolito || kind == SwarmMillipede || kind == SwarmScorchling ? kind.defName.Replace("Swarm", "") : kind.defName.Replace("MQ_Mech_Swarm", "Mech_");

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

        [Test]
        [TestCategory("Release")]
        public void QueenReleasesArmedMilitorsForSteel()
        {
            OnlyMilitors();
            List<Pawn> released = Release(OpenCell(), out CompMechCarrier carrier);
            Expect.AreEqual(3, released.Count, "militors per release");
            Expect.AreEqual(1200 - 3 * 40, carrier.IngredientCount, "steel left");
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

            int perRelease = Carrier.costPerPawn * Carrier.maxPawnsToSpawn;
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
                string.Join(",", kind.weaponTags ?? new List<string>()) + " " + kind.combatPower
            });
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
        [TestCategory("Queen")]
        public void SpawnedQueenStartsFull()
        {
            Expect.AreEqual(1200, Carrier.maxIngredientCount, "storage");
            var enemy = Spawn(Queen, Faction.OfMechanoids, OpenCell()).GetComp<CompMechCarrier>();
            Expect.AreEqual(1200, enemy.IngredientCount, "steel of an enemy queen");
        }

        [Test]
        [TestCategory("Queen")]
        public void GestatedQueenIsCheapAndStartsEmpty()
        {
            RecipeDef recipe = DefDatabase<RecipeDef>.GetNamed("MQ_MilitorQueen");
            Expect.AreEqual(200f, recipe.ingredients.Single(i => i.filter.Allows(ThingDefOf.Steel)).GetBaseCount(), "steel in the recipe");

            Pawn mechanitor = SpawnMechanitor(OpenCell());
            CompMechCarrier Gestate(string recipeName)
            {
                var bill = new Bill_ProductionMech(DefDatabase<RecipeDef>.GetNamed(recipeName));
                AccessTools.Field(typeof(Bill_Mech), "boundPawn").SetValue(bill, mechanitor);
                var mech = (Pawn)bill.CreateProducts();
                GenSpawn.Spawn(mech, mechanitor.Position, Map);
                pawns.Add(mech);
                return mech.GetComp<CompMechCarrier>();
            }

            CompMechCarrier queen = Gestate("MQ_MilitorQueen");
            Expect.AreEqual(0, queen.IngredientCount, "steel after gestation");
            Expect.AreEqual(1200, queen.AmountToAutofill, "colonists fill her up");
            Expect.IsFalse(queen.CanSpawn.Accepted, "nothing to release yet");
            SetSteel(queen, 120);
            Expect.IsTrue(queen.CanSpawn.Accepted, "can release once filled: " + queen.CanSpawn.Reason);
            Expect.IsTrue(Gestate("Warqueen").IngredientCount > 0, "the vanilla war queen keeps her starting steel");
        }

        [Test]
        [TestCategory("Queen")]
        public void QueenCanBeGestatedAndResurrected()
        {
            RecipeDef recipe = DefDatabase<RecipeDef>.GetNamed("MQ_MilitorQueen");
            Expect.IsTrue(ThingDef.Named("LargeMechGestator").AllRecipes.Contains(recipe), "large mech gestator recipe");
            Expect.ReferencesAreEqual(DefDatabase<RecipeDef>.GetNamed("Warqueen").researchPrerequisite, recipe.researchPrerequisite, "research");
            Expect.IsTrue(DefDatabase<RecipeDef>.GetNamed("ResurrectUltraheavyMech").fixedIngredientFilter.Allows(Queen.race.race.corpseDef),
                "corpse can be resurrected");
        }

        [Test]
        [TestCategory("Queen")]
        public void QueenIsDrawnBiggerThanAWarQueen()
        {
            PawnKindDef warqueen = PawnKindDef.Named("Mech_Warqueen");
            Expect.AreEqual(warqueen.lifeStages.Count, Queen.lifeStages.Count, "life stages");
            for (int stage = 0; stage < Queen.lifeStages.Count; stage++)
            {
                Expect.IsTrue(Queen.lifeStages[stage].bodyGraphicData.drawSize.x > warqueen.lifeStages[stage].bodyGraphicData.drawSize.x,
                    "bigger in life stage " + stage);
            }
        }

        [Test]
        [TestCategory("Queen")]
        public void EnemyQueenDropsAPowerfocusChip()
        {
            IntVec3 cell = OpenCell();
            Pawn queen = Spawn(Queen, Faction.OfMechanoids, cell);
            queen.Kill(null);
            List<Thing> chips = Map.listerThings.ThingsOfDef(ThingDef.Named("PowerfocusChip")).ToList();
            int count = chips.Sum(chip => chip.stackCount);
            chips.ForEach(chip => chip.Destroy());
            Expect.AreEqual(1, count, "dropped powerfocus chips");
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

        [Test]
        [TestCategory("Queen")]
        public void QueenAppearsAsBoss()
        {
            PawnKindDef warqueen = PawnKindDef.Named("Mech_Warqueen");
            List<PawnGroupMaker> groups = FactionDefOf.Mechanoid.pawnGroupMakers;
            Expect.IsTrue(groups.Any(g => g.options.Any(o => o.kind == Queen)), "can be part of a raid");
            foreach (PawnGroupMaker group in groups)
            {
                Expect.AreEqual(group.options.Where(o => o.kind == warqueen).Sum(o => o.selectionWeight),
                    group.options.Where(o => o.kind == Queen).Sum(o => o.selectionWeight), "raid weight like the war queen");
            }

            Find.BossgroupManager.DebugResetDefeatedPawns();
            Expect.IsTrue(Find.BossgroupManager.ReservedByBossgroup(Queen), "kept out of early raids");

            List<BossGroupWave> waves = DefDatabase<BossgroupDef>.GetNamed("Warqueen").waves;
            string swapped = string.Join(",", waves.Select((wave, i) => (wave, i))
                .Where(w => w.wave.escorts.Any(e => e.kindDef == Queen)).Select(w => $"{w.i}:{w.wave.bossCount}"));
            Expect.AreEqual("3:1,6:1", swapped, "war queen waves with a swarm queen (wave:war queens)");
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
        [TestCategory("Texts")]
        public void TextsShowTheCost()
        {
            UseDifferentCosts();
            IntVec3 cell = OpenCell();
            Pawn queen = Spawn(Queen, Faction.OfPlayer, cell);
            SpawnMechanitor(cell).relations.AddDirectRelation(PawnRelationDefOf.Overseer, queen);
            var carrier = queen.GetComp<CompDistanceMechCarrier>();
            string Desc() => carrier.CompGetGizmosExtra().OfType<Command_Swarm>().Single(c => c.cooldownPercentGetter != null).defaultDesc;
            Expect.IsTrue(Desc().Contains("20-150"), "range on automatic: " + Desc());
            carrier.chosenKind = PawnKindDef.Named("Mech_WarUrchin");
            Expect.IsTrue(Desc().Contains("150") && !Desc().Contains("20-150"), "cost of the chosen mech: " + Desc());
            List<string> options = carrier.ChooseOptions().Select(o => o.Label).ToList();
            Expect.IsTrue(options[1].Contains("150") && options[3].Contains("40"), string.Join(", ", options));
        }

        private static PawnKindDef Diabolito => PawnKindDef.Named("MQ_Mech_Diabolito");
        private static PawnKindDef SwarmDiabolito => PawnKindDef.Named("MQ_Mech_SwarmDiabolito");

        [TestCase(1200, 1, 1080)]
        [TestCase(120, 1, 0)]
        [TestCase(119, 0, 119)]
        [TestCategory("Release", "Diabolito")]
        public void DiabolitosAreReleasedOneAtATime(int steel, int count, int left)
        {
            IntVec3 cell = OpenCell();
            Pawn queen = Spawn(Queen, Faction.OfPlayer, cell);
            SpawnMechanitor(cell).relations.AddDirectRelation(PawnRelationDefOf.Overseer, queen);
            var carrier = queen.GetComp<CompDistanceMechCarrier>();
            carrier.chosenKind = SwarmDiabolito;
            SetSteel(carrier, steel);
            string desc = carrier.CompGetGizmosExtra().OfType<Command_Swarm>().Single(c => c.cooldownPercentGetter != null).defaultDesc;
            Expect.AreEqual("MechCarrierDesc".Translate(1, SwarmDiabolito.labelPlural, SwarmDiabolito.label, 120, ThingDefOf.Steel.label).ToString(), desc, "button text");
            HashSet<Pawn> before = Map.mapPawns.AllPawnsSpawned.ToHashSet();
            carrier.TrySpawnPawns();
            List<Pawn> released = Map.mapPawns.AllPawnsSpawned.Where(p => !before.Contains(p)).ToList();
            pawns.AddRange(released);
            Expect.AreEqual(count, released.Count, "released mechs");
            Expect.IsTrue(released.All(p => p.kindDef == SwarmDiabolito), "released kind");
            Expect.AreEqual(left, carrier.IngredientCount, "steel left");
            Expect.AreEqual(3, Carrier.maxPawnsToSpawn, "shared limit is restored");
        }

        [Test]
        [TestCategory("Diabolito")]
        public void DiabolitoIsASmallDiabolus()
        {
            PawnKindDef diabolus = PawnKindDef.Named("Mech_Diabolus");
            PawnKindDef militor = PawnKindDef.Named("Mech_Militor");
            foreach (PawnKindDef kind in new[] { Diabolito, SwarmDiabolito })
            {
                for (int stage = 0; stage < diabolus.lifeStages.Count; stage++)
                {
                    GraphicData own = kind.lifeStages[stage].bodyGraphicData;
                    Expect.AreEqual(militor.lifeStages[stage].bodyGraphicData.drawSize, own.drawSize, kind + " is as big as a militor");
                    Expect.ReferencesAreEqual(diabolus.lifeStages[stage].bodyGraphicData.Graphic.MatSouth.mainTexture,
                        own.Graphic.MatSouth.mainTexture, kind + " looks like a diabolus");
                }
                Pawn pawn = Spawn(kind, Faction.OfPlayer, OpenCell());
                Expect.AreEqual("MQ_Gun_DiabolitoCannon", pawn.equipment.Primary?.def.defName, kind + " weapon");
                Expect.IsNull(pawn.GetComp<CompTurretGun>(), kind + " has no turret");
                Expect.IsTrue(kind.abilities.NullOrEmpty(), kind + " has no fire burst");
                Expect.AreEqual(2f, pawn.HealthScale, kind + " health scale");
                Expect.AreEqual(0.4f, pawn.GetStatValue(StatDefOf.ArmorRating_Sharp), kind + " sharp armour");
            }
            Expect.AreEqual(2f, Diabolito.race.GetStatValueAbstract(StatDefOf.BandwidthCost), "bandwidth");
        }

        [Test]
        [TestCategory("Diabolito")]
        public void DiabolitoIsANormalRaidMech()
        {
            PawnKindDef[] bosses = { PawnKindDef.Named("Mech_Warqueen"), PawnKindDef.Named("Mech_Diabolus") };
            List<PawnGroupMaker> groups = FactionDefOf.Mechanoid.pawnGroupMakers;
            float Weight(PawnGroupMaker group, PawnKindDef kind) => group.options.Where(o => o.kind == kind).Sum(o => o.selectionWeight);
            // Apex adds many mechs to the same groups.
            float expected = ModsConfig.IsActive(ApexMechanoids) ? 10f : 2f;
            foreach (PawnGroupMaker group in groups)
            {
                Expect.AreEqual(bosses.Any(b => Weight(group, b) > 0f) ? expected : 0f, Weight(group, Diabolito), "weight in a raid group");
                Expect.AreEqual(0f, Weight(group, SwarmDiabolito), "swarm version only comes from queens");
            }
            foreach (PawnKindDef boss in bosses)
            {
                Expect.IsTrue(groups.Any(g => Weight(g, boss) == 1f), boss + " keeps its place");
            }

            Find.BossgroupManager.DebugResetDefeatedPawns();
            Expect.IsFalse(Find.BossgroupManager.ReservedByBossgroup(Diabolito), "not held back like a boss");
            var parms = new PawnGroupMakerParms { groupKind = PawnGroupKindDefOf.Combat, faction = Faction.OfMechanoids, points = 400f };
            PawnGroupMaker mixed = groups.First(g => Weight(g, Diabolito) > 0f);
            Expect.IsTrue(PawnGroupMakerUtility.GetOptions(parms, FactionDefOf.Mechanoid, mixed.options, 400f, 400f, null)
                .Any(o => o.Option.kind == Diabolito), "affordable in a small raid");
        }

        [Test]
        [TestCategory("Diabolito")]
        public IEnumerator RaidingDiabolitoShootsColonists()
        {
            IntVec3 cell = OpenCell();
            Pawn mech = Spawn(Diabolito, Faction.OfMechanoids, cell - new IntVec3(6, 0, 0));
            Pawn colonist = Spawn(PawnKindDefOf.Colonist, Faction.OfPlayer, cell + new IntVec3(6, 0, 0));
            colonist.stances.stunner.StunFor(10000, null, false, false);
            LordMaker.MakeNewLord(Faction.OfMechanoids, new LordJob_AssaultColony(Faction.OfMechanoids), Map, new[] { mech });
            yield return new WaitUntilTimeout(() => colonist.Dead || colonist.health.hediffSet.hediffs.Any(h => h is Hediff_Injury), 2500);
            float distance = mech.Position.DistanceTo(colonist.PositionHeld);
            yield return NoExplosionLeft();
            ClearFires();
            Expect.IsTrue(distance > 5.9f, "hit by the cannon, not in melee: " + distance);
        }

        [Test]
        [TestCategory("Diabolito")]
        public void CannonLooksScaledDown()
        {
            ThingDef own = ThingDef.Named("MQ_Gun_DiabolitoCannon");
            ThingDef original = ThingDef.Named("Gun_HellsphereCannon");
            float scale = Diabolito.lifeStages[0].bodyGraphicData.drawSize.x / PawnKindDef.Named("Mech_Diabolus").lifeStages[0].bodyGraphicData.drawSize.x;
            Expect.IsTrue(Mathf.Abs(own.graphicData.drawSize.x / original.graphicData.drawSize.x - scale) < 0.01f, "weapon size " + own.graphicData.drawSize.x);
            // The beam narrows to a line when the cannon fires, so both show the same number of frames.
            float frames = BeamFrames(own), originalFrames = BeamFrames(original);
            Expect.IsTrue(originalFrames > 0f && Mathf.Abs(frames - originalFrames) < 0.1f, "beam frames " + frames + " instead of " + originalFrames);

            DamageDef damage = ThingDef.Named("MQ_Bullet_DiabolitoCannon").projectile.damageDef;
            Expect.AreEqual("MQ_SmallVaporize_Heatwave", damage.explosionCenterEffecter.defName, "blast effect");
            DamageDef vaporize = DefDatabase<DamageDef>.GetNamed("Vaporize");
            Expect.ReferencesAreEqual(vaporize.armorCategory, damage.armorCategory, "same armour type");
            // Of the shot, because it can differ from the one of the damage type.
            Expect.AreEqual(vaporize.defaultArmorPenetration, ThingDef.Named("MQ_Bullet_DiabolitoCannon").projectile.GetArmorPenetration(), "same armour penetration");
            Expect.AreEqual(vaporize.buildingDamageFactorImpassable, damage.buildingDamageFactorImpassable, "same damage to walls");
        }

        [Test]
        [TestCategory("Diabolito")]
        public void BeamStartsAtTheSmallCannon()
        {
            Pawn mech = Spawn(Diabolito, Faction.OfPlayer, OpenCell());
            VerbProperties verb = ThingDef.Named("MQ_Gun_DiabolitoCannon").Verbs.Single();
            float length = verb.aimingLineMoteFixedLength.Value;
            foreach (Vector3 direction in new[] { Vector3.right, Vector3.left, new Vector3(0.6f, 0f, 0.8f) })
            {
                // Attached like in Stance_Warmup.
                Vector3 end = mech.DrawPos + direction * length;
                IntVec3 cell = end.ToIntVec3();
                Mote beam = MoteMaker.MakeInteractionOverlay(verb.aimingLineMote, mech, new TargetInfo(cell, Map), Vector3.zero, end - cell.ToVector3Shifted());
                AccessTools.Method(beam.GetType(), "DrawAt").Invoke(beam, new object[] { beam.DrawPos, false });
                Vector3 half = direction * beam.linearScale.z / 2f;
                float start = Vector3.Dot(beam.exactPosition - half - mech.DrawPos, direction);
                float endError = (beam.exactPosition + half - end).MagnitudeHorizontal();
                beam.Destroy();
                // The texture shows nothing in about the first tenth.
                float visible = start + beam.linearScale.z * 0.1f;
                Expect.IsTrue(Mathf.Abs(visible - verb.aimingChargeMoteOffset) < 0.2f, direction + ": beam visible from " + visible);
                Expect.IsTrue(endError < 0.05f, direction + ": far end moved by " + endError);
            }
        }

        private static float BeamFrames(ThingDef gun)
        {
            VerbProperties verb = gun.Verbs.Single();
            ShaderParameter speed = verb.aimingLineMote.graphicData.shaderParameters
                .Single(p => (string)AccessTools.Field(typeof(ShaderParameter), "name").GetValue(p) == "_FramesPerSec");
            return ((Vector4)AccessTools.Field(typeof(ShaderParameter), "value").GetValue(speed)).x * verb.warmupTime;
        }

        [Test]
        [TestCategory("Defs")]
        public void DefsHaveNoConfigErrors()
        {
            // The game only reports them in dev mode.
            const string Prefix = "MQ_";
            IEnumerable<Def> defs = DefDatabase<ThingDef>.AllDefs.Cast<Def>().Concat(DefDatabase<PawnKindDef>.AllDefs).Concat(DefDatabase<RecipeDef>.AllDefs)
                .Concat(DefDatabase<DamageDef>.AllDefs).Concat(DefDatabase<EffecterDef>.AllDefs).Concat(DefDatabase<FleckDef>.AllDefs);
            Expect.AreEqual("", string.Join("\n", defs.Where(d => d.defName.StartsWith(Prefix)).SelectMany(d => d.ConfigErrors().Select(e => d + ": " + e))), "config errors");
        }

        [Test]
        [TestCategory("Diabolito")]
        public void DiabolitoCanBeGestatedAndResurrected()
        {
            RecipeDef recipe = DefDatabase<RecipeDef>.GetNamed("MQ_Diabolito");
            RecipeDef resurrect = DefDatabase<RecipeDef>.GetNamed("ResurrectLightMech");
            foreach (RecipeDef r in new[] { recipe, resurrect })
            {
                Expect.IsTrue(ThingDef.Named("MechGestator").AllRecipes.Contains(r), r + " in the small gestator");
                Expect.IsFalse(ThingDef.Named("LargeMechGestator").AllRecipes.Contains(r), r + " not in the large gestator");
            }
            Expect.ReferencesAreEqual(MechWeightClassDefOf.Light, Diabolito.race.race.mechWeightClass, "weight class, decides the recharger");
            Expect.AreEqual("StandardMechtech", recipe.researchPrerequisite.defName, "research");
            Expect.AreEqual(3, recipe.gestationCycles, "cycles");
            string cost = string.Join(",", recipe.ingredients.Select(i => i.filter.AllowedThingDefs.Single().defName + "=" + i.GetBaseCount()));
            Expect.AreEqual("Steel=100,Plasteel=75,ComponentIndustrial=4,SubcoreRegular=1", cost, "cost");
            Expect.IsTrue(resurrect.fixedIngredientFilter.Allows(Diabolito.race.race.corpseDef), "corpse can be resurrected");
            Expect.IsFalse(resurrect.fixedIngredientFilter.Allows(SwarmDiabolito.race.race.corpseDef), "not the swarm version");
            Expect.IsFalse(DefDatabase<RecipeDef>.GetNamed("ResurrectMediumMech").fixedIngredientFilter.Allows(Diabolito.race.race.corpseDef), "not as a medium mech");

            Pawn mechanitor = SpawnMechanitor(OpenCell());
            var bill = new Bill_ProductionMech(recipe);
            AccessTools.Field(typeof(Bill_Mech), "boundPawn").SetValue(bill, mechanitor);
            var mech = (Pawn)bill.CreateProducts();
            GenSpawn.Spawn(mech, mechanitor.Position, Map);
            pawns.Add(mech);
            Expect.ReferencesAreEqual(Diabolito, mech.kindDef, "gestated kind");
            Expect.ReferencesAreEqual(mechanitor, mech.GetOverseer(), "overseer");
        }

        [Test]
        [TestCategory("Diabolito")]
        public IEnumerator SwarmDiabolitoShootsByItself()
        {
            IntVec3 cell = OpenCell();
            Pawn mech = Spawn(SwarmDiabolito, Faction.OfPlayer, cell - new IntVec3(6, 0, 0));
            Pawn enemy = Spawn(PawnKindDef.Named("Mech_Lifter"), Faction.OfMechanoids, cell + new IntVec3(6, 0, 0));
            enemy.stances.stunner.StunFor(10000, null, false, false);
            yield return new WaitUntilTimeout(() => enemy.Dead || enemy.health.hediffSet.hediffs.Any(h => h is Hediff_Injury), 5000);
            float distance = mech.Position.DistanceTo(enemy.Position);
            yield return NoExplosionLeft();
            ClearFires();
            Expect.IsTrue(distance > 5.9f, "distance at the first hit: " + distance);
            Expect.IsFalse(mech.health.hediffSet.hediffs.Any(h => h is Hediff_Injury), "didn't hurt itself");
        }

        /// <summary>Explosions spread over several ticks and would hit the pawns of the next test.</summary>
        private static WaitUntilTimeout NoExplosionLeft() =>
            new WaitUntilTimeout(() => !Map.listerThings.ThingsOfDef(ThingDefOf.Explosion).Any(), 250);

        private static void ClearFires() => Map.listerThings.ThingsOfDef(ThingDefOf.Fire).ToList().ForEach(fire => fire.Destroy());

        [TestCase(0, true)]
        [TestCase(1, true)]
        [TestCase(2, false)]
        [TestCase(4, false)]
        [TestCategory("Diabolito")]
        public IEnumerator CannonOnlyHitsCloseToTheImpact(int distance, bool hit)
        {
            IntVec3 cell = OpenCell();
            Pawn target = Spawn(PawnKindDef.Named("Mech_Lifter"), Faction.OfMechanoids, cell + new IntVec3(distance, 0, 0));
            target.stances.stunner.StunFor(10000, null, false, false);
            Pawn shooter = Spawn(Diabolito, Faction.OfPlayer, cell - new IntVec3(7, 0, 0));
            shooter.stances.stunner.StunFor(10000, null, false, false);
            var shot = (Projectile)GenSpawn.Spawn(ThingDef.Named("MQ_Bullet_DiabolitoCannon"), cell, Map);
            Expect.AreEqual(50, shot.DamageAmount, "damage");
            shot.Launch(shooter, (cell - new IntVec3(7, 0, 0)).ToVector3Shifted(), cell, cell, ProjectileHitFlags.IntendedTarget);
            AccessTools.Method(typeof(Projectile_Explosive), "Impact").Invoke(shot, new object[] { null, false });
            yield return NoExplosionLeft();
            List<IntVec3> fires = Map.listerThings.ThingsOfDef(ThingDefOf.Fire).Select(f => f.Position).ToList();
            ClearFires();
            // The heat armour of mechs can deflect it, so a hit may leave no injury.
            bool damaged = target.Dead || target.mindState.lastHarmTick > 0;
            Expect.AreEqual(hit, damaged, "damaged at distance " + distance);
            Expect.IsTrue(fires.All(f => f.DistanceTo(cell) <= 1.9f), "fires stay in the blast");
        }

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

        private static Dictionary<string, float> Shares(float? distance)
        {
            const int Rolls = 4000;
            return Enumerable.Range(0, Rolls).Select(_ => Carrier.RandomSummon(distance).defName)
                .GroupBy(name => name).ToDictionary(g => g.Key, g => g.Count() / (float)Rolls);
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
        [TestCategory("Settings")]
        public void AutomaticSkipsMechsTurnedOffInTheSettings()
        {
            UseDifferentCosts();
            MilitorQueenSettings settings = MilitorQueenMod.Settings;
            PawnKindDef lifter = PawnKindDef.Named("Mech_Lifter");
            settings.SetAutomatic(lifter, false);
            Expect.AreEqual("Mech_WarUrchin,MQ_Mech_SwarmMilitor", string.Join(",", Shares(5f).Keys.OrderBy(n => n)), "lifter turned off");
            Expect.AreEqual(40, Carrier.LowestCost, "cheapest mech on automatic");

            IntVec3 cell = OpenCell();
            var enemy = Spawn(Queen, Faction.OfMechanoids, cell).GetComp<CompDistanceMechCarrier>();
            SetSteel(enemy, 39);
            Expect.IsFalse(enemy.CanSpawn.Accepted, "steel for the lifter only");

            Pawn queen = Spawn(Queen, Faction.OfPlayer, cell);
            SpawnMechanitor(cell).relations.AddDirectRelation(PawnRelationDefOf.Overseer, queen);
            var own = queen.GetComp<CompDistanceMechCarrier>();
            Command_Swarm Release() => own.CompGetGizmosExtra().OfType<Command_Swarm>().Single(c => c.cooldownPercentGetter != null);
            Expect.IsTrue(Release().defaultDesc.Contains("40-150"), "cost range: " + Release().defaultDesc);
            Expect.AreEqual(4, own.ChooseOptions().Count(), "the menu still offers every mech");
            own.chosenKind = lifter;
            Expect.ReferencesAreEqual(lifter, own.NextSummon(), "can still be chosen by hand");
            own.chosenKind = null;

            settings.SetAutomatic(PawnKindDef.Named("Mech_WarUrchin"), false);
            Expect.AreEqual("MechCarrierRelease".Translate(Militor.labelPlural).ToString(), Release().defaultLabel, "names the only mech left");
            settings.SetAutomatic(Militor, false);
            Expect.AreEqual(3, Shares(5f).Count, "all off counts as all on");
            settings.SetAutomatic(lifter, true);
            Expect.AreEqual("Mech_Lifter", string.Join(",", Shares(5f).Keys), "turned on again");
        }

        [Test]
        [TestCategory("Settings")]
        public void SettingsSurviveSavingAndLoading()
        {
            var saved = new MilitorQueenSettings();
            saved.SetAutomatic(Militor, false);
            saved.notAutomatic.Add("MechOfAnInactiveMod");
            string path = Path.GetTempFileName();
            try
            {
                Scribe.saver.InitSaving(path, "test");
                Scribe_Deep.Look(ref saved, "settings");
                Scribe.saver.FinalizeSaving();
                saved = null;
                Scribe.loader.InitLoading(path);
                Scribe_Deep.Look(ref saved, "settings");
                Scribe.loader.FinalizeLoading();
            }
            finally
            {
                File.Delete(path);
            }
            Expect.IsFalse(saved.IsAutomatic(Militor), "militor stays off");
            Expect.IsTrue(saved.IsAutomatic(PawnKindDef.Named("Mech_WarUrchin")), "others stay on");
            Expect.IsTrue(saved.notAutomatic.Contains("MechOfAnInactiveMod"), "mechs of inactive mods are remembered");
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

        [Test]
        [TestCategory("Millipede", "Scorchling")]
        public void EachKindOfRaidGroupExistsOnce()
        {
            foreach (RaidGroup type in new[] { RaidGroup.AllTypes, RaidGroup.Ranged, RaidGroup.Melee, RaidGroup.Militors })
            {
                Expect.AreEqual(1, FactionDefOf.Mechanoid.pawnGroupMakers.Count(g => TypeOf(g) == type), type + " groups");
            }
        }

        private static PawnKindDef Millipede => PawnKindDef.Named("MQ_Mech_Millipede");
        private static PawnKindDef SwarmMillipede => PawnKindDef.Named("MQ_Mech_SwarmMillipede");

        [Test]
        [TestCategory("Millipede")]
        public void MillipedeIsASmallCentipedeGunner()
        {
            PawnKindDef gunner = PawnKindDef.Named("Mech_CentipedeGunner");
            PawnKindDef militor = PawnKindDef.Named("Mech_Militor");
            foreach (PawnKindDef kind in new[] { Millipede, SwarmMillipede })
            {
                for (int stage = 0; stage < gunner.lifeStages.Count; stage++)
                {
                    GraphicData own = kind.lifeStages[stage].bodyGraphicData;
                    Expect.AreEqual(militor.lifeStages[stage].bodyGraphicData.drawSize, own.drawSize, kind + " is as big as a militor");
                    Expect.ReferencesAreEqual(gunner.lifeStages[stage].bodyGraphicData.Graphic.MatSouth.mainTexture,
                        own.Graphic.MatSouth.mainTexture, kind + " looks like a centipede gunner");
                }
            }
        }

        [Test]
        [TestCategory("Millipede")]
        public void MillipedeIsANormalRaidMech()
        {
            float weight = ModsConfig.IsActive(ApexMechanoids) ? 25f : 5f;
            foreach (PawnGroupMaker group in FactionDefOf.Mechanoid.pawnGroupMakers)
            {
                RaidGroup type = TypeOf(group);
                float expected = type == RaidGroup.AllTypes || type == RaidGroup.Ranged ? weight : type == RaidGroup.Militors ? 3f : 0f;
                Expect.AreEqual(expected, Weight(group, "MQ_Mech_Millipede"), "weight in the raid group " + type);
                Expect.AreEqual(0f, Weight(group, "MQ_Mech_SwarmMillipede"), "swarm version only comes from queens");
            }
        }

        [Test]
        [TestCategory("Millipede")]
        public void MillipedeCanBeGestatedAndResurrected()
        {
            RecipeDef recipe = DefDatabase<RecipeDef>.GetNamed("MQ_Millipede");
            Expect.AreEqual("StandardMechtech", recipe.researchPrerequisite.defName, "research");
            Expect.AreEqual(2, recipe.gestationCycles, "cycles");
            Expect.AreEqual("Steel=100,Plasteel=40,ComponentIndustrial=3,SubcoreRegular=1",
                string.Join(",", recipe.ingredients.Select(i => i.filter.AllowedThingDefs.Single().defName + "=" + i.GetBaseCount())), "cost");
            RecipeDef resurrect = DefDatabase<RecipeDef>.GetNamed("ResurrectLightMech");
            Expect.IsTrue(ThingDef.Named("MechGestator").AllRecipes.Contains(DefDatabase<RecipeDef>.GetNamed("MQ_Millipede")), "in the small gestator");
            Expect.ReferencesAreEqual(MechWeightClassDefOf.Light, Millipede.race.race.mechWeightClass, "weight class");
            Expect.IsTrue(resurrect.fixedIngredientFilter.Allows(Millipede.race.race.corpseDef), "corpse can be resurrected");
            Expect.IsFalse(resurrect.fixedIngredientFilter.Allows(SwarmMillipede.race.race.corpseDef), "not the swarm version");
        }

        [Test]
        [TestCategory("Millipede")]
        public IEnumerator SwarmMillipedeShootsByItself()
        {
            IntVec3 cell = OpenCell();
            Pawn mech = Spawn(SwarmMillipede, Faction.OfPlayer, cell - new IntVec3(6, 0, 0));
            Expect.AreEqual("MQ_Gun_Nanogun", mech.equipment.Primary?.def.defName, "weapon");
            Pawn enemy = Spawn(PawnKindDef.Named("Mech_Lifter"), Faction.OfMechanoids, cell + new IntVec3(6, 0, 0));
            enemy.stances.stunner.StunFor(10000, null, false, false);
            yield return new WaitUntilTimeout(() => enemy.Dead || enemy.health.hediffSet.hediffs.Any(h => h is Hediff_Injury), 5000);
            Expect.IsTrue(mech.Position.DistanceTo(enemy.PositionHeld) > 3f, "shot from a distance");
        }

        private static PawnKindDef Scorchling => PawnKindDef.Named("MQ_Mech_Scorchling");
        private static PawnKindDef SwarmScorchling => PawnKindDef.Named("MQ_Mech_SwarmScorchling");

        [Test]
        [TestCategory("Scorchling")]
        public void ScorchlingIsAMilitorWithAPlasmaKnife()
        {
            PawnKindDef militor = PawnKindDef.Named("Mech_Militor");
            foreach (PawnKindDef kind in new[] { Scorchling, SwarmScorchling })
            {
                for (int stage = 0; stage < militor.lifeStages.Count; stage++)
                {
                    GraphicData own = kind.lifeStages[stage].bodyGraphicData;
                    Expect.AreEqual(militor.lifeStages[stage].bodyGraphicData.drawSize, own.drawSize, kind + " is as big as a militor");
                    Expect.ReferencesAreEqual(militor.lifeStages[stage].bodyGraphicData.Graphic.MatSouth.mainTexture,
                        own.Graphic.MatSouth.mainTexture, kind + " looks like a militor");
                }
                Pawn mech = Spawn(kind, Faction.OfPlayer, OpenCell());
                ThingWithComps knife = mech.equipment.Primary;
                Expect.AreEqual("MQ_MeleeWeapon_PlasmaKnife", knife?.def.defName, kind + " weapon");
                Expect.IsTrue(knife.Graphic.MatSingle.mainTexture is Texture tex && tex != BaseContent.BadTex, "knife texture exists");
            }
            Expect.IsFalse(DefDatabase<RecipeDef>.AllDefs.Any(r => r.products.Any(p => p.thingDef.defName == "MQ_MeleeWeapon_PlasmaKnife")), "knife can't be crafted");
            Summon summon = Carrier.summons.Single(s => s.pawnKind == SwarmScorchling);
            Expect.AreEqual("MQ_Melee", summon.distanceClass.defName, "class");
            Expect.AreEqual(50, Carrier.CostOf(summon), "cost");
        }

        [Test]
        [TestCategory("Scorchling")]
        public void ScorchlingIsANormalRaidMech()
        {
            float weight = ModsConfig.IsActive(ApexMechanoids) ? 25f : 5f;
            foreach (PawnGroupMaker group in FactionDefOf.Mechanoid.pawnGroupMakers)
            {
                RaidGroup type = TypeOf(group);
                float expected = type == RaidGroup.AllTypes || type == RaidGroup.Melee ? weight : type == RaidGroup.Militors ? 5f : 0f;
                Expect.AreEqual(expected, Weight(group, "MQ_Mech_Scorchling"), "weight in the raid group " + type);
                Expect.AreEqual(0f, Weight(group, "MQ_Mech_SwarmScorchling"), "swarm version only comes from queens");
            }
        }

        [Test]
        [TestCategory("Scorchling")]
        public void ScorchlingCanBeGestatedAndResurrected()
        {
            RecipeDef recipe = DefDatabase<RecipeDef>.GetNamed("MQ_Scorchling");
            Expect.AreEqual("BasicMechtech", recipe.researchPrerequisite.defName, "research");
            Expect.AreEqual("Steel=70,Plasteel=10,ComponentIndustrial=3,SubcoreBasic=1",
                string.Join(",", recipe.ingredients.Select(i => i.filter.AllowedThingDefs.Single().defName + "=" + i.GetBaseCount())), "cost");
            Expect.IsTrue(ThingDef.Named("MechGestator").AllRecipes.Contains(recipe), "in the small gestator");
            RecipeDef resurrect = DefDatabase<RecipeDef>.GetNamed("ResurrectLightMech");
            Expect.IsTrue(resurrect.fixedIngredientFilter.Allows(Scorchling.race.race.corpseDef), "corpse can be resurrected");
            Expect.IsFalse(resurrect.fixedIngredientFilter.Allows(SwarmScorchling.race.race.corpseDef), "not the swarm version");
        }

        [Test]
        [TestCategory("Scorchling")]
        public IEnumerator SwarmScorchlingFightsInMelee() => FightsAtItsRange("MQ_Mech_SwarmScorchling", false, "MQ_MeleeWeapon_PlasmaKnife");

        [Test]
        [TestCategory("Scorchling")]
        public void ShieldStopsShotsButNotBlades()
        {
            foreach (PawnKindDef kind in new[] { Scorchling, SwarmScorchling })
            {
                Pawn mech = Spawn(kind, Faction.OfPlayer, OpenCell());
                CompShield shield = mech.GetComp<CompShield>();
                AccessTools.Field(typeof(CompShield), "energy").SetValue(shield, 0.5f);
                bool Hurt() => mech.health.hediffSet.hediffs.Any(h => h is Hediff_Injury || h is Hediff_MissingPart);
                mech.TakeDamage(new DamageInfo(DamageDefOf.Bullet, 10f, 1f));
                Expect.IsFalse(Hurt(), kind + " shield stops the first bullet");
                Expect.IsTrue(shield.ShieldState == ShieldState.Active, kind + " shield holds");
                mech.TakeDamage(new DamageInfo(DamageDefOf.Bullet, 10f, 1f));
                Expect.IsFalse(shield.ShieldState == ShieldState.Active, kind + " shield breaks at about 15 damage");
                mech.TakeDamage(new DamageInfo(DamageDefOf.Cut, 10f, 1f));
                Expect.IsTrue(Hurt(), kind + " blades get through");
            }
        }

        /// <summary>Real hits of the knife on fresh targets: always cut and burned, rarely on fire.</summary>
        [Test]
        [TestCategory("Scorchling")]
        public void KnifeCutsBurnsAndRarelyIgnites()
        {
            const int Hits = 400;
            IntVec3 cell = OpenCell();
            Pawn mech = Spawn(Scorchling, Faction.OfMechanoids, cell);
            Verb verb = mech.equipment.PrimaryEq.AllVerbs.First(v => v.IsMeleeAttack);
            var apply = AccessTools.Method(typeof(Verb_MeleeAttackDamage), "ApplyMeleeDamageToTarget");
            Pawn target = Spawn(PawnKindDefOf.Colonist, Faction.OfAncients, cell + IntVec3.East);
            int cut = 0, burned = 0, ignited = 0;
            for (int i = 0; i < Hits; i++)
            {
                target.apparel.DestroyAll();
                target.health.Reset();
                target.GetAttachment(ThingDefOf.Fire)?.Destroy();
                apply.Invoke(verb, new object[] { (LocalTargetInfo)target });
                List<Hediff> hediffs = target.health.hediffSet.hediffs;
                if (hediffs.Any(h => h.def.defName == "Cut" || h.def.defName == "Stab" || h is Hediff_MissingPart)) cut++;
                if (hediffs.Any(h => h.def.defName == "Burn" || h is Hediff_MissingPart)) burned++;
                if (target.HasAttachment(ThingDefOf.Fire)) ignited++;
                if (target.Dead)
                {
                    target.Corpse?.Destroy();
                    target = Spawn(PawnKindDefOf.Colonist, Faction.OfAncients, cell + IntVec3.East);
                }
            }
            Log.Message($"KNIFE {Hits} hits: {cut} cut, {burned} burned, {ignited} ignited");
            Expect.IsTrue(cut > 0.95f * Hits, "cut: " + cut);
            Expect.IsTrue(burned > 0.9f * Hits, "burned: " + burned);
            Expect.IsTrue(ignited > 0 && ignited < 0.2f * Hits, "ignited: " + ignited);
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

        [TestCase("MQ_Mech_SwarmSickle", false)]
        [TestCase("MQ_Mech_SwarmFootman", true)]
        [LoadIfModsActive(MoreLightMechs)]
        [TestCategory("Summons", "MoreLightMechs")]
        public IEnumerator SummonFightsAtItsRange(string kind, bool ranged) => FightsAtItsRange(kind, ranged, ranged ? "Gun_NeedleLauncher" : null);

        [Test]
        [LoadIfModsActive(RimsenalSpacer)]
        [TestCategory("Summons", "RimsenalSpacer")]
        public IEnumerator PsiloidFightsInMelee() => FightsAtItsRange("MQ_Mech_SwarmPsiloid", false, "MeleeWeapon_StunProd");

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

        [Test]
        [TestCategory("Texts")]
        public void ReleaseButtonNamesNoSingleKindWhenThereAreSeveral()
        {
            Pawn overseer = SpawnMechanitor(OpenCell());
            Pawn queen = Spawn(Queen, Faction.OfPlayer, overseer.Position);
            overseer.relations.AddDirectRelation(PawnRelationDefOf.Overseer, queen);
            string Label() => queen.GetComp<CompMechCarrier>().CompGetGizmosExtra().OfType<Command_Swarm>().Single(c => c.cooldownPercentGetter != null).defaultLabel;

            Carrier.summons = originalSummons.Where(s => s.pawnKind == Militor).ToList();
            Expect.AreEqual("MechCarrierRelease".Translate(Militor.labelPlural).ToString(), Label(), "only militors");
            UseSeparateRanges();
            Expect.AreEqual("MQ_ReleaseSwarm".Translate().ToString(), Label(), "several summons");
            queen.GetComp<CompDistanceMechCarrier>().chosenKind = Militor;
            Expect.AreEqual("MechCarrierRelease".Translate(Militor.labelPlural).ToString(), Label(), "chosen militors");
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
        [TestCategory("Queen")]
        public void QueenHasHerOwnMask()
        {
            PawnKindDef warQueen = PawnKindDef.Named("Mech_Warqueen");
            for (int stage = 0; stage < Queen.lifeStages.Count; stage++)
            {
                Graphic own = Queen.lifeStages[stage].bodyGraphicData.Graphic;
                Graphic vanilla = warQueen.lifeStages[stage].bodyGraphicData.Graphic;
                foreach (Rot4 side in new[] { Rot4.North, Rot4.East, Rot4.South })
                {
                    string path = Queen.lifeStages[stage].bodyGraphicData.maskPath + "_" + side.ToStringWord().ToLowerInvariant();
                    var expected = ContentFinder<Texture2D>.Get(path, false);
                    Expect.IsTrue(expected != null, path + " exists");
                    Expect.ReferencesAreEqual(expected, own.MatAt(side).GetMaskTexture(), path + " is used");
                    Expect.ReferencesAreEqual(vanilla.MatAt(side).mainTexture, own.MatAt(side).mainTexture, "same body as the war queen");
                    Expect.IsFalse(expected == vanilla.MatAt(side).GetMaskTexture(), "mask differs from the war queen's");
                }
            }
        }

        [Test]
        [TestCategory("Queen")]
        public void MaskFitsTheActiveWarQueenTexture()
        {
            ModContentPack mod = Queen.modContentPack;
            List<string> masks = ModContentPack.GetAllFilesForMod(mod, "Textures")
                .Where(file => file.Key.Contains("MQ_MechMilitorQueen_"))
                .Select(file => file.Value.FullName.Replace('\\', '/')).ToList();
            Expect.AreEqual(3, masks.Count, "one mask per side");
            bool retexture = ModsConfig.IsActive("EL.BiotechMechRT");
            Expect.IsTrue(masks.All(file => file.Contains("/Mods/BiotechMechRetexture/") == retexture), string.Join(", ", masks));
        }

        [Test]
        [TestCategory("Texts")]
        public void ButtonsShowTheReleasedMechs()
        {
            Pawn overseer = SpawnMechanitor(OpenCell());
            Pawn queen = Spawn(Queen, Faction.OfPlayer, overseer.Position);
            overseer.relations.AddDirectRelation(PawnRelationDefOf.Overseer, queen);
            var carrier = queen.GetComp<CompDistanceMechCarrier>();
            string Name(PawnKindDef kind) => kind.defName.Replace("MQ_Mech_Swarm", "");
            PawnKindDef diabolito = PawnKindDef.Named("MQ_Mech_SwarmDiabolito");
            Command_Swarm Release() => carrier.CompGetGizmosExtra().OfType<Command_Swarm>().Single(c => c.cooldownPercentGetter != null);
            Command_Action Menu() => carrier.CompGetGizmosExtra().OfType<Command_Action>()
                .SingleOrDefault(c => c.defaultDesc == "MQ_ChooseSwarmDesc".Translate());
            string Mechs(Command_Action button) => string.Join(",", ((Command_Swarm)button).mechs.Select(Name));

            Expect.IsTrue(Carrier.summons.All(s => s.pawnKind.race.uiIcon != null && s.pawnKind.race.uiIcon != BaseContent.BadTex), "icons exist");
            const string automatic = "Scorchling,Millipede,Militor";
            Expect.AreEqual(automatic, Mechs(Release()), "release button on automatic (left, right, front)");
            Expect.AreEqual(automatic, Mechs(Menu()), "menu button on automatic");
            foreach (PawnKindDef kind in Carrier.summons.Select(s => s.pawnKind))
            {
                carrier.chosenKind = kind;
                string shown = kind == diabolito ? Name(kind) : $"{Name(kind)},{Name(kind)},{Name(kind)}";
                Expect.AreEqual(shown, Mechs(Release()), "release button with a chosen mech");
                Expect.IsFalse(Menu() is Command_Swarm, "menu button shows the chosen mech once");
                Expect.ReferencesAreEqual(kind.race.uiIcon, Menu().icon, "menu button icon");
            }
            carrier.chosenKind = null;
            Carrier.summons = Carrier.summons.Where(s => s.pawnKind == Militor).ToList();
            Expect.IsTrue(Menu() == null, "no menu button without a choice");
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

        [Test]
        [TestCategory("Texts")]
        public void GermanTranslatesEveryKeyedText()
        {
            string root = LoadedModManager.RunningModsListForReading.First(m => m.PackageId.StartsWith("adherry.swarmqueen")).RootDir;
            string Keys(string language) => string.Join(",", Directory.GetFiles(Path.Combine(root, "Languages", language, "Keyed"), "*.xml")
                .SelectMany(file => XDocument.Load(file).Root.Elements()).Select(e => e.Name.LocalName).OrderBy(n => n));
            Expect.AreEqual(Keys("English"), Keys("German (Deutsch)"), "keyed translations");
        }

        [Test]
        [TestCategory("Texts")]
        public void GermanTranslatesEveryDefText()
        {
            ModContentPack content = LoadedModManager.RunningModsListForReading.First(m => m.PackageId.StartsWith("adherry.swarmqueen"));
            var texts = new HashSet<string>();
            foreach (Type defType in GenDefDatabase.AllDefTypesWithDatabases())
            {
                DefInjectionUtility.ForEachPossibleDefInjection(defType,
                    (suggestedPath, _, isCollection, text, _, allowed, _, field, def) =>
                    {
                        if (!isCollection && allowed && DefInjectionUtility.ShouldCheckMissingInjection(text, field, def))
                        {
                            // Folders of def types from mods need the namespace.
                            texts.Add(GenTypes.GetTypeNameWithoutIgnoredNamespaces(defType) + "/" + suggestedPath);
                        }
                    }, content.ModMetaData);
            }
            Expect.IsTrue(texts.Contains("ThingDef/MQ_Mech_MilitorQueen.label"), "the search should find the texts of this mod");
            HashSet<string> translated = content.foldersToLoadDescendingOrder
                .Select(folder => Path.Combine(folder, "Languages", "German (Deutsch)", "DefInjected"))
                .Where(Directory.Exists).Distinct().SelectMany(Directory.GetDirectories)
                .SelectMany(folder => Directory.GetFiles(folder, "*.xml")
                    .SelectMany(file => XDocument.Load(file).Root.Elements())
                    .Select(element => Path.GetFileName(folder) + "/" + element.Name.LocalName))
                .ToHashSet();
            Expect.AreEqual("", string.Join(", ", texts.Except(translated).Select(t => "missing " + t)
                .Concat(translated.Except(texts).Select(t => "unknown " + t))), "def translations");
        }
    }

    internal static class CellRectExtensions
    {
        public static bool InBoundsLocal(this CellRect rect, Map map) => rect.Cells.All(c => c.InBounds(map));
    }
}
