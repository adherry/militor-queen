using System.Collections.Generic;
using System.Linq;
using RimWorld;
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

        public PawnKindDef NextSummon() => FixedKind ?? Props.RandomSummon(EnemyDistance(), IngredientCount);

        /// <summary>What the next release needs at least per mech.</summary>
        public int NextCost => FixedKind != null ? Props.CostOf(FixedKind) : Props.LowestCost;

        public override void PostExposeData()
        {
            base.PostExposeData();
            Scribe_Defs.Look(ref chosenKind, "MQ_chosenKind");
        }

        /// <summary>
        /// Refills arrive in normal stacks, but vanilla fails when a stack runs out before the last mech of a release.
        /// </summary>
        public void MergeIngredients()
        {
            ThingOwner storage = GetDirectlyHeldThings();
            for (int i = storage.Count - 1; i > 0; i--)
            {
                Thing stack = storage[i];
                if (storage[0].CanStackWith(stack))
                {
                    storage.Remove(stack);
                    storage[0].TryAbsorbStack(stack, respectStackLimit: false);
                }
            }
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
                if (GenHostility.IsActiveThreatTo(target, pawn.Faction, ignoreHives: false))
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
                if (gizmo is Command_ActionWithCooldown release)
                {
                    yield return ReleaseCommand(release);
                    if (Props.summons.Count > 1)
                    {
                        yield return ChooseCommand();
                    }
                }
                else
                {
                    yield return gizmo;
                }
            }
        }

        /// <summary>
        /// The mechs on the buttons: the chosen one, or one of each distance class, closest first. Rare ones with a fixed share
        /// only show when there is nothing else.
        /// </summary>
        private List<PawnKindDef> ShownKinds()
        {
            if (FixedKind != null || Props.summons.Count == 0)
            {
                return new List<PawnKindDef> { FixedKind ?? Props.spawnPawnKind };
            }
            List<Summon> automatic = Props.AutomaticSummons;
            List<Summon> common = automatic.Where(s => s.distanceClass.fixedShare <= 0f).ToList();
            return (common.Count > 0 ? common : automatic).GroupBy(s => s.distanceClass).OrderBy(g => g.Key.index).Select(g => g.First().pawnKind).ToList();
        }

        /// <summary>The vanilla button with our mechs instead of urchins. Its text always names spawnPawnKind.</summary>
        private Command_Swarm ReleaseCommand(Command_ActionWithCooldown vanilla)
        {
            List<PawnKindDef> shown = ShownKinds();
            var command = new Command_Swarm(shown, single: shown.Count == 1 && Props.MaxCountOf(shown[0]) == 1)
            {
                defaultLabel = vanilla.defaultLabel,
                defaultDesc = vanilla.defaultDesc,
                action = vanilla.action,
                cooldownPercentGetter = vanilla.cooldownPercentGetter,
                hotKey = vanilla.hotKey,
                Disabled = vanilla.Disabled,
                disabledReason = vanilla.disabledReason
            };
            List<Summon> automatic = Props.AutomaticSummons;
            PawnKindDef kind = FixedKind ?? (automatic.Count == 1 ? automatic[0].pawnKind : null);
            if (kind != null)
            {
                command.defaultLabel = "MechCarrierRelease".Translate(Props.NameOf(kind));
                command.defaultDesc = "MechCarrierDesc".Translate(Props.MaxCountOf(kind), Props.NameOf(kind), kind.label, Props.CostOf(kind), Props.fixedIngredient.label);
            }
            else if (automatic.Count > 1)
            {
                int lowest = automatic.Min(s => Props.WaveCostOf(s.pawnKind)), highest = automatic.Max(s => Props.WaveCostOf(s.pawnKind));
                string cost = lowest == highest ? lowest.ToString() : lowest + "-" + highest;
                command.defaultLabel = "MQ_ReleaseSwarm".Translate();
                command.defaultDesc = "MQ_ReleaseSwarmDesc".Translate(Props.maxPawnsToSpawn, cost, Props.fixedIngredient.label);
            }
            return command;
        }

        /// <summary>Shows the chosen mech once, or one of each distance class on automatic.</summary>
        private Command_Action ChooseCommand()
        {
            PawnKindDef kind = FixedKind;
            Command_Action command = kind != null ? new Command_Action { icon = kind.race.uiIcon } : new Command_Swarm(ShownKinds());
            command.defaultLabel = kind != null ? Props.NameOf(kind) : "MQ_Automatic".Translate();
            command.defaultDesc = "MQ_ChooseSwarmDesc".Translate();
            // With several queens selected, one menu sets all of them.
            command.alsoClickIfOtherInGroupClicked = false;
            command.action = () => Find.WindowStack.Add(new FloatMenu(ChooseOptions().ToList()));
            return command;
        }

        public IEnumerable<FloatMenuOption> ChooseOptions()
        {
            yield return new FloatMenuOption("MQ_Automatic".Translate().CapitalizeFirst(), () => ChooseForSelected(null));
            foreach (PawnKindDef kind in Props.summons.Select(s => s.pawnKind).Distinct())
            {
                yield return new FloatMenuOption(Props.WaveLabelOf(kind), () => ChooseForSelected(kind));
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
