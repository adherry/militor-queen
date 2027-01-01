using System.Collections;
using System.Linq;
using DevTools.Testing;
using RimWorld;
using UnityEngine;
using Verse;
using static Cover.Tests.Studio;

namespace Cover.Tests
{
    /// <summary>The millipede with both weapons next to a militor, a lancer and a centipede gunner.</summary>
    [TestFixture(TestType.Playing)]
    [ErrorsAllowed(".*")]
    [WarningsAllowed(".*")]
    public class Lineup
    {
        private static Map Map => Find.CurrentMap;
        private static readonly (string kind, string gun, float x)[] Mechs =
        {
            ("Mech_Militor", null, -6f),
            ("MQ_Mech_Millipede", "MQ_Gun_Nanogun", -3.5f),
            ("MQ_Mech_Millipede", "MQ_Gun_NeedleGatling", -1f),
            ("Mech_Lancer", null, 1.5f),
            ("Mech_CentipedeGunner", null, 5f)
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
                foreach (var (kind, gun, x) in Mechs)
                {
                    int cellX = Mathf.FloorToInt(x);
                    IntVec3 cell = o + new IntVec3(cellX, 0, 3 - 3 * row);
                    Pawn mech = Actor(kind, Faction.OfPlayer, cell, rots[row], x - cellX);
                    // Under 100 years: the clean texture of gestated mechs.
                    mech.ageTracker.AgeBiologicalTicks = 0;
                    if (gun != null)
                    {
                        mech.equipment.DestroyAllEquipment();
                        mech.equipment.AddEquipment((ThingWithComps)ThingMaker.MakeThing(ThingDef.Named(gun)));
                    }
                    Aim(mech, cell + rots[row].FacingCell * 5);
                    Log.Message($"[cover] {kind} {rots[row]} with {mech.equipment.Primary?.def.defName}");
                }
            yield return Ticks(5);
            yield return Shot("lineup", o.ToVector3Shifted(), 4.8f, 3200, 1920);
        }
    }
}
