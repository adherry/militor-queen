using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using HarmonyLib;
using RimWorld;
using RimWorld.BaseGen;
using UnityEngine;
using Verse;
using Verse.AI;

namespace Cover.Tests
{
    /// <summary>Posing and rendering helpers for the cover scenes.</summary>
    public static class Studio
    {
        public static readonly Dictionary<Thing, Rot4> Rot = new Dictionary<Thing, Rot4>();
        public static readonly Dictionary<Pawn, Vector3> Offset = new Dictionary<Pawn, Vector3>();
        public static readonly HashSet<Thing> Actors = new HashSet<Thing>();
        public static CellRect View;
        private static bool patched;

        public static Map Map => Find.CurrentMap; // Scenes has its own

        public static void Patch()
        {
            if (patched) return;
            patched = true;
            AccessTools.Field(typeof(CompOverseerSubject), "debugDisableNeedsOverseerEffect").SetValue(null, true);
            // The heat haze shader needs the screen behind it, which a camera without a window doesn't have: it draws a black disc.
            foreach (EffecterDef def in DefDatabase<EffecterDef>.AllDefs)
                def.children?.RemoveAll(c => c.fleckDef?.graphicData?.shaderType != null && c.fleckDef.defName.Contains("Distortion"));
            var h = new Harmony("cover.studio");
            HarmonyMethod M(string n) => new HarmonyMethod(typeof(Studio), n);
            h.Patch(AccessTools.PropertyGetter(typeof(CameraDriver), "CurrentViewRect"), postfix: M(nameof(ForceView)));
            h.Patch(AccessTools.PropertyGetter(typeof(Thing), "Rotation"), postfix: M(nameof(ForceRot)));
            h.Patch(AccessTools.PropertyGetter(typeof(Pawn_DrawTracker), "DrawPos"), postfix: M(nameof(ForcePos)));
            h.Patch(AccessTools.Method(typeof(OverlayDrawer), "DrawAllOverlays"), prefix: M(nameof(Skip)));
            h.Patch(AccessTools.Method(typeof(PawnRenderUtility), "CarryWeaponOpenly"), postfix: M(nameof(ForceCarry)));
            h.Patch(AccessTools.Method(typeof(Pawn_JobTracker), "DetermineNextConstantThinkTreeJob"), prefix: M(nameof(NoThink)));
            h.Patch(AccessTools.PropertyGetter(typeof(DamageFlasher), "DamageFlashTicksLeft"), postfix: M(nameof(NoFlash)));
            h.Patch(AccessTools.Method(typeof(Thing), nameof(Thing.TakeDamage)), prefix: M(nameof(NoDamage)));
        }

        private static void ForceView(ref CellRect __result) { if (View.Area > 0) __result = View; }
        private static void ForceRot(Thing __instance, ref Rot4 __result) { if (Rot.TryGetValue(__instance, out Rot4 r)) __result = r; }
        private static void ForcePos(Pawn ___pawn, ref Vector3 __result) { if (Offset.TryGetValue(___pawn, out Vector3 o)) __result += o; }
        private static bool Skip() => false;
        private static void NoFlash(ref int __result) => __result = 0;
        private static void ForceCarry(Pawn pawn, ref bool __result) { if (Actors.Contains(pawn)) __result = true; }
        private static bool NoThink(Pawn ___pawn, ref ThinkResult __result)
        {
            if (!Actors.Contains(___pawn)) return true;
            __result = ThinkResult.NoJob;
            return false;
        }
        private static bool NoDamage(Thing __instance, ref DamageWorker.DamageResult __result)
        {
            if (!Actors.Contains(__instance)) return true;
            __result = new DamageWorker.DamageResult();
            return false;
        }

        public static void SetHour(float hour)
        {
            Find.TickManager.CurTimeSpeed = TimeSpeed.Paused;
            float delta = (hour - GenLocalDate.HourFloat(Map) + 24f) % 24f;
            Find.TickManager.DebugSetTicksGame(Find.TickManager.TicksGame + (int)(delta * 2500f));
            Map.weatherManager.lastWeather = Map.weatherManager.curWeather = WeatherDefOf.Clear;
        }

        public static void ClearAll(CellRect area, TerrainDef terrain)
        {
            Rot.Clear(); Offset.Clear(); Actors.Clear();
            foreach (Pawn p in Map.mapPawns.AllPawnsSpawned.ToList()) p.Destroy();
            for (int pass = 0; pass < 2; pass++)
                foreach (IntVec3 c in area.ClipInsideMap(Map))
                {
                    foreach (Thing t in c.GetThingList(Map).ToList()) if (!t.Destroyed) t.Destroy();
                    Map.roofGrid.SetRoof(c, null);
                    Map.snowGrid.SetDepth(c, 0f);
                    Map.fogGrid.Unfog(c);
                    if (terrain != null)
                    {
                        Map.terrainGrid.RemoveTopLayer(c, false);
                        Map.terrainGrid.SetTerrain(c, terrain);
                    }
                }
        }

        public static void Plant(IntVec3 c, string def, float growth)
        {
            if (!c.InBounds(Map) || c.GetEdifice(Map) != null || c.GetPlant(Map) != null || !Map.terrainGrid.TerrainAt(c).natural) return;
            var plant = (Plant)ThingMaker.MakeThing(ThingDef.Named(def));
            plant.Growth = growth;
            GenSpawn.Spawn(plant, c, Map);
        }

