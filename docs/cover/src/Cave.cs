using System.Collections;
using System.Collections.Generic;
using System.Linq;
using DevTools.Testing;
using RimWorld;
using UnityEngine;
using Verse;
using static Cover.Tests.Studio;

namespace Cover.Tests
{
    /// <summary>Scorchlings and scorchers hold a cave exit against insects, millipedes and centipede gunners fire past them.</summary>
    [TestFixture(TestType.Playing)]
    [ErrorsAllowed(".*")]
    [WarningsAllowed(".*")]
    public class Cave
    {
        private const int End = 330;

        private static Map Map => Find.CurrentMap;

        private static bool Open(int x, int z, int edge)
        {
            if (x > edge) return true;
            if (x >= -6) return Mathf.Abs(z) <= 2;
            // The cavern behind the exit.
            float dx = (x + 11) / 5.5f, dz = z / 4.6f;
            return dx * dx + dz * dz < 1f || Mathf.Abs(z) <= 2;
        }

        private static void Mountain(IntVec3 o)
        {
            TerrainDef rough = TerrainDef.Named("Sandstone_Rough");
            for (int z = -16; z <= 16; z++)
            {
                // The rock face: close to the exit it is furthest back.
                int edge = -2 + (Mathf.Abs(z) > 4 ? 1 : 0) + (Mathf.Abs(z) > 5 ? Rand.Range(0, 2) : 0);
                for (int x = -26; x <= 2; x++)
                {
                    IntVec3 c = o + new IntVec3(x, 0, z);
                    if (x <= edge + 1 || (Mathf.Abs(z) < 4 && Rand.Chance(0.6f)))
                    {
                        c.GetPlant(Map)?.Destroy();
                        Map.terrainGrid.SetTerrain(c, rough);
                    }
                    if (x > edge) continue;
                    if (!Open(x, z, edge)) GenSpawn.Spawn(ThingDef.Named("Sandstone"), c, Map);
                    Map.roofGrid.SetRoof(c, RoofDefOf.RoofRockThick);
                }
            }
            foreach (var (x, z) in new[] { (-6, 2), (-7, -3), (-10, 3), (-11, -2) })
                GenSpawn.Spawn(ThingDef.Named("GlowPod"), o + new IntVec3(x, 0, z), Map);
        }

