using System.Collections.Generic;
using System.Linq;
using RimWorld;
using Verse;

namespace MilitorQueen
{
    public class Summon
    {
        public PawnKindDef pawnKind;
        public DistanceClassDef distanceClass;

        /// <summary>Ingredients per mech, costPerPawn of the carrier if not set.</summary>
        public int? cost;

        /// <summary>Most mechs per release, maxPawnsToSpawn of the carrier if not set.</summary>
        public int? maxCount;
    }

    /// <summary>A mech carrier that picks what it releases by the distance to the enemy.</summary>
    public class CompProperties_DistanceMechCarrier : CompProperties_MechCarrier
    {
        public List<Summon> summons = new List<Summon>();

        public CompProperties_DistanceMechCarrier()
        {
            compClass = typeof(CompDistanceMechCarrier);
        }

        public int CostOf(Summon summon) => summon.cost ?? costPerPawn;

        public int CostOf(PawnKindDef kind)
        {
            Summon summon = summons.FirstOrDefault(s => s.pawnKind == kind);
            return summon == null ? costPerPawn : CostOf(summon);
        }

        /// <summary>The most mechs of this kind in one release.</summary>
        public int MaxCountOf(PawnKindDef kind) => summons.FirstOrDefault(s => s.pawnKind == kind)?.maxCount ?? maxPawnsToSpawn;

        /// <summary>Steel for a full release, even if she stores less.</summary>
        public int WaveCostOf(PawnKindDef kind) => CostOf(kind) * MaxCountOf(kind);

        /// <summary>The name of the mech as she releases it: plural, unless only one comes at once.</summary>
        public string NameOf(PawnKindDef kind) => MaxCountOf(kind) == 1 ? kind.label : kind.labelPlural;

        /// <summary>A full release for lists, e.g. "3x Swarm militors (120 steel)".</summary>
        public string WaveLabelOf(PawnKindDef kind) => $"{MaxCountOf(kind)}x {NameOf(kind).CapitalizeFirst()} ({WaveCostOf(kind)} {fixedIngredient.label})";

        /// <summary>What automatic may pick by the mod settings. All of them if the settings leave none.</summary>
        public List<Summon> AutomaticSummons
        {
            get
            {
                List<Summon> automatic = summons.Where(s => MilitorQueenMod.Settings.IsAutomatic(s.pawnKind)).ToList();
                return automatic.Count > 0 ? automatic : summons;
            }
        }

        /// <summary>The cheapest mech on automatic.</summary>
        public int LowestCost => summons.Count == 0 ? costPerPawn : AutomaticSummons.Min(CostOf);

        /// <summary>
        /// Only classes that have a mech take part, so the others share the chance of an empty class. Mechs that cost more
        /// than what is stored are left out, unless that leaves none.
        /// </summary>
        public PawnKindDef RandomSummon(float? distance, int stored = int.MaxValue)
        {
            List<Summon> automatic = AutomaticSummons;
            List<Summon> affordable = automatic.Where(s => CostOf(s) <= stored).ToList();
            if (affordable.Count == 0)
            {
                affordable = automatic;
            }
            List<DistanceClassDef> classes = affordable.Select(s => s.distanceClass).Distinct().ToList();
            if (classes.Count == 0)
            {
                return spawnPawnKind;
            }
            DistanceClassDef chosen = RandomClass(classes, distance);
            return affordable.Where(s => s.distanceClass == chosen).RandomElement().pawnKind;
        }

        private static DistanceClassDef RandomClass(List<DistanceClassDef> classes, float? distance)
        {
            List<DistanceClassDef> byDistance = classes.Where(c => c.fixedShare <= 0f).ToList();
            if (byDistance.Count == 0)
            {
                return classes.RandomElementByWeight(c => c.fixedShare);
            }
            float roll = Rand.Value;
            foreach (DistanceClassDef fixedClass in classes.Where(c => c.fixedShare > 0f))
            {
                if (roll < fixedClass.fixedShare)
                {
                    return fixedClass;
                }
                roll -= fixedClass.fixedShare;
            }
            return byDistance.TryRandomElementByWeight(c => c.ChanceAt(distance), out DistanceClassDef chosen) ? chosen : byDistance.RandomElement();
        }

        /// <summary>Drops summons with a missing def, such as a misspelled one from an add-on, so the others still work.</summary>
        public override void ResolveReferences(ThingDef parentDef)
        {
            base.ResolveReferences(parentDef);
            int removed = summons.RemoveAll(s => s.pawnKind == null || s.distanceClass == null);
            if (removed > 0)
            {
                Log.Error($"[Swarm Queen] Skipped {removed} summon(s) of {parentDef.defName}: each needs an existing pawnKind and distanceClass. Check the names in the mod that adds them.");
            }
        }

        public override IEnumerable<string> ConfigErrors(ThingDef parentDef)
        {
            foreach (string error in base.ConfigErrors(parentDef))
            {
                yield return error;
            }
            foreach (Summon summon in summons.Where(s => CostOf(s) <= 0 || CostOf(s) > maxIngredientCount))
            {
                yield return $"the cost of {summon.pawnKind} must be between 1 and maxIngredientCount";
            }
            foreach (Summon summon in summons.Where(s => s.maxCount <= 0))
            {
                yield return $"the maxCount of {summon.pawnKind} must be at least 1";
            }
        }
    }
}
