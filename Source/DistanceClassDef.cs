using System.Collections.Generic;
using Verse;

namespace MilitorQueen
{
    /// <summary>A fighting distance, such as melee. Says how likely its mechs are at which distance to the enemy.</summary>
    public class DistanceClassDef : Def
    {
        /// <summary>Chance by distance in cells, relative to the other classes.</summary>
        public SimpleCurve chanceByDistance;

        /// <summary>Relative chance while there is no enemy.</summary>
        public float chanceWithoutEnemy;

        /// <summary>
        /// Share of all releases (0 to 1), the same at every distance and without an enemy. The other classes split the rest
        /// by their chances. Replaces chanceByDistance.
        /// </summary>
        public float fixedShare;

        public float ChanceAt(float? distance) => distance.HasValue ? chanceByDistance.Evaluate(distance.Value) : chanceWithoutEnemy;

        public override IEnumerable<string> ConfigErrors()
        {
            foreach (string error in base.ConfigErrors())
            {
                yield return error;
            }
            if (fixedShare < 0f || fixedShare > 1f)
            {
                yield return "fixedShare must be between 0 and 1";
            }
            if (fixedShare <= 0f && (chanceByDistance == null || chanceByDistance.PointsCount == 0))
            {
                yield return "needs a fixedShare or points in chanceByDistance";
            }
        }
    }
}
