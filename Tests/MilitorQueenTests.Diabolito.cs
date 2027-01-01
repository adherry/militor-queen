using System.Collections;
using System.Collections.Generic;
using System.Linq;
using DevTools.Testing;
using HarmonyLib;
using RimWorld;
using UnityEngine;
using Verse;
using Verse.AI.Group;

namespace MilitorQueen.Tests
{
    public partial class MilitorQueenTests
    {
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
    }
}
