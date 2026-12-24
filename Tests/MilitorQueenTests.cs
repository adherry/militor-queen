using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Xml.Linq;
using DevTools.Testing;
using HarmonyLib;
using RimWorld;
using Verse;
using Verse.AI.Group;

namespace MilitorQueen.Tests
{
    [TestFixture(TestType.Playing)]
    public class MilitorQueenTests
    {
        private readonly List<Pawn> pawns = new List<Pawn>();

        private static Map Map => Find.CurrentMap;
        private static PawnKindDef Queen => PawnKindDef.Named("MQ_Mech_MilitorQueen");
        private static PawnKindDef Militor => PawnKindDef.Named("MQ_Mech_SwarmMilitor");

        [TearDown]
        public void TearDown()
        {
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

        /// <summary>Lets a player queen release its militors.</summary>
        private List<Pawn> Release(IntVec3 cell, out CompMechCarrier carrier)
        {
            HashSet<Pawn> before = Map.mapPawns.AllPawnsSpawned.ToHashSet();
            carrier = Spawn(Queen, Faction.OfPlayer, cell).GetComp<CompMechCarrier>();
            carrier.TrySpawnPawns();
            List<Pawn> released = Map.mapPawns.AllPawnsSpawned.Where(p => p.kindDef != Queen && !before.Contains(p)).ToList();
            pawns.AddRange(released);
            return released;
        }

        [Test]
        public void QueenReleasesArmedMilitorsForSteel()
        {
            List<Pawn> released = Release(OpenCell(), out CompMechCarrier carrier);
            Expect.AreEqual(3, released.Count, "militors per release");
            Expect.AreEqual(600 - 3 * 50, carrier.IngredientCount, "steel left");
            foreach (Pawn pawn in released)
            {
                Expect.ReferencesAreEqual(Militor, pawn.kindDef, "released kind");
                Expect.ReferencesAreEqual(Faction.OfPlayer, pawn.Faction, "faction of the queen");
                Expect.IsTrue(pawn.equipment.Primary?.def.weaponTags.Contains("MechanoidGunShortRange") == true, "has a militor gun");
            }
        }

        [Test]
        public void MilitorHasTheBehaviourOfAnUrchin()
        {
            ThingDef urchin = ThingDef.Named("Mech_WarUrchin");
            Expect.ReferencesAreEqual(urchin.race.thinkTreeMain, Militor.race.race.thinkTreeMain, "main think tree");
            Expect.ReferencesAreEqual(urchin.race.thinkTreeConstant, Militor.race.race.thinkTreeConstant, "constant think tree");
            Expect.AreEqual(Comps(urchin), Comps(Militor.race), "comps");

            Pawn militor = Release(OpenCell(), out _).First();
            Pawn vanilla = Spawn(PawnKindDef.Named("Mech_WarUrchin"), Faction.OfPlayer, militor.Position);
            Expect.IsNull(militor.OverseerSubject, "needs no overseer");
            Expect.AreEqual(Needs(vanilla), Needs(militor), "needs");
        }

        private static string Comps(ThingDef def) => string.Join(",", def.comps.Select(c => c.compClass.Name).OrderBy(n => n));

        private static string Needs(Pawn pawn) => string.Join(",", pawn.needs.AllNeeds.Select(n => n.def.defName).OrderBy(n => n));

        [Test]
        public IEnumerator MilitorsAttackAnEnemyByThemselves()
        {
            IntVec3 cell = OpenCell();
            List<Pawn> released = Release(cell, out _);
            Pawn enemy = Spawn(PawnKindDef.Named("Mech_Lifter"), Faction.OfMechanoids, cell + new IntVec3(6, 0, 0));
            // Any error a job logs on the way fails the test.
            yield return new WaitUntilTimeout(() => enemy.Dead || enemy.health.hediffSet.hediffs.Any(h => h is Hediff_Injury), 2500);
            Expect.IsTrue(released.Any(p => p.mindState.enemyTarget == enemy) || enemy.Dead, "a militor targeted the enemy");
        }

        [Test]
        public IEnumerator MilitorDiesWithItsPowerCell()
        {
            Pawn militor = Release(OpenCell(), out _).First();
            AccessTools.Field(typeof(CompMechPowerCell), "powerTicksLeft").SetValue(militor.GetComp<CompMechPowerCell>(), 5);
            yield return new WaitUntilTimeout(() => militor.Dead, 250);
        }

        [Test]
        public void QueenCanBeGestatedAndResurrected()
        {
            RecipeDef recipe = DefDatabase<RecipeDef>.GetNamed("MQ_MilitorQueen");
            Expect.IsTrue(ThingDef.Named("LargeMechGestator").AllRecipes.Contains(recipe), "large mech gestator recipe");
            Expect.ReferencesAreEqual(DefDatabase<RecipeDef>.GetNamed("Warqueen").researchPrerequisite, recipe.researchPrerequisite, "research");
            Expect.IsTrue(DefDatabase<RecipeDef>.GetNamed("ResurrectUltraheavyMech").fixedIngredientFilter.Allows(Queen.race.race.corpseDef),
                "corpse can be resurrected");
        }

        [Test]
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
        [TestCase("Mech_Warqueen", "Mech_WarUrchin")]
        [TestCase("MQ_Mech_MilitorQueen", "MQ_Mech_SwarmMilitor")]
        public IEnumerator RaidingQueenReleasesItsMechs(string queenKind, string releasedKind)
        {
            Find.TickManager.CurTimeSpeed = TimeSpeed.Ultrafast;
            PawnKindDef released = PawnKindDef.Named(releasedKind);
            IntVec3 cell = OpenCell();
            Pawn queen = Spawn(PawnKindDef.Named(queenKind), Faction.OfMechanoids, cell);
            Spawn(PawnKindDefOf.Colonist, Faction.OfPlayer, cell + new IntVec3(6, 0, 0));
            LordMaker.MakeNewLord(Faction.OfMechanoids, new LordJob_AssaultColony(Faction.OfMechanoids), Map, new[] { queen });
            yield return new WaitUntilTimeout(() => Map.mapPawns.AllPawnsSpawned.Any(p => p.kindDef == released), 1200);
            pawns.AddRange(Map.mapPawns.AllPawnsSpawned.Where(p => p.kindDef == released));
        }

        [Test]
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
            Expect.AreEqual("3:1,6:1", swapped, "war queen waves with a militor queen (wave:war queens)");
        }

        [Test]
        public void GermanTranslatesEveryDefText()
        {
            ModContentPack content = LoadedModManager.RunningModsListForReading.First(m => m.PackageId.StartsWith("adherry.militorqueen"));
            var texts = new HashSet<string>();
            foreach (Type defType in GenDefDatabase.AllDefTypesWithDatabases())
            {
                DefInjectionUtility.ForEachPossibleDefInjection(defType,
                    (suggestedPath, _, isCollection, text, _, allowed, _, field, def) =>
                    {
                        if (!isCollection && allowed && DefInjectionUtility.ShouldCheckMissingInjection(text, field, def))
                        {
                            texts.Add(defType.Name + "/" + suggestedPath);
                        }
                    }, content.ModMetaData);
            }
            Expect.IsTrue(texts.Contains("ThingDef/MQ_Mech_MilitorQueen.label"), "the search should find the texts of this mod");
            HashSet<string> translated = Directory.GetDirectories(Path.Combine(content.RootDir, "Languages", "German (Deutsch)", "DefInjected"))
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
