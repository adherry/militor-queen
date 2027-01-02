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
    /// Test fights to compare mechs for their raid points: a group of mechs attacks some colonists. The groups take turns, so all get
    /// the same number of fights. Results are the FIGHTS lines in Player.log. Options: --fights=Kind:count,Kind:count,
    /// --fight-seconds=N per test, --colonists=N (up to 18), --max-ticks=N, --gear=none, flak or marine, --grenadiers=N and --burst=Weapon:shots to try a weapon with more shots. Mechs that a carrier releases
    /// fight on after its death, so they count as opponents too.
    /// </summary>
    [TestFixture(TestType.Playing)]
    [ErrorsAllowed(".*")]
    [WarningsAllowed(".*")]
    public class Fights
    {
        private const int HalfDistance = 18;
        private static readonly int MaxTicks = int.Parse(Option("max-ticks", "6000"));
        private static readonly int ColonistCount = int.Parse(Option("colonists", "6"));
        private static readonly string Gear = Option("gear", null);
        private static readonly bool Marine = Gear == "marine";
        private static readonly int GrenadierCount = int.Parse(Option("grenadiers", (ColonistCount / 2).ToString()));

        private enum Setup { Rifles, Swords, Neanderthals, Grenades }

        private static Map Map => Find.CurrentMap;

        private class Result
        {
            public string kind;
            public int count;
            public readonly List<int> colonistsOut = new List<int>(), mechsOut = new List<int>(), released = new List<int>(), ticks = new List<int>();
        }

        private static string Option(string name, string fallback) => Environment.GetCommandLineArgs()
            .Where(a => a.StartsWith("--" + name + "=")).Select(a => a.Substring(name.Length + 3)).FirstOrDefault() ?? fallback;

        [Test]
        [TestCategory("Rifles")]
        public IEnumerator Rifles() => Run(Setup.Rifles);

        [Test]
        [TestCategory("Swords")]
        public IEnumerator Swords() => Run(Setup.Swords);

        /// <summary>Like Swords, but neanderthals without armour.</summary>
        [Test]
        [TestCategory("Neanderthals")]
        public IEnumerator Neanderthals() => Run(Setup.Neanderthals);

        /// <summary>Like Rifles, but --grenadiers of the colonists (default: half) throw frag grenades.</summary>
        [Test]
        [TestCategory("Grenades")]
        public IEnumerator Grenades() => Run(Setup.Grenades);

        private static IEnumerator Run(Setup setup)
        {
            List<Result> results = Option("fights", "MQ_Mech_Millipede:6,Mech_Lancer:3").Split(',').Select(s => s.Split(':'))
                .Select(s => new Result { kind = s[0], count = int.Parse(s[1]) }).ToList();
            if (Option("burst", null) is string burst)
            {
                ThingDef.Named(burst.Split(':')[0]).Verbs[0].burstShotCount = int.Parse(burst.Split(':')[1]);
                Log.Message("FIGHTS with burst " + burst);
            }
            double seconds = double.Parse(Option("fight-seconds", "50"));
            Find.TickManager.CurTimeSpeed = TimeSpeed.Paused;
            Stopwatch time = Stopwatch.StartNew();
            int rounds = 0;
            // Only whole rounds, so every group has the same number of fights.
            while (time.Elapsed.TotalSeconds < seconds)
            {
                foreach (Result result in results)
                {
                    yield return Fight(result, setup);
                }
                rounds++;
            }
            foreach (Result r in results)
            {
                double sd = Math.Sqrt(r.colonistsOut.Average(c => Math.Pow(c - r.colonistsOut.Average(), 2)));
                Log.Message($"FIGHTS {setup.ToString().ToLower()} {r.count} {r.kind}: {r.colonistsOut.Average():F1} of {ColonistCount} colonists out (sd {sd:F1}), "
                    + $"{r.colonistsOut.Count(c => c == ColonistCount)} won, {r.released.Average():F1} released, "
                    + $"{r.mechsOut.Average():F1} mechs lost, {r.ticks.Average():F0} ticks, {rounds} fights [{string.Join(" ", r.colonistsOut)}]");
            }
        }

        private static IEnumerator Fight(Result result, Setup setup)
        {
            bool melee = setup == Setup.Swords || setup == Setup.Neanderthals;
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
            for (int i = 0; i < ColonistCount; i++)
            {
                IntVec3 cell = o + new IntVec3(-HalfDistance, 0, 2 * i - ColonistCount + 1);
                // Grenadiers and riflemen alternate as far as possible.
                bool grenadier = setup == Setup.Grenades && (i + 1) * GrenadierCount / ColonistCount > i * GrenadierCount / ColonistCount;
                colonists.Add(Colonist(cell, setup, grenadier));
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
            var released = new HashSet<Pawn>();
            int tick = 0;
            for (; tick < MaxTicks && !colonists.All(Out); tick++)
            {
                if (tick % 30 == 0)
                {
                    released.UnionWith(Map.mapPawns.SpawnedPawnsInFaction(Faction.OfMechanoids).Except(mechs));
                }
                if (mechs.All(Out) && released.All(Out)) break;
                if (melee && tick % 30 == 0)
                {
                    foreach (Pawn p in colonists.Where(p => !Out(p) && p.Spawned && p.CurJobDef != JobDefOf.AttackMelee))
                    {
                        Pawn target = mechs.Concat(released).Where(m => !Out(m) && m.Spawned).OrderBy(m => m.Position.DistanceToSquared(p.Position)).FirstOrDefault();
                        if (target == null) break; // the last mech is in mid-air
                        Job job = JobMaker.MakeJob(JobDefOf.AttackMelee, target);
                        job.playerForced = true;
                        p.jobs.StartJob(job, JobCondition.InterruptForced);
                    }
                }
                if (setup == Setup.Grenades && tick % 10 == 0)
                {
                    List<Pawn> enemies = mechs.Concat(released).Where(m => !Out(m) && m.Spawned).ToList();
                    foreach (Pawn p in colonists.Where(p => !Out(p) && p.Spawned && !p.drafter.FireAtWill))
                    {
                        OrderGrenadier(p, colonists, enemies);
                    }
                }
                Find.TickManager.DoSingleTick();
                if (tick % 400 == 399) yield return null;
            }
            result.colonistsOut.Add(colonists.Count(Out));
            result.mechsOut.Add(mechs.Count(Out));
            result.released.Add(released.Count);
            result.ticks.Add(tick);
            foreach (Pawn p in colonists.Concat(mechs).Concat(released))
            {
                p.Corpse?.Destroy();
                if (!p.Destroyed) p.Destroy();
            }
        }

        /// <summary>
        /// Throws like a player would: ahead of moving mechs, where most of them will be, and not close to other colonists. Moves up to
        /// mechs that stand out of range.
        /// </summary>
        private static void OrderGrenadier(Pawn p, List<Pawn> colonists, List<Pawn> enemies)
        {
            if (enemies.Count == 0 || p.stances.FullBodyBusy || p.CurJobDef == JobDefOf.AttackStatic || enemies.Any(m => m.Position.AdjacentTo8WayOrInside(p.Position))) return;
            Verb verb = p.equipment.PrimaryEq.PrimaryVerb;
            ProjectileProperties grenade = verb.GetProjectile().projectile;
            float blast = grenade.explosionRadius;
            float flight = verb.verbProps.range * 0.75f / grenade.speed * 60f;
            float ticks = verb.verbProps.warmupTime * 60f * p.GetStatValue(StatDefOf.AimingDelayFactor) + flight + grenade.explosionDelay;
            List<IntVec3> cells = enemies.Select(m => PositionIn(m, ticks)).ToList();
            IntVec3 best = cells
                .Where(c => verb.CanHitTarget(c) && !colonists.Any(f => f.Spawned && f.Position.InHorDistOf(c, blast + verb.verbProps.ForcedMissRadius)))
                .OrderByDescending(c => cells.Count(o => o.InHorDistOf(c, blast))).ThenBy(c => c.DistanceToSquared(p.Position))
                .DefaultIfEmpty(IntVec3.Invalid).First();
            if (best.IsValid)
            {
                Job job = JobMaker.MakeJob(JobDefOf.AttackStatic, best);
                job.verbToUse = verb;
                job.maxNumStaticAttacks = 1;
                job.playerForced = true;
                p.jobs.StartJob(job, JobCondition.InterruptForced);
                return;
            }
            Pawn nearest = enemies.OrderBy(m => m.Position.DistanceToSquared(p.Position)).First();
            if (p.CurJobDef == JobDefOf.Goto || nearest.pather.Moving || nearest.Position.InHorDistOf(p.Position, verb.verbProps.range)) return;
            Vector3 away = (p.Position - nearest.Position).ToVector3().normalized * (verb.verbProps.range - 2f);
            Job move = JobMaker.MakeJob(JobDefOf.Goto, RCellFinder.BestOrderedGotoDestNear(nearest.Position + away.ToIntVec3(), p));
            move.playerForced = true;
            p.jobs.StartJob(move, JobCondition.InterruptForced);
        }

        private static IntVec3 PositionIn(Pawn mech, float ticks)
        {
            PawnPath path = mech.pather.curPath;
            if (!mech.pather.Moving || path == null || !path.Found || path.NodesLeftCount == 0) return mech.Position;
            return path.Peek(Math.Min(path.NodesLeftCount - 1, (int)(ticks / mech.TicksPerMoveCardinal)));
        }

        private static Pawn Colonist(IntVec3 cell, Setup setup, bool grenadier)
        {
            bool melee = setup == Setup.Swords || setup == Setup.Neanderthals;
            string gear = Gear ?? (setup == Setup.Neanderthals ? "none" : "flak");
            Pawn p = PawnGenerator.GeneratePawn(new PawnGenerationRequest(PawnKindDefOf.Colonist, Faction.OfPlayer, forceGenerateNewPawn: true,
                mustBeCapableOfViolence: true, forcedXenotype: setup == Setup.Neanderthals ? DefDatabase<XenotypeDef>.GetNamed("Neanderthal") : XenotypeDefOf.Baseliner, fixedBiologicalAge: 30f, developmentalStages: DevelopmentalStage.Adult));
            p.story.traits.allTraits.Clear();
            p.health.hediffSet.Clear();
            p.health.capacities.Notify_CapacityLevelsDirty();
            foreach (SkillDef skill in new[] { SkillDefOf.Shooting, SkillDefOf.Melee })
            {
                p.skills.GetSkill(skill).Level = Marine ? 12 : 8;
            }
            // The player's ideology is random in every run, and some change accuracy by up to 25% depending on the light.
            p.ideo = null;
            p.apparel.DestroyAll();
            if (gear != "none")
            {
                p.apparel.Wear((Apparel)Make(Marine ? "Apparel_PowerArmor" : "Apparel_FlakVest"));
                p.apparel.Wear((Apparel)Make(Marine ? "Apparel_PowerArmorHelmet" : "Apparel_SimpleHelmet"));
            }
            p.equipment.DestroyAllEquipment();
            p.equipment.AddEquipment((ThingWithComps)Make(grenadier ? "Weapon_GrenadeFrag" : melee ? Marine ? "MeleeWeapon_MonoSword" : "MeleeWeapon_LongSword" : Marine ? "Gun_ChargeRifle" : "Gun_AssaultRifle"));
            GenSpawn.Spawn(p, cell, Map, Rot4.East);
            p.drafter.Drafted = true;
            p.drafter.FireAtWill = !grenadier; // ordered by OrderGrenadier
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
