using HarmonyLib;
using RimWorld;

namespace MilitorQueen
{
    /// <summary>Checks the stored ingredients against the cost of the next mech instead of the default cost.</summary>
    [HarmonyPatch(typeof(CompMechCarrier), nameof(CompMechCarrier.CanSpawn), MethodType.Getter)]
    public static class Patch_CanSpawn
    {
        public static void Prefix(CompMechCarrier __instance, out int? __state)
        {
            __state = null;
            if (__instance is CompDistanceMechCarrier carrier)
            {
                __state = carrier.Props.costPerPawn;
                carrier.Props.costPerPawn = carrier.NextCost;
            }
        }

        public static void Finalizer(CompMechCarrier __instance, int? __state)
        {
            if (__state.HasValue)
            {
                __instance.Props.costPerPawn = __state.Value;
            }
        }
    }
}