        [Test]
        [TestCategory("Cave")]
        public IEnumerator CaveExit()
        {
            Patch();
            Rand.PushState(2027);
            IntVec3 o = Map.Center;
            CellRect area = new CellRect(o.x - 26, o.z - 16, 52, 33);
            ClearAll(area, TerrainDefOf.Soil);
            Meadow(area, 0.7f);
            Mountain(o);
            SetHour(18.5f);
            Rand.PopState();
            yield return null;

            // Insects: the first ones fight the scorchlings, the others push out of the cave.
            Faction hive = Faction.OfInsects;
            Pawn Insect(string kind, int x, int z, float dx = 0, float dz = 0) => Actor(kind, hive, o + new IntVec3(x, 0, z), Rot4.East, dx, dz);
            var front = new List<Pawn> { Insect("Spelopede", -2, 2, 0.1f), Insect("Megaspider", -2, 0), Insect("Spelopede", -2, -2, 0.1f),
                Insect("Megascarab", 1, -4, 0.2f) };
            var back = new List<Pawn>
            {
                Insect("Megaspider", -4, 1, 0, 0.2f), Insect("Megascarab", -3, -1, 0.1f, -0.1f), Insect("Spelopede", -5, -1, 0, -0.2f),
                Insect("Megascarab", -6, 1, 0, -0.3f), Insect("Megaspider", -7, 0), Insect("Megascarab", -8, 2), Insect("Spelopede", -9, -1),
                Insect("Megaspider", -10, 1)
            };
            foreach (var (kind, x, z, angle) in new[] { ("Megascarab", 3, -5, 120f), ("Spelopede", 1, 4, 75f), ("Megascarab", -1, 1, 200f), ("Megascarab", 3, -1, 40f) })
                Scenes.Dead(Insect(kind, x, z), angle);
            for (int i = 0; i < 9; i++) Scenes.Blood(o + new IntVec3(-i % 5, 0, i % 5 - 2), ThingDef.Named("Filth_BloodInsect"), 2);

            Pawn Mech(string kind, int x, int z, float dx = 0, float dz = 0)
            {
                Pawn mech = Actor(kind, Faction.OfPlayer, o + new IntVec3(x, 0, z), Rot4.West, dx, dz);
                // Under 100 years: the clean texture of gestated mechs.
                mech.ageTracker.AgeBiologicalTicks = 0;
                return mech;
            }
            var scorchlings = new List<Pawn> { Mech("MQ_Mech_Scorchling", 0, 2), Mech("MQ_Mech_Scorchling", 0, 0), Mech("MQ_Mech_Scorchling", 0, -2),
                Mech("MQ_Mech_Scorchling", 2, -4, 0, 0.1f) };
            var scorchers = new List<Pawn> { Mech("Mech_Scorcher", 1, 1, 0.3f, 0.1f), Mech("Mech_Scorcher", 1, -1, 0.3f, -0.1f) };
            for (int i = 0; i < front.Count; i++) { Aim(scorchlings[i], front[i]); Aim(front[i], scorchlings[i]); }

            // (mech, its target, first shot of the burst this many ticks before the first picture)
            var gunners = new List<(Pawn mech, Pawn target, int before)>
            {
                (Mech("Mech_CentipedeGunner", 9, 3, -0.2f, 0.3f), back[0], 70),
                (Mech("Mech_CentipedeGunner", 9, -3, 0.3f), back[2], 45),
                (Mech("MQ_Mech_Millipede", 5, 4, 0.4f, 0.2f), front[1], 30),
                (Mech("MQ_Mech_Millipede", 4, 2, 0.1f, 0.3f), back[0], 60),
                (Mech("MQ_Mech_Millipede", 6, 1, 0, -0.3f), back[3], 40),
                (Mech("MQ_Mech_Millipede", 4, -1, 0.4f, -0.2f), back[2], 20),
                (Mech("MQ_Mech_Millipede", 6, -3, -0.2f, -0.2f), front[1], 50),
                (Mech("MQ_Mech_Millipede", 8, 0, 0.2f, -0.3f), back[4], 35)
            };

            void Ignite(Pawn p, float size)
            {
                p.TryAttachFire(size, null);
                Hold(p);
            }

            for (int t = 0; t <= End + 10; t++)
            {
                foreach (var (mech, target, before) in gunners)
                {
                    Verb verb = mech.equipment.PrimaryEq.PrimaryVerb;
                    int warmup = (verb.verbProps.warmupTime * mech.GetStatValue(StatDefOf.AimingDelayFactor)).SecondsToTicks();
                    if (t == End - before - warmup) Log.Message($"[cover] {mech.def.defName} at {mech.Position - o}: {verb.TryStartCastOn(target)}");
                }
                if (t == End - 60) { Ignite(front[0], 0.7f); Ignite(back[0], 1f); Ignite(back[2], 0.8f); Ignite(back[1], 0.5f); }
                if (t == End - 30) { Ignite(front[1], 0.6f); Ignite(front[3], 0.5f); Ignite(back[3], 0.5f); }
                if (t == End - 5) Log.Message("[cover] scorcher 1: " + scorchers[0].equipment.PrimaryEq.PrimaryVerb.TryStartCastOn(o + new IntVec3(-3, 0, 1)));
                if (t == End - 7) Log.Message("[cover] scorcher 2: " + scorchers[1].equipment.PrimaryEq.PrimaryVerb.TryStartCastOn(o + new IntVec3(-3, 0, -1)));
                // The lunge of a melee attack.
                for (int i = 0; i < front.Count; i++)
                {
                    if (t > End - 20 && (t + i * 5) % 16 == 0) scorchlings[i].Drawer.Notify_MeleeAttackOn(front[i]);
                    if (t > End - 20 && (t + i * 5 + 8) % 16 == 0) front[i].Drawer.Notify_MeleeAttackOn(scorchlings[i]);
                }
                Find.TickManager.DoSingleTick();
                if (t % 5 == 0) yield return null;
                if (t >= End && (t - End) % 2 == 0) yield return Shot("cave" + (t - End).ToString("00"), o.ToVector3Shifted() + new Vector3(0.4f, 0, 0), 6.3f);
            }
        }
    }
}
