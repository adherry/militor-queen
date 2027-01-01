using System;
using System.Collections;
using System.Collections.Generic;
using System.Diagnostics;
using System.Linq;
using DevTools.Testing;
using RimWorld;
using UnityEngine;
using Verse;
using Verse.AI;
using Verse.AI.Group;

namespace Fights.Tests
{
    /// <summary>
    /// Test fights to compare mechs for their raid points: a group of mechs attacks 6 colonists. The groups take turns, so all get
    /// the same number of fights. Results are the FIGHTS lines in Player.log. Options: --fights=Kind:count,Kind:count and
    /// --fight-seconds=N per test.
    /// </summary>
    [TestFixture(TestType.Playing)]
    [ErrorsAllowed(".*")]
    [WarningsAllowed(".*")]
    public class Fights
    {
        private const int MaxTicks = 6000;
        private const int HalfDistance = 18;

        private static Map Map => Find.CurrentMap;

        private class Result
        {
            public string kind;
            public int count;
            public readonly List<int> colonistsOut = new List<int>(), mechsOut = new List<int>(), ticks = new List<int>();
        }

        private static string Option(string name, string fallback) => Environment.GetCommandLineArgs()
            .Where(a => a.StartsWith("--" + name + "=")).Select(a => a.Substring(name.Length + 3)).FirstOrDefault() ?? fallback;

        [Test]
        [TestCategory("Rifles")]
        public IEnumerator Rifles() => Run(false);

        [Test]
        [TestCategory("Swords")]
        public IEnumerator Swords() => Run(true);

        private static IEnumerator Run(bool melee)
        {
            List<Result> results = Option("fights", "MQ_Mech_Millipede:6,Mech_Lancer:3").Split(',').Select(s => s.Split(':'))
                .Select(s => new Result { kind = s[0], count = int.Parse(s[1]) }).ToList();
            double seconds = double.Parse(Option("fight-seconds", "50"));
            Find.TickManager.CurTimeSpeed = TimeSpeed.Paused;
            Stopwatch time = Stopwatch.StartNew();
            int rounds = 0;
            // Only whole rounds, so every group has the same number of fights.
            while (time.Elapsed.TotalSeconds < seconds)
            {
                foreach (Result result in results)
                {
                    yield return Fight(result, melee);
                }
                rounds++;
            }
            foreach (Result r in results)
            {
                double sd = Math.Sqrt(r.colonistsOut.Average(c => Math.Pow(c - r.colonistsOut.Average(), 2)));
                Log.Message($"FIGHTS {(melee ? "swords" : "rifles")} {r.count} {r.kind}: {r.colonistsOut.Average():F1} of 6 colonists out (sd {sd:F1}), "
                    + $"{r.mechsOut.Average():F1} mechs lost, {r.ticks.Average():F0} ticks, {rounds} fights [{string.Join(" ", r.colonistsOut)}]");
            }
        }

