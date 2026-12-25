using HarmonyLib;
using RimWorld;
using Verse;

namespace MilitorQueen
{
    /// <summary>
    /// Vanilla spawns Props.spawnPawnKind, and the method isn't virtual. The properties are shared by all queens, so the
    /// chosen kind is only set for the length of the call.
    /// </summary>
    [HarmonyPatch(typeof(CompMechCarrier), nameof(CompMechCarrier.TrySpawnPawns))]
    public static class Patch_TrySpawnPawns
    {
        public static void Prefix(CompMechCarrier __instance, out PawnKindDef __state)
        {
            __state = null;
            if (__instance is CompDistanceMechCarrier carrier)
            {
                carrier.MergeIngredients();
                __state = carrier.Props.spawnPawnKind;
                carrier.Props.spawnPawnKind = carrier.NextSummon();
            }
        }

        public static void Finalizer(CompMechCarrier __instance, PawnKindDef __state)
        {
            if (__state != null)
            {
                __instance.Props.spawnPawnKind = __state;
            }
        }
    }
}
