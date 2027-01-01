using System.Collections;
using System.Linq;
using DevTools.Testing;
using RimWorld;
using Verse;

namespace MilitorQueen.Tests
{
    public partial class MilitorQueenTests
    {
        [Test]
        [TestCategory("Millipede", "Scorchling")]
        public void EachKindOfRaidGroupExistsOnce()
        {
            foreach (RaidGroup type in new[] { RaidGroup.AllTypes, RaidGroup.Ranged, RaidGroup.Melee, RaidGroup.Militors })
            {
                Expect.AreEqual(1, FactionDefOf.Mechanoid.pawnGroupMakers.Count(g => TypeOf(g) == type), type + " groups");
            }
        }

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
    }
}
