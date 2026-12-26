using HarmonyLib;
using RimWorld;
using Verse;

namespace MilitorQueen
{
    /// <summary>
    /// Vanilla spawns Props.spawnPawnKind for Props.costPerPawn, and the method isn't virtual. The properties are shared by
    /// all queens, so the chosen kind and its cost are only set for the length of the call.
    /// </summary>
    [HarmonyPatch(typeof(CompMechCarrier), nameof(CompMechCarrier.TrySpawnPawns))]
    public static class Patch_TrySpawnPawns
    {
        public static void Prefix(CompMechCarrier __instance, out (PawnKindDef kind, int cost) __state)
        {
            __state = default;
            if (__instance is CompDistanceMechCarrier carrier)
            {
                carrier.MergeIngredients();
                CompProperties_DistanceMechCarrier props = carrier.Props;
                __state = (props.spawnPawnKind, props.costPerPawn);
                PawnKindDef kind = carrier.NextSummon();
                int cost = props.CostOf(kind);
                props.spawnPawnKind = kind;
                props.costPerPawn = cost;
            }
        }

        public static void Finalizer(CompMechCarrier __instance, (PawnKindDef kind, int cost) __state)
        {
            if (__state.kind != null)
            {
                __instance.Props.spawnPawnKind = __state.kind;
                __instance.Props.costPerPawn = __state.cost;
            }
        }
    }
}
