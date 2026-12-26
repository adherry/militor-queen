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

        public int LowestCost => summons.Count == 0 ? costPerPawn : summons.Min(CostOf);

        public int HighestCost => summons.Count == 0 ? costPerPawn : summons.Max(CostOf);

        /// <summary>
        /// Only classes that have a mech take part, so the others share the chance of an empty class. Mechs that cost more
        /// than what is stored are left out, unless that leaves none.
        /// </summary>
        public PawnKindDef RandomSummon(float? distance, int stored = int.MaxValue)
        {
            List<Summon> affordable = summons.Where(s => CostOf(s) <= stored).ToList();
            if (affordable.Count == 0)
            {
                affordable = summons;
            }
            List<DistanceClassDef> classes = affordable.Select(s => s.distanceClass).Distinct().ToList();
            if (classes.Count == 0)
            {
                return spawnPawnKind;
            }
            if (!classes.TryRandomElementByWeight(c => c.ChanceAt(distance), out DistanceClassDef chosen))
            {
                chosen = classes.RandomElement();
            }
            return affordable.Where(s => s.distanceClass == chosen).RandomElement().pawnKind;
        }

        public override IEnumerable<string> ConfigErrors(ThingDef parentDef)
        {
            foreach (string error in base.ConfigErrors(parentDef))
            {
                yield return error;
            }
            if (summons.Any(s => s.pawnKind == null || s.distanceClass == null))
            {
                yield return "a summon needs a pawnKind and a distanceClass";
            }
            foreach (Summon summon in summons.Where(s => CostOf(s) <= 0 || CostOf(s) > maxIngredientCount))
            {
                yield return $"the cost of {summon.pawnKind} must be between 1 and maxIngredientCount";
            }
        }
    }
}
