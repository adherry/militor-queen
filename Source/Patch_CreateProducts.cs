using HarmonyLib;
using RimWorld;
using Verse;

namespace MilitorQueen
{
    /// <summary>A gestated queen comes without steel, her recipe doesn't pay for it. All others start full.</summary>
    [HarmonyPatch(typeof(Bill_ProductionMech), nameof(Bill_ProductionMech.CreateProducts))]
    public static class Patch_CreateProducts
    {
        public static void Postfix(Thing __result)
        {
            __result.TryGetComp<CompDistanceMechCarrier>()?.GetDirectlyHeldThings().ClearAndDestroyContents();
        }
    }
}
