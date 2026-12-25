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
    }

    /// <summary>A mech carrier that picks what it releases by the distance to the enemy.</summary>
    public class CompProperties_DistanceMechCarrier : CompProperties_MechCarrier
    {
        public List<Summon> summons = new List<Summon>();

        public CompProperties_DistanceMechCarrier()
        {
            compClass = typeof(CompDistanceMechCarrier);
        }

        /// <summary>Only classes that have a mech take part, so the others share the chance of an empty class.</summary>
        public PawnKindDef RandomSummon(float? distance)
        {
            List<DistanceClassDef> classes = summons.Select(s => s.distanceClass).Distinct().ToList();
            if (classes.Count == 0)
            {
                return spawnPawnKind;
            }
            if (!classes.TryRandomElementByWeight(c => c.ChanceAt(distance), out DistanceClassDef chosen))
            {
                chosen = classes.RandomElement();
            }
            return summons.Where(s => s.distanceClass == chosen).RandomElement().pawnKind;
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
        }
    }
}
