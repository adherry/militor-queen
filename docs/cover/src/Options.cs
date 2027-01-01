using System;
using System.IO;
using DevTools.Testing;
using HarmonyLib;
using Verse;

namespace Cover.Tests
{
    /// <summary>Command line: "--cover-out=DIR" is where the pictures go, "--cover-seed=N" repeats the scenes of an earlier run.</summary>
    [StaticConstructorOnStartup]
    public static class Options
    {
        private static readonly uint seed;
        private static readonly string outDir;

        static Options()
        {
            foreach (string arg in Environment.GetCommandLineArgs())
            {
                if (arg.StartsWith("--cover-seed=")) seed = uint.Parse(arg.Substring(13));
                if (arg.StartsWith("--cover-out=")) outDir = arg.Substring(12);
            }
            if (seed == 0) return;
            new Harmony("cover.seed").Patch(AccessTools.Method(typeof(TestConfig), "DevTools.Testing.ITestConfig.get_Seed"),
                postfix: new HarmonyMethod(typeof(Options), nameof(ForceSeed)));
        }

        public static string PathFor(string name)
        {
            if (outDir.NullOrEmpty()) throw new InvalidOperationException("Start with --cover-out=DIR");
            Directory.CreateDirectory(outDir);
            return Path.Combine(outDir, name + ".png");
        }

        private static void ForceSeed(ref uint? __result) => __result = seed;
    }
}