        /// <summary>Patches of rich and normal soil with grass and flowers.</summary>
        public static void Meadow(CellRect area, float density)
        {
            foreach (IntVec3 c in area.ClipInsideMap(Map))
            {
                if (Rand.Chance(density)) Plant(c, Rand.Chance(0.05f) ? "Plant_Dandelion" : Rand.Chance(0.3f) ? "Plant_TallGrass" : "Plant_Grass", Rand.Range(0.4f, 1f));
            }
        }

        public static Pawn Actor(string kind, Faction faction, IntVec3 cell, Rot4 rot, float dx = 0, float dz = 0)
        {
            Pawn p = PawnGenerator.GeneratePawn(PawnKindDef.Named(kind), faction);
            return Place(p, cell, rot, dx, dz);
        }

        public static Pawn Place(Pawn p, IntVec3 cell, Rot4 rot, float dx = 0, float dz = 0)
        {
            foreach (Thing t in cell.GetThingList(Map).ToList()) if (t is Plant) t.Destroy();
            GenSpawn.Spawn(p, cell, Map, rot);
            Actors.Add(p);
            Rot[p] = rot;
            Offset[p] = new Vector3(dx, 0, dz);
            Hold(p);
            return p;
        }

        public static void Hold(Pawn p)
        {
            p.jobs.StartJob(JobMaker.MakeJob(JobDefOf.Wait, 100000), JobCondition.InterruptForced);
        }

        /// <summary>Points the weapon at a target.</summary>
        public static void Aim(Pawn p, LocalTargetInfo target)
        {
            Verb verb = p.equipment?.PrimaryEq?.PrimaryVerb ?? p.meleeVerbs.TryGetMeleeVerb(target.Thing);
            p.stances.SetStance(new Stance_Cooldown(100000, target, verb));
        }

        public static CellRect Settlement(CellRect rect, Faction faction, bool pawns, float points, int edge = 2, ThingDef walls = null, TerrainDef floor = null)
        {
            BaseGen.globalSettings.map = Map;
            BaseGen.globalSettings.minBuildings = 4;
            BaseGen.globalSettings.minBarracks = 1;
            BaseGen.symbolStack.Push("settlement", new ResolveParams
            {
                rect = rect, faction = faction, settlementDontGeneratePawns = !pawns, settlementPawnGroupPoints = points,
                edgeDefenseWidth = edge, wallStuff = walls, floorDef = floor,
            });
            BaseGen.Generate();
            foreach (IntVec3 c in rect.ExpandedBy(5).ClipInsideMap(Map)) Map.fogGrid.Unfog(c);
            return rect;
        }

        public static Faction Hostile(params string[] defs)
        {
            Faction f = defs.Select(d => Find.FactionManager.AllFactions.FirstOrDefault(x => x.def.defName == d)).FirstOrDefault(x => x != null);
            Log.Message("[cover] faction " + f?.def.defName + " of " + string.Join(",", Find.FactionManager.AllFactions.Select(x => x.def.defName)));
            if (f != null && !f.HostileTo(Faction.OfPlayer))
                f.TryAffectGoodwillWith(Faction.OfPlayer, -200, false, false);
            return f;
        }

        /// <summary>What the game would let burn: no stone walls, no stone floors.</summary>
        public static bool CanBurn(IntVec3 c)
        {
            Building b = c.GetEdifice(Map);
            if (b != null) return b.FlammableNow;
            return FireUtility.TerrainFlammableNow(c, Map) || c.GetThingList(Map).Any(t => !(t is Pawn) && t.FlammableNow);
        }

        public static void Burn(IntVec3 c, float size)
        {
            if (!c.InBounds(Map) || c.GetFirstThing(Map, ThingDefOf.Fire) != null) return;
            var fire = (Fire)ThingMaker.MakeThing(ThingDefOf.Fire);
            fire.fireSize = size;
            GenSpawn.Spawn(fire, c, Map, Rot4.North);
        }

        public static IEnumerator Ticks(int n)
        {
            for (int i = 0; i < n; i++)
            {
                Find.TickManager.DoSingleTick();
                if (i % 3 == 0) yield return null;
            }
        }

        public static IEnumerator Shot(string name, Vector3 at, float size, int w = 3840, int h = 2160)
        {
            View = CellRect.CenteredOn(at.ToIntVec3(), 2 * (int)(size * w / h) + 14, 2 * (int)size + 14).ClipInsideMap(Map);
            Find.CameraDriver.SetRootPosAndSize(at, Mathf.Max(size, 11f));
            for (int i = 0; i < 4; i++) yield return null;
            Camera cam = Find.Camera;
            var rt = new RenderTexture(w, h, 24);
            RenderTexture old = cam.targetTexture;
            cam.targetTexture = rt;
            yield return null;
            cam.orthographicSize = size;
            cam.transform.position = new Vector3(at.x, cam.transform.position.y, at.z);
            cam.Render();
            RenderTexture.active = rt;
            var tex = new Texture2D(w, h, TextureFormat.RGB24, false);
            tex.ReadPixels(new Rect(0, 0, w, h), 0, 0);
            tex.Apply();
            RenderTexture.active = null;
            cam.targetTexture = old;
            File.WriteAllBytes(Options.PathFor(name), tex.EncodeToPNG());
            Log.Message($"[cover] {name} glow {Map.skyManager.CurSkyGlow} hour {GenLocalDate.HourFloat(Map)} map {Map.Size} biome {Map.Biome.defName}");
        }
    }
}
