using System.Collections.Generic;
using System.Linq;
using DevTools.Testing;
using RimWorld;
using Verse;

namespace MilitorQueen.Tests
{
    public partial class MilitorQueenTests
    {
        [Test]
        [TestCategory("Defs")]
        public void DefsHaveNoConfigErrors()
        {
            // The game only reports them in dev mode.
            const string Prefix = "MQ_";
            IEnumerable<Def> defs = DefDatabase<ThingDef>.AllDefs.Cast<Def>().Concat(DefDatabase<PawnKindDef>.AllDefs).Concat(DefDatabase<RecipeDef>.AllDefs)
                .Concat(DefDatabase<DamageDef>.AllDefs).Concat(DefDatabase<EffecterDef>.AllDefs).Concat(DefDatabase<FleckDef>.AllDefs);
            Expect.AreEqual("", string.Join("\n", defs.Where(d => d.defName.StartsWith(Prefix)).SelectMany(d => d.ConfigErrors().Select(e => d + ": " + e))), "config errors");
        }
    }
}
