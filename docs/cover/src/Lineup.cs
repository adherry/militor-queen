using System.Collections;
using System.Linq;
using DevTools.Testing;
using RimWorld;
using UnityEngine;
using Verse;
using static Cover.Tests.Studio;

namespace Cover.Tests
{
    /// <summary>The millipede next to a militor, a lancer and a centipede gunner.</summary>
    [TestFixture(TestType.Playing)]
    [ErrorsAllowed(".*")]
    [WarningsAllowed(".*")]
    public class Lineup
    {
        private static Map Map => Find.CurrentMap;
        private static readonly (string kind, float x)[] Mechs =
        {
            ("Mech_Militor", -5.5f),
            ("MQ_Mech_Millipede", -2.5f),
            ("Mech_Lancer", 0.5f),
            ("Mech_CentipedeGunner", 4.5f)
        };

        [Test]
        [TestCategory("Lineup")]
        public IEnumerator Millipede()
        {
            Patch();
            IntVec3 o = Map.Center;
            ClearAll(CellRect.CenteredOn(o, 20), TerrainDefOf.Concrete);
            SetHour(12f);
            yield return null;
            Rot4[] rots = { Rot4.South, Rot4.East, Rot4.North };
            for (int row = 0; row < rots.Length; row++)
                foreach (var (kind, x) in Mechs)
                {
                    int cellX = Mathf.FloorToInt(x);
                    IntVec3 cell = o + new IntVec3(cellX, 0, 3 - 3 * row);
                    Pawn mech = Actor(kind, Faction.OfPlayer, cell, rots[row], x - cellX);
                    // Under 100 years: the clean texture of gestated mechs.
                    mech.ageTracker.AgeBiologicalTicks = 0;
                    Aim(mech, cell + rots[row].FacingCell * 5);
                    Log.Message($"[cover] {kind} {rots[row]} with {mech.equipment.Primary?.def.defName}");
                }
            yield return Ticks(5);
            yield return Shot("lineup", o.ToVector3Shifted(), 4.8f, 3200, 1920);
        }
    }
}
