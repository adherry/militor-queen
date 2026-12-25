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

        public float ChanceAt(float? distance) => distance.HasValue ? chanceByDistance.Evaluate(distance.Value) : chanceWithoutEnemy;

        public override IEnumerable<string> ConfigErrors()
        {
            foreach (string error in base.ConfigErrors())
            {
                yield return error;
            }
            if (chanceByDistance == null || chanceByDistance.PointsCount == 0)
            {
                yield return "chanceByDistance has no points";
            }
        }
    }
}
