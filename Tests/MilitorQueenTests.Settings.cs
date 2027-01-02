using System.IO;
using System.Linq;
using DevTools.Testing;
using RimWorld;
using Verse;

namespace MilitorQueen.Tests
{
    public partial class MilitorQueenTests
    {
        [Test]
        [TestCategory("Settings")]
        public void AutomaticSkipsMechsTurnedOffInTheSettings()
        {
            UseDifferentCosts();
            MilitorQueenSettings settings = MilitorQueenMod.Settings;
            PawnKindDef lifter = PawnKindDef.Named("Mech_Lifter");
            settings.SetAutomatic(lifter, false);
            Expect.AreEqual("Mech_WarUrchin,MQ_Mech_SwarmMilitor", string.Join(",", Shares(5f).Keys.OrderBy(n => n)), "lifter turned off");
            Expect.AreEqual(40, Carrier.LowestCost, "cheapest mech on automatic");

            IntVec3 cell = OpenCell();
            var enemy = Spawn(Queen, Faction.OfMechanoids, cell).GetComp<CompDistanceMechCarrier>();
            SetSteel(enemy, 39);
            Expect.IsFalse(enemy.CanSpawn.Accepted, "steel for the lifter only");

            Pawn queen = Spawn(Queen, Faction.OfPlayer, cell);
            SpawnMechanitor(cell).relations.AddDirectRelation(PawnRelationDefOf.Overseer, queen);
            var own = queen.GetComp<CompDistanceMechCarrier>();
            Command_Swarm Release() => own.CompGetGizmosExtra().OfType<Command_Swarm>().Single(c => c.cooldownPercentGetter != null);
            Expect.IsTrue(Release().defaultDesc.Contains("120-450"), "cost range: " + Release().defaultDesc);
            Expect.AreEqual(4, own.ChooseOptions().Count(), "the menu still offers every mech");
            own.chosenKind = lifter;
            Expect.ReferencesAreEqual(lifter, own.NextSummon(), "can still be chosen by hand");
            own.chosenKind = null;

            settings.SetAutomatic(PawnKindDef.Named("Mech_WarUrchin"), false);
            Expect.AreEqual("MechCarrierRelease".Translate(Militor.labelPlural).ToString(), Release().defaultLabel, "names the only mech left");
            settings.SetAutomatic(Militor, false);
            Expect.AreEqual(3, Shares(5f).Count, "all off counts as all on");
            settings.SetAutomatic(lifter, true);
            Expect.AreEqual("Mech_Lifter", string.Join(",", Shares(5f).Keys), "turned on again");
        }

        [Test]
        [TestCategory("Settings")]
        public void SettingsSurviveSavingAndLoading()
        {
            var saved = new MilitorQueenSettings();
            saved.SetAutomatic(Militor, false);
            saved.notAutomatic.Add("MechOfAnInactiveMod");
            string path = Path.GetTempFileName();
            try
            {
                Scribe.saver.InitSaving(path, "test");
                Scribe_Deep.Look(ref saved, "settings");
                Scribe.saver.FinalizeSaving();
                saved = null;
                Scribe.loader.InitLoading(path);
                Scribe_Deep.Look(ref saved, "settings");
                Scribe.loader.FinalizeLoading();
            }
            finally
            {
                File.Delete(path);
            }
            Expect.IsFalse(saved.IsAutomatic(Militor), "militor stays off");
            Expect.IsTrue(saved.IsAutomatic(PawnKindDef.Named("Mech_WarUrchin")), "others stay on");
            Expect.IsTrue(saved.notAutomatic.Contains("MechOfAnInactiveMod"), "mechs of inactive mods are remembered");
        }
    }
}
