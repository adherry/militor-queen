using System.Collections.Generic;
using System.Diagnostics;
using System.Linq;
using DevTools.Testing;
using RimWorld;
using Verse;

namespace MilitorQueen.Tests
{
    /// <summary>Spawns real mechanoid raids for a while and logs which mechs come ("RAIDS" lines in Player.log).</summary>
    [TestFixture(TestType.Playing)]
    public class RaidSpawnTests
    {
        private const float Points = 3000f;
        private const int MaxRaids = 300;
        private const int MaxSeconds = 25;

        // Boss mechs only come after some years.
        [TestCase(2)]
        [TestCase(8)]
        [TestCategory("RaidSpawns")]
        public void DiabolitosAppearInRaids(int years)
        {
            Map map = Find.CurrentMap;
            PawnKindDef diabolito = PawnKindDef.Named("MQ_Mech_Diabolito");
            var worker = (IncidentWorker_Raid)IncidentDefOf.RaidEnemy.Worker;
            var perRaid = new List<List<PawnKindDef>>();
            int failed = 0;
            int oldTicks = Find.TickManager.TicksGame;
            Find.TickManager.DebugSetTicksGame(years * GenDate.TicksPerYear);
            try
            {
                Stopwatch time = Stopwatch.StartNew();
                while (perRaid.Count + failed < MaxRaids && time.Elapsed.TotalSeconds < MaxSeconds)
                {
                    HashSet<Thing> before = map.listerThings.AllThings.ToHashSet();
                    var parms = new IncidentParms { target = map, points = Points, faction = Faction.OfMechanoids, forced = true };
                    if (!worker.TryGenerateRaidInfo(parms, out List<Pawn> pawns))
                    {
                        failed++;
                        continue;
                    }
                    perRaid.Add(pawns.Select(p => p.kindDef).ToList());
                    pawns.Where(p => !p.Destroyed).ToList().ForEach(p => p.Destroy());
                    // Drop pods and what the raid brought along.
                    map.listerThings.AllThings.Where(t => !before.Contains(t) && t.def.destroyable && !t.Destroyed).ToList().ForEach(t => t.Destroy());
                }
            }
            finally
            {
                Find.TickManager.DebugSetTicksGame(oldTicks);
            }

            List<int> counts = perRaid.Select(r => r.Count(k => k == diabolito)).ToList();
            int with = counts.Count(c => c > 0);
            Log.Message($"RAIDS year {years}: {perRaid.Count} raids ({failed} failed), {perRaid.Average(r => r.Count):F1} mechs each, "
                + $"diabolitos in {100f * with / perRaid.Count:F0}%, {(with > 0 ? (float)counts.Sum() / with : 0f):F1} each then, max {counts.Max()}");
            Log.Message($"RAIDS year {years}, share of raids with: " + string.Join(", ", perRaid.SelectMany(r => r.Distinct()).GroupBy(k => k)
                .OrderByDescending(g => g.Count()).Select(g => $"{g.Key.defName} {100f * g.Count() / perRaid.Count:F0}%")));
            Expect.IsTrue(with > 0, "diabolitos in " + perRaid.Count + " raids");
        }
    }
}
