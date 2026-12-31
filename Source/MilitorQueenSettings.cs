using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using Verse;

namespace MilitorQueen
{
    public class MilitorQueenSettings : ModSettings
    {
        /// <summary>defNames of the mechs automatic never picks. Names, so mechs of inactive mods keep their setting.</summary>
        public HashSet<string> notAutomatic = new HashSet<string>();

        public bool IsAutomatic(PawnKindDef kind) => !notAutomatic.Contains(kind.defName);

        public void SetAutomatic(PawnKindDef kind, bool automatic)
        {
            if (automatic)
            {
                notAutomatic.Remove(kind.defName);
            }
            else
            {
                notAutomatic.Add(kind.defName);
            }
        }

        public override void ExposeData()
        {
            base.ExposeData();
            Scribe_Collections.Look(ref notAutomatic, "notAutomatic", LookMode.Value);
            notAutomatic ??= new HashSet<string>();
        }

        public void DoWindowContents(Rect rect)
        {
            CompProperties_DistanceMechCarrier carrier = DefDatabase<ThingDef>.GetNamed("MQ_Mech_MilitorQueen").GetCompProperties<CompProperties_DistanceMechCarrier>();
            var listing = new Listing_Standard();
            listing.Begin(rect);
            listing.Label("MQ_SettingsAutomatic".Translate());
            foreach (IGrouping<DistanceClassDef, Summon> group in carrier.summons.GroupBy(s => s.distanceClass).OrderBy(g => g.Key.index))
            {
                listing.Gap();
                listing.Label(group.Key.LabelCap);
                listing.GapLine(4f);
                foreach (Summon summon in group)
                {
                    bool was = IsAutomatic(summon.pawnKind);
                    bool automatic = was;
                    // The last one stays on, automatic needs something to release.
                    bool last = was && carrier.summons.Count(s => IsAutomatic(s.pawnKind)) == 1;
                    string label = $"{summon.pawnKind.LabelCap} ({carrier.CostOf(summon)} {carrier.fixedIngredient.label})";
                    Widgets.CheckboxLabeled(listing.GetRect(Text.LineHeight), label, ref automatic, disabled: last);
                    if (automatic != was)
                    {
                        SetAutomatic(summon.pawnKind, automatic);
                    }
                }
            }
            listing.End();
        }
    }
}
