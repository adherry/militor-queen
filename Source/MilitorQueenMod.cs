using HarmonyLib;
using UnityEngine;
using Verse;

namespace MilitorQueen
{
    public class MilitorQueenMod : Mod
    {
        public const string HarmonyId = "adherry.MilitorQueen";

        public static MilitorQueenSettings Settings { get; private set; }

        public MilitorQueenMod(ModContentPack content) : base(content)
        {
            Settings = GetSettings<MilitorQueenSettings>();
            new Harmony(HarmonyId).PatchAll(typeof(MilitorQueenMod).Assembly);
        }

        public override string SettingsCategory() => Content.Name;

        public override void DoSettingsWindowContents(Rect inRect) => Settings.DoWindowContents(inRect);
    }
}
