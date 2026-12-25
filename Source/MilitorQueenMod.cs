using HarmonyLib;
using Verse;

namespace MilitorQueen
{
    public class MilitorQueenMod : Mod
    {
        public const string HarmonyId = "adherry.MilitorQueen";

        public MilitorQueenMod(ModContentPack content) : base(content)
        {
            new Harmony(HarmonyId).PatchAll(typeof(MilitorQueenMod).Assembly);
        }
    }
}
