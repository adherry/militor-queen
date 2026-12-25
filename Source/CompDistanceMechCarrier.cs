using System.Collections.Generic;
using System.Linq;
using RimWorld;
using UnityEngine;
using Verse;
using Verse.AI;

namespace MilitorQueen
{
    public class CompDistanceMechCarrier : CompMechCarrier
    {
        public new CompProperties_DistanceMechCarrier Props => (CompProperties_DistanceMechCarrier)props;

        /// <summary>What the player chose to release, null for automatic.</summary>
        public PawnKindDef chosenKind;

        /// <summary>The player's choice, if it applies and its mech is still available.</summary>
        public PawnKindDef FixedKind => parent.Faction == Faction.OfPlayer && Props.summons.Any(s => s.pawnKind == chosenKind) ? chosenKind : null;

        public PawnKindDef NextSummon() => FixedKind ?? Props.RandomSummon(EnemyDistance());

        public override void PostExposeData()
        {
            base.PostExposeData();
            Scribe_Defs.Look(ref chosenKind, "MQ_chosenKind");
        }

        /// <summary>Distance in cells to the closest visible threat, null if there is none.</summary>
        public float? EnemyDistance()
        {
            if (!(parent is Pawn { Spawned: true } pawn))
            {
                return null;
            }
            float? closest = null;
            foreach (IAttackTarget target in pawn.Map.attackTargetsCache.GetPotentialTargetsFor(pawn))
            {
                if (GenHostility.IsActiveThreatTo(target, pawn.Faction))
                {
                    float distance = pawn.Position.DistanceTo(target.Thing.Position);
                    if (closest == null || distance < closest)
                    {
                        closest = distance;
                    }
                }
            }
            // The AI also attacks things that are no threat, such as buildings.
            if (closest == null && pawn.mindState.enemyTarget is { Spawned: true } enemy && enemy.Map == pawn.Map)
            {
                closest = pawn.Position.DistanceTo(enemy.Position);
            }
            return closest;
        }

        public override IEnumerable<Gizmo> CompGetGizmosExtra()
        {
            foreach (Gizmo gizmo in base.CompGetGizmosExtra())
            {
                if (Props.summons.Count > 1 && gizmo is Command_ActionWithCooldown release)
                {
                    // The vanilla text always names spawnPawnKind.
                    PawnKindDef kind = FixedKind;
                    if (kind == null)
                    {
                        release.defaultLabel = "MQ_ReleaseSwarm".Translate();
                        release.defaultDesc = "MQ_ReleaseSwarmDesc".Translate(Props.maxPawnsToSpawn, Props.costPerPawn, Props.fixedIngredient.label);
                    }
                    else
                    {
                        release.defaultLabel = "MechCarrierRelease".Translate(kind.labelPlural);
                        release.defaultDesc = "MechCarrierDesc".Translate(Props.maxPawnsToSpawn, kind.labelPlural, kind.label, Props.costPerPawn, Props.fixedIngredient.label);
                    }
                    yield return gizmo;
                    yield return ChooseCommand(kind);
                    continue;
                }
                yield return gizmo;
            }
        }

        private Command_Action ChooseCommand(PawnKindDef current)
        {
            return new Command_Action
            {
                defaultLabel = "MQ_ChooseSwarm".Translate(current?.labelPlural ?? "MQ_Automatic".Translate().ToString()),
                defaultDesc = "MQ_ChooseSwarmDesc".Translate(),
                icon = current?.race.uiIcon ?? ContentFinder<Texture2D>.Get("UI/Gizmos/ReleaseWarUrchins"),
                // With several queens selected, one menu sets all of them.
                alsoClickIfOtherInGroupClicked = false,
                action = () => Find.WindowStack.Add(new FloatMenu(ChooseOptions().ToList()))
            };
        }

        public IEnumerable<FloatMenuOption> ChooseOptions()
        {
            yield return new FloatMenuOption("MQ_Automatic".Translate().CapitalizeFirst(), () => ChooseForSelected(null));
            foreach (PawnKindDef kind in Props.summons.Select(s => s.pawnKind).Distinct())
            {
                yield return new FloatMenuOption(kind.labelPlural.CapitalizeFirst(), () => ChooseForSelected(kind));
            }
        }

        private void ChooseForSelected(PawnKindDef kind)
        {
            chosenKind = kind;
            foreach (Pawn pawn in Find.Selector.SelectedPawns)
            {
                if (pawn.Faction == Faction.OfPlayer && pawn.TryGetComp<CompDistanceMechCarrier>() is { } carrier)
                {
                    carrier.chosenKind = kind;
                }
            }
        }
    }
}