        private static IEnumerator Fight(Result result, bool melee)
        {
            IntVec3 o = Map.Center;
            CellRect area = CellRect.CenteredOn(o, 2 * HalfDistance + 20, 40).ClipInsideMap(Map);
            foreach (Pawn p in Map.mapPawns.AllPawnsSpawned.ToList()) p.Destroy();
            foreach (IntVec3 c in area)
            {
                foreach (Thing t in c.GetThingList(Map).ToList()) if (!t.Destroyed && t.def.destroyable) t.Destroy();
                Map.roofGrid.SetRoof(c, null);
                Map.fogGrid.Unfog(c);
                if (Map.terrainGrid.TerrainAt(c) != TerrainDefOf.Concrete) Map.terrainGrid.SetTerrain(c, TerrainDefOf.Concrete);
            }
            Map.weatherManager.curWeather = WeatherDefOf.Clear;

            var colonists = new List<Pawn>();
            for (int i = 0; i < 6; i++)
            {
                IntVec3 cell = o + new IntVec3(-HalfDistance, 0, 2 * i - 5);
                colonists.Add(Colonist(cell, melee));
                if (melee) continue;
                for (int z = 0; z < 2; z++)
                {
                    Thing bag = ThingMaker.MakeThing(ThingDefOf.Sandbags, ThingDefOf.Cloth);
                    bag.SetFactionDirect(Faction.OfPlayer);
                    GenSpawn.Spawn(bag, cell + new IntVec3(1, 0, z), Map);
                }
            }
            var mechs = new List<Pawn>();
            for (int i = 0; i < result.count; i++)
            {
                Pawn mech = PawnGenerator.GeneratePawn(PawnKindDef.Named(result.kind), Faction.OfMechanoids);
                GenSpawn.Spawn(mech, o + new IntVec3(HalfDistance + 2 * (i / 6), 0, 2 * (i % 6) - 5), Map, Rot4.West);
                mechs.Add(mech);
            }
            LordMaker.MakeNewLord(Faction.OfMechanoids, new LordJob_AssaultColony(Faction.OfMechanoids, false, false, false, false, false), Map, mechs);

            bool Out(Pawn p) => p.Dead || p.Destroyed || p.Downed;
            int tick = 0;
            for (; tick < MaxTicks && !colonists.All(Out) && !mechs.All(Out); tick++)
            {
                if (melee && tick % 30 == 0)
                {
                    foreach (Pawn p in colonists.Where(p => !Out(p) && p.CurJobDef != JobDefOf.AttackMelee))
                    {
                        Pawn target = mechs.Where(m => !Out(m)).MinBy(m => m.Position.DistanceToSquared(p.Position));
                        Job job = JobMaker.MakeJob(JobDefOf.AttackMelee, target);
                        job.playerForced = true;
                        p.jobs.StartJob(job, JobCondition.InterruptForced);
                    }
                }
                Find.TickManager.DoSingleTick();
                if (tick % 400 == 399) yield return null;
            }
            result.colonistsOut.Add(colonists.Count(Out));
            result.mechsOut.Add(mechs.Count(Out));
            result.ticks.Add(tick);
            foreach (Pawn p in colonists.Concat(mechs))
            {
                p.Corpse?.Destroy();
                if (!p.Destroyed) p.Destroy();
            }
        }

        private static Pawn Colonist(IntVec3 cell, bool melee)
        {
            Pawn p = PawnGenerator.GeneratePawn(new PawnGenerationRequest(PawnKindDefOf.Colonist, Faction.OfPlayer, forceGenerateNewPawn: true,
                mustBeCapableOfViolence: true, forcedXenotype: XenotypeDefOf.Baseliner, fixedBiologicalAge: 30f, developmentalStages: DevelopmentalStage.Adult));
            p.story.traits.allTraits.Clear();
            p.health.hediffSet.Clear();
            p.health.capacities.Notify_CapacityLevelsDirty();
            foreach (SkillDef skill in new[] { SkillDefOf.Shooting, SkillDefOf.Melee })
            {
                p.skills.GetSkill(skill).Level = 8;
            }
            p.apparel.DestroyAll();
            p.apparel.Wear((Apparel)Make("Apparel_FlakVest"));
            p.apparel.Wear((Apparel)Make("Apparel_SimpleHelmet"));
            p.equipment.DestroyAllEquipment();
            p.equipment.AddEquipment((ThingWithComps)Make(melee ? "MeleeWeapon_LongSword" : "Gun_AssaultRifle"));
            GenSpawn.Spawn(p, cell, Map, Rot4.East);
            p.drafter.Drafted = true;
            return p;
        }

        private static Thing Make(string defName)
        {
            ThingDef def = ThingDef.Named(defName);
            Thing thing = ThingMaker.MakeThing(def, def.MadeFromStuff ? ThingDefOf.Steel : null);
            thing.TryGetComp<CompQuality>()?.SetQuality(QualityCategory.Normal, ArtGenerationContext.Outsider);
            return thing;
        }
    }
}
