using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Xml.Linq;
using DevTools.Testing;
using RimWorld;
using Verse;

namespace MilitorQueen.Tests
{
    public partial class MilitorQueenTests
    {
        [Test]
        [TestCategory("Texts")]
        public void TextsShowTheCost()
        {
            UseDifferentCosts();
            IntVec3 cell = OpenCell();
            Pawn queen = Spawn(Queen, Faction.OfPlayer, cell);
            SpawnMechanitor(cell).relations.AddDirectRelation(PawnRelationDefOf.Overseer, queen);
            var carrier = queen.GetComp<CompDistanceMechCarrier>();
            string Desc() => carrier.CompGetGizmosExtra().OfType<Command_Swarm>().Single(c => c.cooldownPercentGetter != null).defaultDesc;
            Expect.IsTrue(Desc().Contains("60-450"), "range on automatic: " + Desc());
            carrier.chosenKind = PawnKindDef.Named("Mech_WarUrchin");
            Expect.IsTrue(Desc().Contains("150") && !Desc().Contains("60-450"), "cost of the chosen mech: " + Desc());
            List<string> options = carrier.ChooseOptions().Select(o => o.Label).ToList();
            Expect.IsTrue(options[1].Contains("450") && options[3].Contains("120"), string.Join(", ", options));
        }

        [Test]
        [TestCategory("Texts")]
        public void MenuShowsFullReleases()
        {
            var carrier = Spawn(Queen, Faction.OfPlayer, OpenCell()).GetComp<CompDistanceMechCarrier>();
            List<string> options = carrier.ChooseOptions().Select(o => o.Label).ToList();
            Expect.IsTrue(options.Contains("3x Swarm militors (120 steel)"), string.Join(", ", options));
            Expect.IsTrue(options.Contains("1x Swarm diabolito (120 steel)"), string.Join(", ", options));
        }

        [Test]
        [TestCategory("Texts")]
        public void ReleaseButtonNamesNoSingleKindWhenThereAreSeveral()
        {
            Pawn overseer = SpawnMechanitor(OpenCell());
            Pawn queen = Spawn(Queen, Faction.OfPlayer, overseer.Position);
            overseer.relations.AddDirectRelation(PawnRelationDefOf.Overseer, queen);
            string Label() => queen.GetComp<CompMechCarrier>().CompGetGizmosExtra().OfType<Command_Swarm>().Single(c => c.cooldownPercentGetter != null).defaultLabel;

            Carrier.summons = originalSummons.Where(s => s.pawnKind == Militor).ToList();
            Expect.AreEqual("MechCarrierRelease".Translate(Militor.labelPlural).ToString(), Label(), "only militors");
            UseSeparateRanges();
            Expect.AreEqual("MQ_ReleaseSwarm".Translate().ToString(), Label(), "several summons");
            queen.GetComp<CompDistanceMechCarrier>().chosenKind = Militor;
            Expect.AreEqual("MechCarrierRelease".Translate(Militor.labelPlural).ToString(), Label(), "chosen militors");
        }

