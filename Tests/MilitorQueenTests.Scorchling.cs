using System.Collections;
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
            Summon summon = Carrier.summons.Single(s => s.pawnKind == SwarmScorchling);
            Expect.AreEqual("MQ_Melee", summon.distanceClass.defName, "class");
            Expect.AreEqual(50, Carrier.CostOf(summon), "cost");
        }

        [Test]
        [TestCategory("Scorchling")]
        public void PlasmaKnifeIsCraftedAtTheMachiningTable()
        {
            ThingDef knife = ThingDef.Named("MQ_MeleeWeapon_PlasmaKnifeColonist");
            RecipeDef recipe = DefDatabase<RecipeDef>.AllDefs.Single(r => r.products.Any(p => p.thingDef == knife));
            Expect.AreEqual("TableMachining", string.Join(",", recipe.AllRecipeUsers.Select(u => u.defName)), "workbench");
            Expect.AreEqual("Machining,MicroelectronicsBasics",
                string.Join(",", recipe.researchPrerequisites.Select(r => r.defName).OrderBy(n => n)), "research");
            Expect.IsTrue(recipe.researchPrerequisite == null, "no other research");
            ThingDef mechKnife = ThingDef.Named("MQ_MeleeWeapon_PlasmaKnife");
            Expect.IsFalse(DefDatabase<RecipeDef>.AllDefs.Any(r => r.products.Any(p => p.thingDef == mechKnife)), "the scorchling's knife can't be crafted");
            Expect.IsTrue(knife.tools[0].cooldownTime < mechKnife.tools[0].cooldownTime, "faster than the scorchling's knife");
        }

        [Test]
        [TestCategory("Scorchling")]
        public void OnlyColonistsDropThePlasmaKnife()
        {
            ThingDef knife = ThingDef.Named("MQ_MeleeWeapon_PlasmaKnifeColonist");
            int OnMap() => Map.listerThings.AllThings.Count(t => t.def == knife || t.def.defName == "MQ_MeleeWeapon_PlasmaKnife");
            int before = OnMap();
            foreach (PawnKindDef kind in new[] { Scorchling, SwarmScorchling })
            {
                Spawn(kind, Faction.OfPlayer, OpenCell()).Kill(null);
                Expect.AreEqual(before, OnMap(), kind + " drops no knife");
            }

            Pawn colonist = Spawn(PawnKindDefOf.Colonist, Faction.OfPlayer, OpenCell());
            colonist.equipment.DestroyAllEquipment();
            colonist.equipment.AddEquipment((ThingWithComps)ThingMaker.MakeThing(knife));
            Expect.IsTrue(colonist.equipment.TryDropEquipment(colonist.equipment.Primary, out ThingWithComps dropped, colonist.Position), "dropped");
            Expect.IsTrue(dropped != null && dropped.Spawned, "knife survives the drop");
            dropped.Destroy();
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
    }
}
