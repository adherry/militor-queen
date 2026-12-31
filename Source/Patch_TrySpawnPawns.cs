using HarmonyLib;
using RimWorld;
using Verse;

namespace MilitorQueen
{
    /// <summary>
    /// Vanilla spawns up to Props.maxPawnsToSpawn of Props.spawnPawnKind for Props.costPerPawn, and the method isn't virtual.
    /// The properties are shared by all queens, so the values of the chosen kind are only set for the length of the call.
    /// </summary>
    [HarmonyPatch(typeof(CompMechCarrier), nameof(CompMechCarrier.TrySpawnPawns))]
    public static class Patch_TrySpawnPawns
    {
        public static void Prefix(CompMechCarrier __instance, out (PawnKindDef kind, int cost, int maxCount) __state)
        {
            __state = default;
            if (__instance is CompDistanceMechCarrier carrier)
            {
                carrier.MergeIngredients();
                CompProperties_DistanceMechCarrier props = carrier.Props;
                __state = (props.spawnPawnKind, props.costPerPawn, props.maxPawnsToSpawn);
                PawnKindDef kind = carrier.NextSummon();
                int cost = props.CostOf(kind);
                int maxCount = props.MaxCountOf(kind);
                props.spawnPawnKind = kind;
                props.costPerPawn = cost;
                props.maxPawnsToSpawn = maxCount;
            }
        }

        public static void Finalizer(CompMechCarrier __instance, (PawnKindDef kind, int cost, int maxCount) __state)
        {
            if (__state.kind != null)
            {
                __instance.Props.spawnPawnKind = __state.kind;
                __instance.Props.costPerPawn = __state.cost;
                __instance.Props.maxPawnsToSpawn = __state.maxCount;
            }
        }
    }
}
