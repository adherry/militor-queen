using System.Collections.Generic;
using System.Linq;
using DevTools.Testing;
using HarmonyLib;
using RimWorld;
using UnityEngine;
using Verse;

namespace MilitorQueen.Tests
{
    public partial class MilitorQueenTests
    {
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
    }
}
