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
    [TestFixture(TestType.Playing)]
    [ErrorsAllowed(".*")]
    [WarningsAllowed(".*")]
    public class Scenes
    {
        private static Map Map => Find.CurrentMap;
        private static readonly IntVec3 E = new IntVec3(1, 0, 0);

        private static void StartFiring(Pawn mech, IntVec3 target)
        {
            LocalTargetInfo t = target.GetEdifice(Map) is Building b ? new LocalTargetInfo(b) : new LocalTargetInfo(target);
            Verb verb = mech.equipment.PrimaryEq.PrimaryVerb;
            bool ok = verb.TryStartCastOn(t);
            Log.Message($"[cover] {mech.def.defName} fires at {t} dist {(target - mech.Position).LengthHorizontal}: {ok}, {mech.stances.curStance}");
        }

        [Test]
        [TestCategory("Attack")]
        public IEnumerator Attack()
        {
            Patch();
            Rand.PushState(4711);
            IntVec3 o = Map.Center + new IntVec3(-14, 0, 0);
            CellRect area = new CellRect(o.x - 22, o.z - 26, 76, 52);
            ClearAll(area, TerrainDefOf.Soil);
            Meadow(area, 0.75f);
            Faction outlanders = Hostile("OutlanderRough", "OutlanderCivil");
            Settlement(new CellRect(o.x + 13, o.z - 17, 34, 34), outlanders, false, 0f, 0);
            // A barricade in front of the settlement.
            for (int z = -8; z <= 8; z++)
            {
                IntVec3 c = o + new IntVec3(9, 0, z);
                foreach (int x in new[] { 9, 10, 11, 12 })
                    foreach (Thing t in (o + new IntVec3(x, 0, z)).GetThingList(Map).ToList()) if (!(t is Plant) || x < 11) t.Destroy();
                if (z == 2 || z == -3 || z == 6) continue;
                Thing bag = ThingMaker.MakeThing(ThingDefOf.Sandbags, ThingDefOf.Cloth);
                bag.SetFactionDirect(outlanders);
                GenSpawn.Spawn(bag, c, Map);
            }
            SetHour(18.6f);
            Rand.PopState();
            yield return null;

            Pawn diabolus = Actor("Mech_Diabolus", Faction.OfPlayer, o + new IntVec3(-1, 0, 0), Rot4.East);
            // (position, shot started this many ticks before the picture)
            var flank = new[] { (0, 3, 249), (-1, 5, 60), (0, -3, 175), (-1, -5, 274), (-3, 4, 0), (-3, -4, 20) };
            var minis = flank.Select(f => (Actor("MQ_Mech_Diabolito", Faction.OfPlayer, o + new IntVec3(f.Item1, 0, f.Item2), Rot4.East, 0, 0.15f), f.Item3)).ToList();

            var guns = new[] { "Gun_AssaultRifle", "Gun_BoltActionRifle", "Gun_ChainShotgun", "Gun_LMG", "Gun_AssaultRifle", "Gun_HeavySMG" };
            var defenders = new List<Pawn>();
            int g = 0;
            foreach (int z in new[] { 7, 4, 1, -1, -4, -7 })
            {
                Pawn p = PawnGenerator.GeneratePawn(new PawnGenerationRequest(PawnKindDef.Named("Mercenary_Gunner"), outlanders, forceGenerateNewPawn: true,
                    mustBeCapableOfViolence: true, developmentalStages: DevelopmentalStage.Adult));
                p.equipment.DestroyAllEquipment();
                p.equipment.AddEquipment((ThingWithComps)ThingMaker.MakeThing(ThingDef.Named(guns[g++])));
                Place(p, o + new IntVec3(10, 0, z), Rot4.West);
                defenders.Add(p);
            }
            foreach (var (x, z) in new[] { (11, 3), (12, -5) })
            {
                Pawn p = PawnGenerator.GeneratePawn(new PawnGenerationRequest(PawnKindDef.Named("Town_Guard"), outlanders, forceGenerateNewPawn: true, developmentalStages: DevelopmentalStage.Adult));
                Dead(Place(p, o + new IntVec3(x, 0, z), Rot4.South), z == 3 ? 100f : 265f);
            }

            const int End = 460;
            for (int t = 0; t <= End + 12; t++)
            {
                if (t == End - 400) StartFiring(diabolus, Target(diabolus, 13));
                foreach (var (mini, before) in minis)
                    if (before > 0 && t == End - before) StartFiring(mini, Target(mini, 12));
                if (t == End - 90)
                    foreach (int z in new[] { -6, 6 })
                        foreach (int x in new[] { 11, 13, 15, 16 }) Burn(o + new IntVec3(x, 0, z + x % 3), 1.2f);
                for (int d = 0; d < defenders.Count; d++)
                    if (t > End - 200 && defenders[d].Spawned && !(defenders[d].stances.curStance is Stance_Busy) && (t + d * 11) % 20 == 0)
                        defenders[d].equipment.PrimaryEq.PrimaryVerb.TryStartCastOn(new LocalTargetInfo(d % 2 == 0 ? diabolus : minis[d].Item1));
                Find.TickManager.DoSingleTick();
                if (t % 5 == 0) yield return null;
                if (t >= End - 3 && t <= End + 5 && (t - End + 12) % 2 == 0) yield return Shot("attack" + (t - End + 12).ToString("00"), o.ToVector3Shifted() + new Vector3(6.2f, 0, 0), 6.7f);
            }
        }

        /// <summary>The first building in front of the mech, at least 7 cells away.</summary>
        private static IntVec3 Target(Pawn mech, int fallback)
        {
            for (int i = 7; i < 18; i++)
                if ((mech.Position + E * i).GetEdifice(Map) != null) return mech.Position + E * i;
            return mech.Position + E * fallback;
        }

        private static Pawn Impid(Faction faction, IntVec3 cell, Rot4 rot, float dx = 0, float dz = 0)
        {
            var request = new PawnGenerationRequest(PawnKindDef.Named("Tribal_Warrior"), faction, forceGenerateNewPawn: true,
                mustBeCapableOfViolence: true, forcedXenotype: DefDatabase<XenotypeDef>.GetNamed("Impid"), developmentalStages: DevelopmentalStage.Adult);
            Pawn p = PawnGenerator.GeneratePawn(request);
            p.equipment.DestroyAllEquipment();
            p.equipment.AddEquipment((ThingWithComps)ThingMaker.MakeThing(ThingDef.Named("MeleeWeapon_Spear"), ThingDefOf.Steel));
            return Place(p, cell, rot, dx, dz);
        }

        internal static void Blood(IntVec3 c, ThingDef filth, int n)
        {
            for (int i = 0; i < n; i++) FilthMaker.TryMakeFilth(c + GenRadial.RadialPattern[Rand.Range(0, 7)], Map, filth);
        }

        internal static void Dead(Pawn p, float angle)
        {
            Actors.Remove(p); Rot.Remove(p); Offset.Remove(p);
            ThingDef blood = p.RaceProps.BloodDef;
            IntVec3 c = p.Position;
            p.Drawer.renderer.wiggler.SetToCustomRotation(angle);
            p.inventory?.DestroyAll();
            p.Kill(null);
            if (blood != null) Blood(c, blood, 5);
        }

        [Test]
        [TestCategory("Forest")]
        public IEnumerator Forest()
        {
            Patch();
            Rand.PushState(1234);
            IntVec3 o = Map.Center;
            CellRect area = CellRect.CenteredOn(o, 30);
            ClearAll(area, TerrainDefOf.Soil);
            Meadow(area, 0.85f);
            string[] trees = { "Plant_TreeOak", "Plant_TreePoplar", "Plant_TreePine", "Plant_TreeBirch", "Plant_TreeOak" };
            foreach (IntVec3 c in area)
            {
                float dx = (c.x - o.x) / 11.5f, dz = (c.z - o.z) / 5.4f;
                float d = dx * dx + dz * dz;
                if (d > 1f && Rand.Chance(d > 1.5f ? 0.42f : 0.25f))
                {
                    c.GetPlant(Map)?.Destroy();
                    Plant(c, Rand.Chance(0.2f) ? "Plant_Bush" : trees.RandomElement(), Rand.Range(0.6f, 1f));
                }
            }
            SetHour(12f);
            Faction impids = Hostile("TribeSavageImpid");
            Rand.PopState();
            yield return null;

            Faction me = Faction.OfPlayer;
            Pawn queen = Actor("MQ_Mech_MilitorQueen", me, o + new IntVec3(-7, 0, 0), Rot4.East);

            // The losses of the first wave.
            Dead(Actor("MQ_Mech_SwarmMilitor", me, o + new IntVec3(-3, 0, 4), Rot4.East), 70f);
            Dead(Actor("MQ_Mech_SwarmSickle", me, o + new IntVec3(-9, 0, -4), Rot4.East), 100f);
            Dead(Actor("MQ_Mech_SwarmMilitor", me, o + new IntVec3(-4, 0, -4), Rot4.West), 250f);
            Dead(Actor("MQ_Mech_SwarmSickle", me, o + new IntVec3(6, 0, 4), Rot4.West), 80f);
            Dead(Actor("MQ_Mech_SwarmFootman", me, o + new IntVec3(8, 0, -4), Rot4.West), 290f);
            Dead(Actor("MQ_Mech_SwarmMilitor", me, o + new IntVec3(2, 0, -5), Rot4.East), 95f);
            foreach (var (x, z, a) in new[] { (-8, 4, 60f), (-1, -4, 110f), (4, -4, 260f), (1, 4, 80f) })
                Dead(Impid(impids, o + new IntVec3(x, 0, z), Rot4.South), a);
            foreach (var (x, z) in new[] { (-11, -3), (3, 5), (10, 4) })
            {
                Pawn p = Impid(impids, o + new IntVec3(x, 0, z), Rot4.South);
                IntVec3 c = p.Position;
                Actors.Remove(p); Rot.Remove(p); Offset.Remove(p);
                p.inventory?.DestroyAll();
                HealthUtility.DamageUntilDowned(p, true);
                Blood(c, ThingDefOf.Filth_Blood, 3);
            }

            var fighters = new List<(Pawn sickle, Pawn impid)>();
            void Duel(int x, int z, float gap)
            {
                Pawn i = Impid(impids, o + new IntVec3(x + 1, 0, z), Rot4.West, gap, 0);
                Pawn s = Actor("MQ_Mech_SwarmSickle", me, o + new IntVec3(x, 0, z), Rot4.East, -0.1f, 0);
                fighters.Add((s, i));
            }
            Duel(2, 2, 0.15f);
            Duel(3, 0, 0.1f);
            Duel(1, -2, 0.2f);
            foreach (var (x, z) in new[] { (7, 2), (8, 0), (6, -2), (10, 1), (10, -1) })
                Aim(Impid(impids, o + new IntVec3(x, 0, z), Rot4.West, Rand.Range(-0.3f, 0.3f), Rand.Range(-0.2f, 0.2f)), fighters[1].sickle);
            foreach (var (s, i) in fighters) { Aim(s, i); Aim(i, s); }
            yield return Ticks(30);

            // The new wave leaves the queen; only the last two still glow.
            var wave = new[] { (-1, -1, 0f, 0f), (-2, 2, 0f, 0.2f), (-2, 0, 0.3f, 0.3f), (-4, 1, 0f, 0.1f), (-4, -1, -0.2f, -0.2f) };
            for (int w = 0; w < wave.Length; w++)
            {
                var (x, z, dx, dz) = wave[w];
                Pawn s = Actor("MQ_Mech_SwarmSickle", me, o + new IntVec3(x, 0, z), Rot4.East, dx, dz);
                Aim(s, fighters[1].impid);
                if (w < 3) continue;
                if (w == 3) DefDatabase<EffecterDef>.GetNamed("WarqueenWarUrchinsSpawned").SpawnAttached(queen, Map).Trigger(queen, queen);
                DefDatabase<EffecterDef>.GetNamed("WarUrchinSpawned").SpawnAttached(s, Map).Trigger(s, s);
            }
            yield return Ticks(12);
            for (int i = 0; i < 3; i++)
            {
                yield return Ticks(7);
                foreach (var (s, p) in fighters)
                    if (i % 2 == 0) FleckMaker.ThrowMicroSparks((s.DrawPos + p.DrawPos) / 2f, Map);
                yield return Shot("forest" + i, o.ToVector3Shifted() + new Vector3(0.2f, 0, 0), 6.6f);
            }
        }

        [TestCase(1)]
        [TestCase(5)]
        [TestCase(6)]
        [TestCase(7)]
        [TestCase(8)]
        [TestCase(9)]
        [TestCategory("Title")]
        public IEnumerator Title(int seed)
        {
            Patch();
            Rand.PushState(seed * 1000 + 7);
            IntVec3 o = Map.Center + new IntVec3(0, 0, -12);
            CellRect area = new CellRect(o.x - 30, o.z - 14, 60, 56);
            ClearAll(area, TerrainDefOf.Soil);
            Meadow(area, 0.75f);
            CellRect town = Settlement(new CellRect(o.x - 20, o.z + 2, 40, 30), Hostile("OutlanderRough", "OutlanderCivil"), false, 0f, 0, ThingDefOf.WoodLog);
            SetHour(21f);
            foreach (IntVec3 c in town)
            {
                Building b = c.GetEdifice(Map);
                if (b != null && c.z < o.z + 16 && Rand.Chance(0.14f)) { b.Destroy(DestroyMode.KillFinalize); }
                if (c.z < o.z + 18 && CanBurn(c) && Rand.Chance(b != null ? 0.3f : 0.12f)) Burn(c, Rand.Range(0.9f, 1.75f));
            }
            Rand.PopState();
            yield return null;
            Faction me = Faction.OfPlayer;
            IntVec3 row = o + new IntVec3(0, 0, -1);
            Actor("MQ_Mech_MilitorQueen", me, row + E * 5, Rot4.East, 0.3f, 0.5f);
            string[] line = { "Scorchling", "Militor", "Millipede", "Sickle", "Footman", "Psiloid", "Diabolito" };
            for (int i = 0; i < line.Length; i++)
            {
                float x = 2.3f - i * 1.5f;
                int cell = Mathf.RoundToInt(x);
                Actor("MQ_Mech_Swarm" + line[i], me, row + E * cell, Rot4.East, x - cell, 0.22f * Mathf.Sin(i * 1.7f) - 0.35f);
            }
            {
                yield return Ticks(40);
                foreach (IntVec3 c in town)
                    if (c.z < o.z + 12 && c.x % 3 == 0 && Rand.Chance(0.35f)) FleckMaker.ThrowSmoke(c.ToVector3Shifted(), Map, 2f);
                yield return Ticks(20);
                foreach (Thing f in Map.listerThings.ThingsOfDef(ThingDefOf.Fire).ToList())
                    if (!CanBurn(f.Position)) f.Destroy();
                Log.Message("[cover] title" + seed + " walls " + string.Join(",", town.Cells.Select(c => c.GetEdifice(Map)).Where(b => b != null && b.def == ThingDefOf.Wall).Select(b => b.Stuff.defName).Distinct()));
                yield return Shot("title" + seed, row.ToVector3Shifted() + new Vector3(-0.8f, 0, 2.9f), 4.8f);
            }
        }

        [Test]
        [TestCategory("Queens")]
        public IEnumerator Queens()
        {
            Patch();
            IntVec3 o = Map.Center;
            ClearAll(CellRect.CenteredOn(o, 16), TerrainDefOf.Concrete);
            SetHour(12f);
            yield return null;
            Rot4[] rots = { Rot4.South, Rot4.East, Rot4.North };
            for (int i = 0; i < 3; i++)
            {
                Actor("Mech_Warqueen", Faction.OfPlayer, o + new IntVec3(-6 + 6 * i, 0, 2), rots[i]);
                Actor("MQ_Mech_MilitorQueen", Faction.OfPlayer, o + new IntVec3(-6 + 6 * i, 0, -2), rots[i]);
            }
            yield return Ticks(5);
            yield return Shot("queens", o.ToVector3Shifted(), 5f, 1920, 1080);
        }
    }
}