        [Test]
        [TestCategory("Texts")]
        public void ButtonsShowTheReleasedMechs()
        {
            Pawn overseer = SpawnMechanitor(OpenCell());
            Pawn queen = Spawn(Queen, Faction.OfPlayer, overseer.Position);
            overseer.relations.AddDirectRelation(PawnRelationDefOf.Overseer, queen);
            var carrier = queen.GetComp<CompDistanceMechCarrier>();
            string Name(PawnKindDef kind) => kind.defName.Replace("MQ_Mech_Swarm", "");
            PawnKindDef diabolito = PawnKindDef.Named("MQ_Mech_SwarmDiabolito");
            Command_Swarm Release() => carrier.CompGetGizmosExtra().OfType<Command_Swarm>().Single(c => c.cooldownPercentGetter != null);
            Command_Action Menu() => carrier.CompGetGizmosExtra().OfType<Command_Action>()
                .SingleOrDefault(c => c.defaultDesc == "MQ_ChooseSwarmDesc".Translate());
            string Mechs(Command_Action button) => string.Join(",", ((Command_Swarm)button).mechs.Select(Name));

            Expect.IsTrue(Carrier.summons.All(s => s.pawnKind.race.uiIcon != null && s.pawnKind.race.uiIcon != BaseContent.BadTex), "icons exist");
            const string automatic = "Scorchling,Millipede,Militor";
            Expect.AreEqual(automatic, Mechs(Release()), "release button on automatic (left, right, front)");
            Expect.AreEqual(automatic, Mechs(Menu()), "menu button on automatic");
            foreach (PawnKindDef kind in Carrier.summons.Select(s => s.pawnKind))
            {
                carrier.chosenKind = kind;
                string shown = kind == diabolito ? Name(kind) : $"{Name(kind)},{Name(kind)},{Name(kind)}";
                Expect.AreEqual(shown, Mechs(Release()), "release button with a chosen mech");
                Expect.IsFalse(Menu() is Command_Swarm, "menu button shows the chosen mech once");
                Expect.ReferencesAreEqual(kind.race.uiIcon, Menu().icon, "menu button icon");
            }
            carrier.chosenKind = null;
            Carrier.summons = Carrier.summons.Where(s => s.pawnKind == Militor).ToList();
            Expect.IsTrue(Menu() == null, "no menu button without a choice");
        }

        [Test]
        [TestCategory("Texts")]
        public void GermanTranslatesEveryKeyedText()
        {
            string root = LoadedModManager.RunningModsListForReading.First(m => m.PackageId.StartsWith("adherry.swarmqueen")).RootDir;
            string Keys(string language) => string.Join(",", Directory.GetFiles(Path.Combine(root, "Languages", language, "Keyed"), "*.xml")
                .SelectMany(file => XDocument.Load(file).Root.Elements()).Select(e => e.Name.LocalName).OrderBy(n => n));
            Expect.AreEqual(Keys("English"), Keys("German (Deutsch)"), "keyed translations");
        }

        [Test]
        [TestCategory("Texts")]
        public void GermanTranslatesEveryDefText()
        {
            ModContentPack content = LoadedModManager.RunningModsListForReading.First(m => m.PackageId.StartsWith("adherry.swarmqueen"));
            var texts = new HashSet<string>();
            foreach (Type defType in GenDefDatabase.AllDefTypesWithDatabases())
            {
                DefInjectionUtility.ForEachPossibleDefInjection(defType,
                    (suggestedPath, _, isCollection, text, _, allowed, _, field, def) =>
                    {
                        if (!isCollection && allowed && DefInjectionUtility.ShouldCheckMissingInjection(text, field, def))
                        {
                            // Folders of def types from mods need the namespace.
                            texts.Add(GenTypes.GetTypeNameWithoutIgnoredNamespaces(defType) + "/" + suggestedPath);
                        }
                    }, content.ModMetaData);
            }
            Expect.IsTrue(texts.Contains("ThingDef/MQ_Mech_MilitorQueen.label"), "the search should find the texts of this mod");
            HashSet<string> translated = content.foldersToLoadDescendingOrder
                .Select(folder => Path.Combine(folder, "Languages", "German (Deutsch)", "DefInjected"))
                .Where(Directory.Exists).Distinct().SelectMany(Directory.GetDirectories)
                .SelectMany(folder => Directory.GetFiles(folder, "*.xml")
                    .SelectMany(file => XDocument.Load(file).Root.Elements())
                    .Select(element => Path.GetFileName(folder) + "/" + element.Name.LocalName))
                .ToHashSet();
            Expect.AreEqual("", string.Join(", ", texts.Except(translated).Select(t => "missing " + t)
                .Concat(translated.Except(texts).Select(t => "unknown " + t))), "def translations");
        }
    }
}
